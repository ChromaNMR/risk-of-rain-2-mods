// The top hits ledger: the biggest single hits across every run, each with the chain of hits just before it,
// kept in BepInEx/PartyDamage/top-hits.json and top-hits.csv so you can see what really causes the big numbers.
// The JSON is the store (read back at startup, so the list grows from run to run); the CSV is rewritten from it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PartyDamage
{
    // Public fields and [Serializable] are what Unity's JsonUtility needs.
    [Serializable]
    class ChainLine
    {
        public float amount;
        public int count = 1;
        public string cause;
    }

    [Serializable]
    class TopHit
    {
        public float amount;
        public string player;
        public string character;
        public string victim;
        public string scene;
        public int stage;
        public float runTime;
        public string run;          // the run's graph name, so hits from one run group together
        public string when;         // wall clock, yyyy-MM-dd HH:mm:ss
        public string cause;
        public string brief;
        public List<ChainLine> chain = new List<ChainLine>();
    }

    [Serializable]
    class TopHitFile
    {
        public List<TopHit> hits = new List<TopHit>();
    }

    static class Ledger
    {
        static TopHitFile data = new TopHitFile();
        static bool loaded, dirty;
        public static string JsonPath, CsvPath;

        static bool Enabled { get { return Plugin.ExportTopHits != null && Plugin.ExportTopHits.Value; } }
        static int Keep { get { return Math.Max(10, Plugin.TopHitsKept.Value); } }

        public static void Init()
        {
            string dir = Path.GetDirectoryName(Tracker.FilePath);
            JsonPath = Path.Combine(dir, "top-hits.json");
            CsvPath = Path.Combine(dir, "top-hits.csv");
        }

        // Read lazily, on the first hit that might belong, so a mod with the export off never touches the file.
        static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(JsonPath)) return;
                var file = JsonUtility.FromJson<TopHitFile>(File.ReadAllText(JsonPath));
                if (file != null && file.hits != null) data = file;
                data.hits = data.hits.OrderByDescending(h => h.amount).ToList();
            }
            catch (Exception e)
            {
                // Keep the unreadable file as it is: it is never overwritten with an empty list.
                Plugin.Log.LogError("PartyDamage could not read " + JsonPath + ", so the top hits export is off for this session: " + e);
                data = null;
            }
        }

        // True when a hit this big would make the list. Checked on every hit, so it stays cheap.
        public static bool Wants(float amount)
        {
            if (!Enabled) return false;
            Load();
            if (data == null) return false;
            return data.hits.Count < Keep || amount > data.hits[data.hits.Count - 1].amount;
        }

        public static void Add(TopHit hit)
        {
            if (data == null) return;
            int i = 0;
            while (i < data.hits.Count && data.hits[i].amount >= hit.amount) i++;
            data.hits.Insert(i, hit);
            if (data.hits.Count > Keep) data.hits.RemoveRange(Keep, data.hits.Count - Keep);
            dirty = true;
        }

        // Identical back-to-back hits become one line with a count, and only the last 40 lines are kept.
        public static List<ChainLine> Compress(IEnumerable<Hit> before)
        {
            var lines = new List<ChainLine>();
            foreach (var h in before)
            {
                var last = lines.Count > 0 ? lines[lines.Count - 1] : null;
                if (last != null && last.cause == h.Cause && Math.Round(last.amount) == Math.Round(h.Amount)) { last.count++; continue; }
                lines.Add(new ChainLine { amount = h.Amount, cause = h.Cause });
            }
            if (lines.Count > 40) lines.RemoveRange(0, lines.Count - 40);
            return lines;
        }

        // Writes both files when something changed since the last write. Called at stage starts, at run end and on the report key.
        public static void Flush()
        {
            if (!dirty || data == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(JsonPath));
                WriteAtomic(JsonPath, JsonUtility.ToJson(data, true));
                WriteAtomic(CsvPath, Csv());
                dirty = false;
            }
            catch (Exception e) { Plugin.Log.LogError("PartyDamage could not write the top hits: " + e); }
        }

        // Temp file first, so a crash mid-write can never leave a broken ledger that the next start refuses to read.
        static void WriteAtomic(string path, string text)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(true));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        // A name starting with one of these would run as a formula in a spreadsheet, so it gets an apostrophe before it.
        public static string Cell(string v)
        {
            v = v ?? "";
            if (v.Length > 0 && "=+-@\t\r".IndexOf(v[0]) >= 0) v = "'" + v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        static string Csv()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("Rank,Damage,Player,Character,Victim,Scene,Stage,Run Time (s),Run,Date,Cause,Chain Before\r\n");
            int rank = 0;
            foreach (var h in data.hits)
            {
                rank++;
                var chain = string.Join(" ; ", h.chain.Select(c => (c.count > 1 ? c.count + "x " : "") + Math.Round(c.amount).ToString("0", inv) + ": " + c.cause).ToArray());
                sb.Append(rank).Append(",").Append(Math.Round(h.amount).ToString("0", inv))
                  .Append(",").Append(Cell(h.player)).Append(",").Append(Cell(h.character)).Append(",").Append(Cell(h.victim))
                  .Append(",").Append(Cell(h.scene)).Append(",").Append(h.stage).Append(",").Append(h.runTime.ToString("0.0", inv))
                  .Append(",").Append(Cell(h.run)).Append(",").Append(Cell(h.when)).Append(",").Append(Cell(h.cause))
                  .Append(",").Append(Cell(chain)).Append("\r\n");
            }
            return sb.ToString();
        }
    }
}
