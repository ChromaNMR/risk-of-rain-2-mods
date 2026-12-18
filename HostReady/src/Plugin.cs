// HostReady: the lobby does not launch until every player in it has pressed Ready, even when the countdown reaches zero.
// Only the host needs it. Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace HostReady
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "HostReady", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.hostready";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> WaitForEveryone, HideClock, ShowHahaha, AlwaysAllowPause;

        void Awake()
        {
            Log = Logger;
            WaitForEveryone = Config.Bind("Lobby", "Wait For Everyone", true,
                "Host only. On: the run starts only when every player in the lobby has pressed Ready. Off: it starts when the countdown ends, as in the normal game.");
            HideClock = Config.Bind("Lobby", "Hide Countdown Clock", true,
                "Host only. Hides the lobby countdown, since it no longer starts the run. Off shows it, and it stops at zero. Does nothing with Wait For Everyone off.");
            ShowHahaha = Config.Bind("Lobby", "Show HAHAHA", false,
                "Off: once the countdown has ended, a line under the lobby box names who isn't ready. On: it scrolls HAHAHA instead.");
            AlwaysAllowPause = Config.Bind("Multiplayer Pause", "Always Allow Multiplayer Pause", false,
                "Host only. On: ticks the lobby's Allow Multiplayer Pause setting every time you host. You can still untick it for one lobby. Off: it starts unticked, as in the normal game.");

            var h = new Harmony(Guid);
            try
            {
                // Both found before either is patched, so a game update that removes one leaves the lobby as the game made it.
                var finishVote = Find(typeof(VoteController), "FinishVote");
                var updateElements = Find(typeof(VoteInfoPanelController), "UpdateElements");
                // The lobby's Ready button is a vote. When the vote ends (everyone voted, or the countdown
                // hit zero) the game calls VoteController.FinishVote, which starts the launch. Skipping it
                // while any player has not voted leaves the lobby as it was; the game calls it again every frame.
                h.Patch(finishVote, prefix: new HarmonyMethod(typeof(Hooks), "BeforeFinishVote"));
                // The vote panel redraws here every frame: the countdown clock is hidden and the strip drawn.
                h.Patch(updateElements, postfix: new HarmonyMethod(typeof(Hooks), "AfterUpdateElements"));
                Log.LogInfo("HostReady loaded.");
            }
            catch (Exception e)
            {
                Log.LogError("Wait For Everyone failed to start and is off: " + e);
                Undo(h);
            }
            MultiplayerPause.Apply();
            SettingsPage.Add(this, Config, Log, "The lobby waits for every player to press Ready. For the host.");
        }

        internal static MethodInfo Find(Type type, string method)
        {
            var found = AccessTools.Method(type, method);
            if (found == null) throw new MissingMethodException("The game changed: " + type.Name + "." + method + " not found");
            return found;
        }

        internal static void Undo(Harmony h)
        {
            try { h.UnpatchSelf(); }
            catch (Exception e) { Log.LogWarning("Some hooks could not be removed: " + e.Message); }
        }
    }

    static class Hooks
    {
        // How long the countdown has sat at zero without the lobby launching.
        static float zeroSince = -1f;

        // False only for the lobby's vote, on the host, while a player in it has not pressed Ready.
        // Any error lets the game carry on as normal, so a bug here never traps a lobby.
        public static bool BeforeFinishVote(VoteController __instance)
        {
            try
            {
                if (!Plugin.WaitForEveryone.Value || !NetworkServer.active) return true;
                if (!__instance.GetComponent<PreGameController>()) return true;
                return EveryoneIsReady(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("FinishVote check failed, letting the game launch: " + e);
                return true;
            }
        }

        // A vote whose player object is gone belongs to someone who left, so it is not waited on.
        static bool EveryoneIsReady(VoteController vote)
        {
            int n = vote.GetVoteCount();
            for (int i = 0; i < n; i++)
            {
                var v = vote.GetVote(i);
                if (v.networkUserObject && !v.receivedVote) return false;
            }
            return true;
        }

        // The game's state enum and its property are not public; the backing int is 0 while still in the lobby.
        static bool IsIdle(PreGameController pgc)
        {
            return Traverse.Create(pgc).Field("pregameStateInternal").GetValue<int>() == 0;
        }

        // The clock is made see-through rather than switched off. Switched off, it gives up its place in the
        // panel's row and the lock-in icons slide right into the gap; see-through, it keeps its place.
        static void SetClock(GameObject clock, bool hidden)
        {
            if (!clock) return;
            var group = clock.GetComponent<CanvasGroup>();
            if (!group)
            {
                if (!hidden) return;
                group = clock.AddComponent<CanvasGroup>();
            }
            group.alpha = hidden ? 0f : 1f;
            group.blocksRaycasts = !hidden;
            group.interactable = !hidden;
        }

        // Runs on every player's screen, and only for the lobby's vote panel; other votes (such as the
        // end-of-run vote) keep their clock. The clock is hidden only for the host, where HostReady makes it meaningless. A
        // guest can't tell whether the host has HostReady, and without it the lobby still launches at zero.
        // The launch normally follows a zero countdown within a frame, so the strip appears only after the
        // countdown has held at zero for a moment.
        public static void AfterUpdateElements(VoteInfoPanelController __instance)
        {
            try
            {
                var vote = __instance.voteController;
                if (!vote || !vote.GetComponent<PreGameController>()) return;
                SetClock(__instance.timerPanelObject, NetworkServer.active && Plugin.WaitForEveryone.Value && Plugin.HideClock.Value);

                bool stuck = vote.timerIsActive && vote.timer <= 0f
                    && PreGameController.instance
                    && IsIdle(PreGameController.instance);
                if (!stuck) { zeroSince = -1f; Strip.Hide(); return; }
                if (zeroSince < 0f) zeroSince = Time.unscaledTime;
                if (Time.unscaledTime - zeroSince < 0.5f) return;
                Strip.Show(__instance, vote);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Lobby vote panel update failed: " + e);
            }
        }
    }
}
