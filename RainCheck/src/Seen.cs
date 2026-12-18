// Mark All Seen: with the setting on, every NEW tag on the local profile is cleared (logbook, characters, skills,
// skins, artifacts) and kept clear. Locked items are left alone, so they still show NEW once unlocked, until the next sweep.
// Sweeps run when the setting turns on, on the title screen, when the pause menu opens, on an unlock and at run end:
// item logbook entries turn NEW on pickup without an unlock event, so those wait for the next pause or run end.
using System;
using System.Collections.Generic;
using HarmonyLib;
using RoR2;

namespace RainCheck
{
    static class Seen
    {
        public static void Init()
        {
            UserProfile.onUnlockableGranted += (profile, def) => Hooks.Safe("marking everything seen", Sweep);
        }

        public static void Toggle()
        {
            Plugin.MarkAllSeen.Value = !Plugin.MarkAllSeen.Value;
            if (Plugin.MarkAllSeen.Value) Sweep();
        }

        public static void Sweep()
        {
            if (!Plugin.MarkAllSeen.Value) return;
            var user = LocalUserManager.GetFirstLocalUser();
            var profile = user != null ? user.userProfile : null;
            if (profile == null) return;

            var root = Traverse.Create(typeof(ViewablesCatalog)).Field("rootNode").GetValue<ViewablesCatalog.Node>();
            if (root == null) return;
            var names = new List<string>();
            foreach (var node in root.Descendants())
                if (!node.isFolder && node.shouldShowUnviewed != null && node.shouldShowUnviewed(profile)) names.Add(node.fullName);
            if (names.Count == 0) return;
            foreach (var n in names) profile.MarkViewableAsViewed(n);
            profile.RequestEventualSave();
            Plugin.Log.LogInfo("Mark All Seen: marked " + names.Count + " items as seen.");
        }
    }
}
