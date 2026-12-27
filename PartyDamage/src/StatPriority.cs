// How much each of LookingGlass's stats matters to the player: which ones give way when the column under the objective runs out
// of room. LookingGlass's own settings aren't touched.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Configuration;

namespace PartyDamage
{
    // A line of LookingGlass's stats. One without a name, such as the title, is never hidden.
    class StatLine
    {
        public string Name, Text;
        public int Rows = 1;    // more when it is too long for the panel
    }

    static class StatPriority
    {
        public const int Pinned = 0, Last = 3;

        public static ConfigEntry<bool> On;
        static readonly ConfigEntry<string>[] lists = new ConfigEntry<string>[Last];
        static readonly Dictionary<string, int> levels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public static void Bind(ConfigFile config)
        {
            const string Section = "Stat Priority", Names = " Easier to change in a run: open the scoreboard and press Priority beside Stats. Names as LookingGlass shows them, with commas between.";
            On = config.Bind(Section, "Hide Stats To Make Room", true,
                "Only with LookingGlass, in Bars And Your Sources and Short. When its stats and the damage panel don't both fit above your skill icons, the least important stats hide until they do. They come back when there is room. " +
                "Off always shows every stat, and the damage panel gives up its graph, sources and players instead.");
            lists[0] = config.Bind(Section, "Pinned Stats", "Damage, Attack Speed", "These never hide, whatever it costs the damage panel." + Names);
            lists[1] = config.Bind(Section, "Priority 1 Stats", "Crit Chance, Regen, Armor, Speed, DPS", "These hide last." + Names);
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

        public static int Of(string name)
        {
            int level;
            return name == null ? Pinned : levels.TryGetValue(name, out level) ? level : Last;
        }

        // Stats in no list have the last level, so there is no list for that one.
        public static void Set(string name, int level)
        {
            if (Of(name) == level) return;
            for (int i = 0; i < Last; i++)
            {
                var names = lists[i].Value.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToList();
                int had = names.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                if (i == level) names.Add(name);
                if (had > 0 || i == level) lists[i].Value = string.Join(", ", names.ToArray());
            }
        }

        // "<style=x>Crit Chance</style>: 1%" is Crit Chance.
        public static List<StatLine> Split(string text)
        {
            var lines = text.Split('\n').Select(line =>
            {
                string plain = Regex.Replace(line, "<[^>]*>", "");
                int colon = plain.IndexOf(':');
                return new StatLine { Text = line, Name = colon > 0 ? plain.Substring(0, colon).Trim() : null };
            }).ToList();
            // LookingGlass's text ends in an empty line, which isn't drawn.
            while (lines.Count > 1 && lines[lines.Count - 1].Name == null && Regex.Replace(lines[lines.Count - 1].Text, "<[^>]*>", "").Trim().Length == 0)
                lines.RemoveAt(lines.Count - 1);
            return lines;
        }

        // The lines that take up no more than `most` rows, or null when hiding every stat from level `from` up isn't enough.
        // The highest number goes first, and within it the lowest on the screen. The order never changes.
        public static List<StatLine> Keep(List<StatLine> lines, int from, int most)
        {
            var keep = lines.ToList();
            int rows = keep.Sum(l => l.Rows);
            for (int level = Last; On.Value && level >= Math.Max(from, Pinned + 1) && rows > most; level--)
                for (int i = keep.Count - 1; i >= 0 && rows > most; i--)
                {
                    if (Of(keep[i].Name) != level) continue;
                    rows -= keep[i].Rows;
                    keep.RemoveAt(i);
                }
            return rows <= most ? keep : null;
        }

        // Every stat in either list, since the one in play and the one with the scoreboard open can differ.
        public static List<string> Together(List<string> play, List<string> board)
        {
            var all = play.ToList();
            int at = 0;
            foreach (string name in board)
            {
                int i = all.IndexOf(name);
                if (i >= 0) at = i + 1; else all.Insert(at++, name);
            }
            return all;
        }
    }
}
