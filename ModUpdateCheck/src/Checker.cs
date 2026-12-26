// Reads the installed mods from r2modman's mods.yml and asks Thunderstore for each one's latest version.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Text.RegularExpressions;
using BepInEx;
using UnityEngine.Networking;
using Version = System.Version;     // UnityEngine.Networking has one too

namespace ModUpdateCheck
{
    class InstalledMod
    {
        public string FullName;    // "DropPod-LookingGlass", r2modman's name and folder name
        public string Author;      // "DropPod"
        public string Name;        // "LookingGlass", the Thunderstore package name
        public string DisplayName;
        public Version Version;
    }

    class OutdatedMod
    {
        public InstalledMod Mod;
        public Version Latest;
    }

    static class Checker
    {
        const string Api = "https://thunderstore.io/api/experimental/package/";

        // Null until the check has finished; empty when nothing is out of date or the check failed.
        public static List<OutdatedMod> Results;
        // Progress for the notice while the check runs, and how it went.
        public static int Total, Done, Failed;
        public static bool ReadFailed, Crashed;

        // BepInEx runs from <profile>\BepInEx, so its parent is the r2modman profile.
        public static string ProfileDir { get { return Path.GetDirectoryName(Paths.BepInExRootPath); } }

        // Runs the check and makes sure it always ends with a result. Without one the notice would say it is checking forever.
        public static IEnumerator Run()
        {
            var check = Check();
            while (true)
            {
                try { if (!check.MoveNext()) break; }
                catch (Exception e)
                {
                    Plugin.Log.LogError("The update check stopped: " + e);
                    Crashed = true;
                    Results = new List<OutdatedMod>();
                    break;
                }
                yield return check.Current;
            }
        }

        static IEnumerator Check()
        {
            var clock = Stopwatch.StartNew();
            Plugin.Log.LogInfo("Check started at " + UnityEngine.Time.realtimeSinceStartup.ToString("F1") + "s after launch.");
            List<InstalledMod> mods = null;
            try { mods = ReadProfile(Path.Combine(ProfileDir, "mods.yml")); }
            catch (Exception e) { Plugin.Log.LogError("Could not read mods.yml, so no update check: " + e.Message); }
            if (mods == null) { ReadFailed = true; Results = new List<OutdatedMod>(); yield break; }
            Total = mods.Count;
            if (Total == 0)
            {
                Plugin.Log.LogInfo("No mods from Thunderstore in this profile, so there is nothing to check.");
                Results = new List<OutdatedMod>();
                yield break;
            }

            var urls = mods.Select(m => Api + Uri.EscapeDataString(m.Author) + "/" + Uri.EscapeDataString(m.Name) + "/").ToArray();
            var replies = new string[Total];
            var errors = new string[Total];
            var doneAt = new double[Total];

            // Background threads first. The game's own web requests came back about one at a time while it was
            // loading (40 took 15 s), but Thunderstore answers each in about 0.1 s.
            string how = "background threads";
            try { StartThreads(urls, replies, errors, doneAt, clock); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Background requests could not start: " + e.Message);
                for (int i = 0; i < Total; i++) errors[i] = e.Message;
                Done = Total;
            }
            while (Done < Total) yield return null;

            // If none of them got through (this game's .NET can lack a working secure connection), the game's own
            // requests are the fallback: slower, but known to work.
            if (replies.All(r => r == null))
            {
                Plugin.Log.LogWarning("Background requests all failed (first error: " + errors[0] + "). Using the game's web requests.");
                how = "the game's web requests";
                // The threads marked every mod as done, failed or not, and only unmarked ones are read below.
                Array.Clear(doneAt, 0, Total);
                Done = 0;
                var requests = urls.Select(u =>
                {
                    var r = UnityWebRequest.Get(u);
                    r.timeout = 20;
                    r.SendWebRequest();
                    return r;
                }).ToArray();
                while (true)
                {
                    for (int i = 0; i < Total; i++)
                        if (doneAt[i] == 0 && requests[i].isDone)
                        {
                            doneAt[i] = clock.Elapsed.TotalSeconds;
                            if (requests[i].result == UnityWebRequest.Result.Success) { replies[i] = requests[i].downloadHandler.text; errors[i] = null; }
                            else errors[i] = requests[i].error;
                            requests[i].Dispose();
                        }
                    Done = doneAt.Count(t => t > 0);
                    if (Done == Total) break;
                    yield return null;
                }
            }

            var pretend = new HashSet<string>(
                (Plugin.PretendOutdated.Value ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0),
                StringComparer.OrdinalIgnoreCase);
            var found = new List<OutdatedMod>();
            int failed = 0;
            for (int i = 0; i < Total; i++)
            {
                var m = mods[i];
                Version latest = replies[i] == null ? null : ParseLatest(replies[i]);
                if (latest == null)
                {
                    failed++;
                    Plugin.Log.LogWarning("No latest version for " + m.FullName + ": " + (replies[i] == null ? errors[i] : "unexpected reply"));
                    continue;
                }
                if (latest > m.Version || pretend.Contains(m.FullName))
                    found.Add(new OutdatedMod { Mod = m, Latest = latest });
            }
            Failed = failed;

            var order = Enumerable.Range(0, Total).OrderBy(i => doneAt[i]).ToList();
            Plugin.Log.LogInfo("Check finished in " + clock.Elapsed.TotalSeconds.ToString("F1") + "s using " + how + ". Replies at: first " +
                doneAt[order[0]].ToString("F1") + "s, half by " + doneAt[order[Total / 2]].ToString("F1") + "s, last " +
                doneAt[order[Total - 1]].ToString("F1") + "s.");
            Plugin.Log.LogInfo("Checked " + (Total - failed) + " of " + Total + " mods. Out of date: " +
                (found.Count == 0 ? "none" : string.Join(", ", found.Select(o => o.Mod.FullName + " " + o.Mod.Version + " to " + o.Latest).ToArray())));
            Results = found;
        }

