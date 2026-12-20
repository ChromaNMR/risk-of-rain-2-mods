// Where each saved run stands, for the saves screen: the game's own ending, such as "Victory!" or "Defeat!", abandoned by the
// player, or in progress. A save can't hold it, because the run ends after its last save.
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
    class RunStatus
    {
        // Tune the colours here. An ending has its own, from the game.
        static readonly Color OpenColour = Color.white;
        static readonly Color AbandonedColour = new Color(0.62f, 0.66f, 0.72f, 1f);

        public string Text;
        public Color Colour;
        public Sprite Icon;
        public bool Open, Abandoned;        // neither for a run the game ended

        public static RunStatus InProgress() { return new RunStatus { Text = "In Progress", Colour = OpenColour, Icon = Marks.InProgress, Open = true }; }

        public static RunStatus GivenUp() { return new RunStatus { Text = "Abandoned", Colour = AbandonedColour, Icon = Marks.Abandoned, Abandoned = true }; }

        public static RunStatus Ended(string name)
        {
            var ending = GameEndingCatalog.FindGameEndingDef(name);
            if (!ending) return new RunStatus { Text = "Finished", Colour = AbandonedColour };      // from a mod that is gone
            // Each ending has two colours, and which of them is dark differs, so the one that reads on a dark page is used.
            var colour = Bright(ending.foregroundColor) > Bright(ending.backgroundColor) ? ending.foregroundColor : ending.backgroundColor;
            colour.a = 1f;
            return new RunStatus { Text = Language.GetString(ending.endingTextToken), Colour = colour, Icon = ending.icon };
        }

        static float Bright(Color c) { return c.r * 0.3f + c.g * 0.6f + c.b * 0.1f; }
    }

    static class Endings
    {
        const string AbandonedName = "Abandoned";       // in place of one of the game's names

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
        static bool unwritten;
        static readonly Dictionary<string, Report> reports = new Dictionary<string, Report>();     // by file; null for one that can't be read

        static string FilePath { get { return Path.Combine(Store.Root, "Endings.txt"); } }
        static string HistoryDir;

        public static void Ended(string runId, GameEndingDef ending)
        {
            if (runId != null && ending) Set(runId, ending.cachedName);
        }

        // A save of a finished run was loaded, so the run is open until it ends again.
        public static void Reopened(string runId)
        {
            if (runId != null) Set(runId, "");
        }

        // The player's own word that a run won't be finished, or that it will be after all. Auto Resume goes by it too.
        public static void Abandon(string runId, bool abandoned)
        {
            Set(runId, abandoned ? AbandonedName : "");
            Store.MarkIfLast(runId, abandoned);
        }

        static void Set(string runId, string name)
        {
            Known()[runId] = new End { Name = name, At = DateTime.UtcNow };
            unwritten = true;
            Write();
        }

        // Call Write after the last one: an ending found in the game's history is kept.
        public static RunStatus Of(List<SaveFile> run)
        {
            string id = run[0].RunId ?? run[0].Id;
            // An ending from before the newest save was undone by loading the run and playing on.
            DateTime since = run.Max(f => f.SavedAt.ToUniversalTime());
            End end;
            if (Known().TryGetValue(id, out end))
            {
                if (end.Name.Length > 0 && end.At >= since) return end.Name == AbandonedName ? RunStatus.GivenUp() : RunStatus.Ended(end.Name);
                if (end.At > since) since = end.At;
            }
            string seed = run[0].Run.Seed.ToString(CultureInfo.InvariantCulture);
            Report report;
            lock (reports) report = reports.Values.Where(r => r != null && r.Seed == seed && r.At >= since).OrderByDescending(r => r.At).FirstOrDefault();
            if (report == null) return RunStatus.InProgress();
            known[id] = new End { Name = report.Ending, At = report.At };
            unwritten = true;
            return RunStatus.Ended(report.Ending);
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
        public static void Write()
        {
            if (!unwritten) return;
            unwritten = false;
            try { File.WriteAllLines(FilePath, known.Select(k => k.Key + "\t" + k.Value.Name + "\t" + k.Value.At.ToString("o", CultureInfo.InvariantCulture)).ToArray()); }
            catch (Exception e) { Plugin.Log.LogError("Could not record how the run ended: " + e); }
        }

        // Where the game keeps its history. Asked at startup, because Unity only answers on the main thread and the history is
        // read on another.
        public static void Init() { HistoryDir = Path.Combine(Path.Combine(Application.dataPath, "RunReports"), "History"); }

        // Read straight from the files: the game's own reader builds every item and stat of all the runs, and only the first
        // few lines are needed. A report never changes once written, so each is read once.
        public static void ReadHistory()
        {
            try
            {
                if (!Directory.Exists(HistoryDir)) return;
                foreach (var file in Directory.GetFiles(HistoryDir, "*.xml"))
                    lock (reports)
                        if (!reports.ContainsKey(file)) reports[file] = ReadReport(file);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not read the game's run history: " + e.Message); }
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
