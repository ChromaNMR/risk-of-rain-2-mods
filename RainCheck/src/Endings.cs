// How each saved run ended, for the saves screen: the game's own ending, such as "Victory!" or "Defeat!", or none for a run
// that can still be carried on. A save can't hold it, because the run ends after its last save.
// RainCheck writes down the ending of every run it keeps track of. For runs that ended before it did, the game's own run
// history has the ending and the run's seed. The game keeps only the last 30 runs there, so what is found is written down too.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RoR2;
using UnityEngine;
using Path = System.IO.Path;

namespace RainCheck
{
    static class Endings
    {
        class End
        {
            public string Name;         // the game's name for the ending; empty when the run was picked up again
            public DateTime At;         // UTC
        }

        class Report
        {
            public string Seed, Ending;
            public DateTime At;         // UTC
        }

        static Dictionary<string, End> known;       // by run id
        static readonly Dictionary<string, Report> reports = new Dictionary<string, Report>();     // by file; null for one that can't be read

        static string FilePath { get { return Path.Combine(Store.Root, "Endings.txt"); } }
        static string HistoryDir { get { return Path.Combine(Path.Combine(Application.dataPath, "RunReports"), "History"); } }

        public static void Ended(string runId, GameEndingDef ending)
        {
            if (runId != null && ending) Set(runId, ending.cachedName, DateTime.UtcNow);
        }

        // A save of a finished run was loaded, so the run is open until it ends again.
        public static void Reopened(string runId)
        {
            if (runId != null) Set(runId, "", DateTime.UtcNow);
        }

        // Null while the run is in progress.
        public static GameEndingDef Of(List<SaveFile> run)
        {
            string id = run[0].RunId ?? run[0].Id;
            // An ending from before the newest save was undone by loading the run and playing on.
            DateTime since = run.Max(f => f.SavedAt.ToUniversalTime());
            End end;
            if (Known().TryGetValue(id, out end))
            {
                if (end.Name.Length > 0 && end.At >= since) return GameEndingCatalog.FindGameEndingDef(end.Name);
                if (end.At > since) since = end.At;
            }
            string seed = run[0].Run.Seed.ToString(CultureInfo.InvariantCulture);
            var report = History().Where(r => r.Seed == seed && r.At >= since).OrderByDescending(r => r.At).FirstOrDefault();
            if (report == null) return null;
            Set(id, report.Ending, report.At);
            return GameEndingCatalog.FindGameEndingDef(report.Ending);
        }

        static Dictionary<string, End> Known()
        {
            if (known != null) return known;
            known = new Dictionary<string, End>();
            try
            {
                if (!File.Exists(FilePath)) return known;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var parts = line.Split('\t');
                    DateTime at;
                    if (parts.Length == 3 && DateTime.TryParse(parts[2], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out at))
                        known[parts[0]] = new End { Name = parts[1], At = at };
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Could not read how past runs ended: " + e); }
            return known;
        }

        // A failure is logged and only costs the ending shown for that run.
        static void Set(string runId, string name, DateTime at)
        {
            Known()[runId] = new End { Name = name, At = at };
            try { File.WriteAllLines(FilePath, known.Select(k => k.Key + "\t" + k.Value.Name + "\t" + k.Value.At.ToString("o", CultureInfo.InvariantCulture)).ToArray()); }
            catch (Exception e) { Plugin.Log.LogError("Could not record how the run ended: " + e); }
        }

        // Read straight from the files: the game's own reader builds every item and stat of all the runs, and only the first
        // few lines are needed. A report never changes once written, so each is read once.
        static IEnumerable<Report> History()
        {
            try
            {
                if (Directory.Exists(HistoryDir))
                    foreach (var file in Directory.GetFiles(HistoryDir, "*.xml"))
                        if (!reports.ContainsKey(file)) reports[file] = ReadReport(file);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not read the game's run history: " + e.Message); }
            return reports.Values.Where(r => r != null);
        }

        static Report ReadReport(string file)
        {
            try
            {
                var start = new char[2000];
                int length;
                using (var reader = new StreamReader(file)) length = reader.ReadBlock(start, 0, start.Length);
                string text = new string(start, 0, length);
                string seed = Value(text, "seed"), ending = Value(text, "gameEnding"), at = Value(text, "snapshotTimeUtc");
                if (seed == null || ending == null || at == null) return null;
                return new Report { Seed = seed, Ending = ending, At = DateTime.FromBinary(long.Parse(at, CultureInfo.InvariantCulture)).ToUniversalTime() };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Run history file " + Path.GetFileName(file) + " could not be read: " + e.Message);
                return null;
            }
        }

        static string Value(string xml, string name)
        {
            var m = Regex.Match(xml, "<" + name + ">([^<]+)</" + name + ">");
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
