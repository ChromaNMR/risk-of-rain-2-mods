// Decides which of LookingGlass's stats give way when the column under the objective runs out of room. The order on screen
// never changes, and LookingGlass's own settings aren't touched.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using UnityEngine;

namespace PartyDamage
{
    static class StatPriority
    {
        const int Pinned = 0, Last = 3;
        const float Settle = 4f;    // extra room needed before a stat comes back, so one on the edge doesn't blink

        static ConfigEntry<bool> on;
        static readonly ConfigEntry<string>[] lists = new ConfigEntry<string>[Last];
        static readonly Dictionary<string, int> levels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        static int shown;           // lines of text put in the panel the last time it was filled
        static bool failed;

        public static void Bind(ConfigFile config)
        {
            const string Section = "Stat Priority", Names = " Names as LookingGlass shows them, with commas between.";
            on = config.Bind(Section, "Hide Stats To Make Room", true,
                "Only with LookingGlass, in Bars And Your Sources and Short. When its stats and the damage panel don't both fit above your skill icons, the least important stats hide until they do. They come back when there is room. " +
                "Off always shows every stat, and the live graph and your top sources get smaller or hide instead.");
            lists[0] = config.Bind(Section, "Pinned Stats", "Damage, Attack Speed", "These never hide, whatever it costs the rest of the panel." + Names);
            lists[1] = config.Bind(Section, "Priority 1 Stats", "Crit Chance, Regen, Armor, Speed, DPS", "These hide last, after the live graph has shrunk." + Names);
            lists[2] = config.Bind(Section, "Priority 2 Stats", "Bleed Chance, Jumps, Mountain Shrines, Luck, Curse, Max Shield",
                "These hide once every stat that isn't in any of the lists is hidden." + Names);
            foreach (var list in lists) list.SettingChanged += (sender, change) => Read();
            Read();
        }

        static void Read()
        {
            levels.Clear();
            // Pinned last, so a stat that is in two lists keeps the safer place.
            for (int level = Last - 1; level >= Pinned; level--)
                foreach (string name in lists[level].Value.Split(','))
                    if (name.Trim().Length > 0) levels[name.Trim()] = level;
        }

        class Line
        {
            public string Text;
            public int Level;
        }

        // "<style=x>Crit Chance</style>: 1%" is Crit Chance. The title and blank lines have no name, and stay.
        static int LevelOf(string line)
        {
            string plain = Regex.Replace(line, "<[^>]*>", "");
            int colon = plain.IndexOf(':'), level;
            if (colon < 1) return Pinned;
            return levels.TryGetValue(plain.Substring(0, colon).Trim(), out level) ? level : Last;
        }

        // `text` with the least important stats taken out, as many as it takes for the panel to fit.
        public static string Fit(string text)
        {
            if (failed || !on.Value || string.IsNullOrEmpty(text)) { shown = 0; return text; }
            // Counted here and not in the panel, which leaves out the empty line LookingGlass's text ends with.
            int now = shown;
            var lines = text.Split('\n').Select(t => new Line { Text = t, Level = LevelOf(t) }).ToList();
            shown = lines.Count;
            try
            {
                float free, line;
                if (now == 0 || !PlayerBars.StatsRoom(out free, out line)) return text;
                var keep = Choose(lines, free, line, now);
                if (keep.Count > now) keep = Choose(lines, free - Settle, line, now);
                shown = keep.Count;
                return keep.Count == lines.Count ? text : string.Join("\n", keep.Select(l => l.Text).ToArray());
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("Stat priorities failed, so every stat shows: " + e);
                return text;
            }
        }

        // Tries the steps in order and takes the first that fits. Each gives up a little more: first the stats in no list, then some
        // of the graph, then priority 2, and so on. `free` is what is left under the players with `now` lines in the panel.
        static List<Line> Choose(List<Line> lines, float free, float line, int now)
        {
            foreach (var step in Steps)
            {
                int most = now + Mathf.FloorToInt((free - PlayerBars.ExtrasHeight(step.Sources, step.Graph)) / line);
                var keep = Keep(lines, step.From, most);
                if (keep != null) return keep;
            }
            return lines.Where(l => l.Level == Pinned).ToList();
        }

        class Step
        {
            public bool Sources;
            public float Graph;
            public int From;        // stats from this level up may hide
        }

        static readonly Step[] Steps =
        {
            new Step { Sources = true, Graph = 108f, From = Last + 1 },
            new Step { Sources = true, Graph = 108f, From = 3 },
            new Step { Sources = true, Graph = 85f, From = 3 },
            new Step { Sources = true, Graph = 85f, From = 2 },
            new Step { Sources = true, Graph = 70f, From = 2 },
            new Step { Sources = true, Graph = 70f, From = 1 },
            new Step { Sources = true, From = 1 },
            new Step { From = 1 }
        };

        // The lines with no more than `most` left, or null when hiding every stat from `from` up isn't enough.
        // The highest number goes first, and within it the lowest on the screen.
        static List<Line> Keep(List<Line> lines, int from, int most)
        {
            var keep = lines.ToList();
            for (int level = Last; level >= from && keep.Count > most; level--)
                for (int i = keep.Count - 1; i >= 0 && keep.Count > most; i--)
                    if (keep[i].Level == level) keep.RemoveAt(i);
            return keep.Count <= most ? keep : null;
        }
    }
}
