// Keeps the lobby's survivor grid on the survivor each player really has. The game moves the highlight only on a click and passes
// a pick on only when it differs from the one in the player's profile. A loaded save changes the survivor without either, so the
// highlight stayed on the old one, and clicking that one to go back did nothing. Also there for a friend who has RainCheck.
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;

namespace RainCheck
{
    static class SurvivorGrid
    {
        const float PickDelay = 2f;     // for a friend's pick to reach the host and come back
        const float RetryDelay = 0.5f;  // while the survivor has no icon to highlight

        static readonly MethodInfo SetPicked = AccessTools.PropertySetter(typeof(CharacterSelectBarController), "pickedIcon");
        static CharacterSelectBarController bar;
        static bool byProfile, disabled;
        static float quietUntil;

        // The game picks the profile's survivor each time the grid is shown, which is not the player's own pick.
        public static void BeforeProfilePick() { byProfile = true; }
        public static void AfterProfilePick() { byProfile = false; }

        // After every pick, also of the icon already highlighted.
        public static void AfterPick(SurvivorIconController icon)
        {
            if (byProfile || !PreGameController.instance || !icon || !icon.survivorDef || !icon.survivorIsAvailable) return;
            var user = Me();
            if (!user || user.GetSurvivorPreference() == icon.survivorDef) return;
            user.SetSurvivorPreferenceClient(icon.survivorDef);
            quietUntil = Time.unscaledTime + PickDelay;
        }

        // Every frame in the lobby.
        public static void Update(CharacterSelectController lobby)
        {
            if (disabled) return;
            try { Step(lobby); }
            catch (Exception e)
            {
                disabled = true;
                Plugin.Log.LogError("Keeping the survivor grid's highlight right failed and is off until the next launch: " + e);
            }
        }

        static void Step(CharacterSelectController lobby)
        {
            byProfile = false;      // in case the game's pick failed before it was cleared
            if (!bar) bar = lobby.GetComponentInChildren<CharacterSelectBarController>(true);
            var user = Me();
            if (!bar || !user) return;
            var survivor = user.GetSurvivorPreference();
            if (!survivor) return;
            if (bar.pickedIcon && bar.pickedIcon.survivorDef == survivor) { quietUntil = 0f; return; }
            if (Time.unscaledTime < quietUntil) return;
            quietUntil = Time.unscaledTime + RetryDelay;
            // Set directly, because the game's own pick would also save it in the profile. Never one that isn't available: the game
            // answers that by picking another survivor.
            var icon = bar.GetComponentsInChildren<SurvivorIconController>(true).FirstOrDefault(i => i.survivorDef == survivor && i.survivorIsAvailable);
            if (icon) SetPicked.Invoke(bar, new object[] { icon });
        }

        static NetworkUser Me()
        {
            var user = LocalUserManager.GetFirstLocalUser();
            return user == null ? null : user.currentNetworkUser;
        }
    }
}
