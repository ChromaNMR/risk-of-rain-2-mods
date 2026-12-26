// How saves and runs are named everywhere they are shown: the saves screen, the lobby strip, chat and the console.
using System;
using System.Globalization;
using System.Linq;
using RoR2;

namespace RainCheck
{
    static class Names
    {
        // A middle dot between parts of a label. Escaped, because csc reads a source file without a byte order mark
        // in the system code page, which garbles a literal one.
        public const string Sep = " \u00B7 ";

        // The stage's own name, without a group prefix: "Hidden Realm: Bazaar Between Time" becomes
        // "Bazaar Between Time", which keeps the label short enough to read at full size.
        public static string Place(SaveFile f)
        {
            var scene = SceneCatalog.GetSceneDefFromSceneName(f.Run.Scene);
            string place = scene ? Language.GetString(scene.nameToken) : f.Run.Scene;
            int colon = place.IndexOf(": ", StringComparison.Ordinal);
            return colon > 0 && colon + 2 < place.Length ? place.Substring(colon + 2) : place;
        }

        // "Eclipse", as the game's menus call it, or the game's internal name when the mode's mod is gone.
        public static string Mode(string gameMode)
        {
            var run = GameModeCatalog.FindGameModePrefabComponent(gameMode);
            return run ? Language.GetString(run.nameToken) : gameMode;
        }

        public static string Stage(SaveFile f) { return "Stage " + (f.Run.StageClearCount + 1); }

        // "Stage 22, Wetland Aspect"
        public static string StagePlace(SaveFile f) { return Stage(f) + ", " + Place(f); }

        // The run timer: "2:41:00" from an hour on, "12:40" before.
        public static string Clock(float seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return t.TotalHours >= 1
                ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds)
                : string.Format("{0}:{1:00}", (int)t.TotalMinutes, t.Seconds);
        }

        public static string When(DateTime at) { return at.ToString("d MMM HH:mm", CultureInfo.InvariantCulture); }

        // For a save on the saves screen.
        public static string Kind(SaveFile f) { return f.IsAutosave ? "Autosave" : "Manual Save"; }

        // One line for chat and the console: "Stage 22, Wetland Aspect, 2:41:00, 9 Dec 18:20", "Autosave: " first for an autosave.
        public static string OneLine(SaveFile f)
        {
            return (f.IsAutosave ? "Autosave: " : "") + StagePlace(f) + ", " + Clock(f.Run.Stopwatch) + ", " + When(f.SavedAt);
        }

        // How long ago a save was made, in days: what a player remembers, where a date alone has to be worked out.
        public static string Ago(DateTime at)
        {
            int days = (DateTime.Now.Date - at.Date).Days;
            return days <= 0 ? "Today" : days == 1 ? "Yesterday" : days + " Days Ago";
        }

        // "Yesterday, 23:23" or "Wed 16 Dec, 22:10", with the year in place of the time once it is another one.
        public static string Played(DateTime at)
        {
            if ((DateTime.Now.Date - at.Date).Days <= 1) return Ago(at) + at.ToString(", HH:mm", CultureInfo.InvariantCulture);
            return at.ToString(at.Year == DateTime.Now.Year ? "ddd d MMM, HH:mm" : "ddd d MMM yyyy", CultureInfo.InvariantCulture);
        }

        // The survivor's own name, or the game's internal one when its mod is gone.
        public static string Survivor(string bodyName)
        {
            var prefab = BodyCatalog.FindBodyPrefab(bodyName);
            var body = prefab ? prefab.GetComponent<CharacterBody>() : null;
            return body ? Language.GetString(body.baseNameToken) : bodyName;
        }

        // "162.7M", since a long run's damage has too many digits to compare.
        public static string Number(ulong n)
        {
            string[] units = { "", "K", "M", "B", "T" };
            double v = n;
            int unit = 0;
            while (v >= 999.95 && unit < units.Length - 1) { v /= 1000; unit++; }
            return v.ToString(unit == 0 ? "0" : "0.0", CultureInfo.InvariantCulture) + units[unit];
        }
    }
}