        // A few worker threads share the list. Each reply, error and finish time goes into that mod's slot,
        // and Done counts finished mods for the notice's progress bar.
        const int Workers = 8;

        static void StartThreads(string[] urls, string[] replies, string[] errors, double[] doneAt, Stopwatch clock)
        {
            // .NET allows 2 connections per site by default, which would queue most of the requests.
            if (ServicePointManager.DefaultConnectionLimit < Workers) ServicePointManager.DefaultConnectionLimit = Workers;
            int next = -1;
            for (int w = 0; w < Workers; w++)
            {
                var t = new Thread(() =>
                {
                    int i;
                    while ((i = Interlocked.Increment(ref next)) < urls.Length)
                    {
                        try { replies[i] = Fetch(urls[i]); }
                        catch (Exception e) { errors[i] = e.GetType().Name + ": " + e.Message; }
                        doneAt[i] = clock.Elapsed.TotalSeconds;
                        Interlocked.Increment(ref Done);
                    }
                });
                t.IsBackground = true;
                t.Name = "ModUpdateCheck " + w;
                // The threads already running share the whole list, so they finish it without this one.
                try { t.Start(); }
                catch (Exception) { if (w == 0) throw; break; }
            }
        }

        static string Fetch(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = req.ReadWriteTimeout = 20000;
            req.UserAgent = "ModUpdateCheck/" + Plugin.Version;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var resp = req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream()))
                return reader.ReadToEnd();
        }

        // mods.yml is a YAML list with one "- manifestVersion: 1" entry per mod and its fields indented two spaces.
        // Only the few fields needed are read, so a full YAML parser isn't worth carrying.
        static List<InstalledMod> ReadProfile(string path)
        {
            var list = new List<InstalledMod>();
            string text = File.ReadAllText(path).Replace("\r", "");
            foreach (var entry in Regex.Split(text, @"^- ", RegexOptions.Multiline))
            {
                string full = Field(entry, "name");
                if (full == null) continue;
                // Locally imported mods (like your own) aren't on Thunderstore.
                if (Field(entry, "onlineSource") != "true") continue;
                string author = Field(entry, "authorName");
                var v = Regex.Match(entry, @"versionNumber:\s*\n\s+major: (\d+)\s*\n\s+minor: (\d+)\s*\n\s+patch: (\d+)");
                if (author == null || !v.Success || !full.StartsWith(author + "-"))
                {
                    Plugin.Log.LogWarning("Skipped " + full + ": its mods.yml entry isn't in the expected shape.");
                    continue;
                }
                list.Add(new InstalledMod
                {
                    FullName = full,
                    Author = author,
                    Name = full.Substring(author.Length + 1),
                    // Display names are package names, which can't hold spaces; Thunderstore's site shows _ as a space too.
                    DisplayName = (Field(entry, "displayName") ?? full).Replace('_', ' '),
                    Version = new Version(int.Parse(v.Groups[1].Value), int.Parse(v.Groups[2].Value), int.Parse(v.Groups[3].Value)),
                });
            }
            return list;
        }

        static string Field(string entry, string key)
        {
            var m = Regex.Match(entry, "^(?:  )?" + key + @": *(.+)$", RegexOptions.Multiline);
            if (!m.Success) return null;
            return m.Groups[1].Value.Trim().Trim('\'', '"');
        }

        // The reply's "latest" object holds the newest version's number. Its only nested values are string arrays,
        // so matching up to the first brace is safe.
        static Version ParseLatest(string json)
        {
            var m = Regex.Match(json, "\"latest\"\\s*:\\s*\\{[^{}]*?\"version_number\"\\s*:\\s*\"([^\"]+)\"");
            Version v;
            return m.Success && Version.TryParse(m.Groups[1].Value, out v) ? v : null;
        }
    }
}
