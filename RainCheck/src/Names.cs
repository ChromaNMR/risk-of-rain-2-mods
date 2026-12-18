// How saves and runs are named everywhere they are shown: the Load list, the lobby strip, chat and the console.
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

        // "Autosave" or "Save", for the second line of a save in the Load list.
        public static string Kind(SaveFile f) { return f.IsAutosave ? "Autosave" : "Save"; }

        // One line for chat and the console: "Stage 22, Wetland Aspect, 2:41:00, 9 Dec 18:20", "Autosave: " first for an autosave.
        public static string OneLine(SaveFile f)
        {
            return (f.IsAutosave ? "Autosave: " : "") + StagePlace(f) + ", " + Clock(f.Run.Stopwatch) + ", " + When(f.SavedAt);
        }

        // When the run started, read from its id ("20261114-221547-29d617"): "14 Nov Run". The newest save's date
        // stands in for an id in another form.
        public static string RunStarted(string runId, DateTime fallback)
        {
            DateTime started;
            if (runId != null && runId.Length >= 15 &&
                DateTime.TryParseExact(runId.Substring(0, 15), "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out started))
                return started.ToString("d MMM", CultureInfo.InvariantCulture) + " Run";
            return fallback.ToString("d MMM", CultureInfo.InvariantCulture) + " Run";
        }

        // Who played: player names in multiplayer, the survivor in solo.
        public static string Who(SaveFile f)
        {
            if (f.Multiplayer) return string.Join(", ", f.Players.Select(p => p.Name).ToArray());
            var p0 = f.Players.FirstOrDefault();
            if (p0 == null) return "";
            var prefab = BodyCatalog.FindBodyPrefab(p0.Body);
            var body = prefab ? prefab.GetComponent<CharacterBody>() : null;
            return body ? Language.GetString(body.baseNameToken) : p0.Body;
        }
    }
}
