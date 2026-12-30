// Wait For Everyone: the lobby does not launch until every player in it has pressed Ready, even when the countdown reaches
// zero. WaitingLine.cs draws who it is waiting for. LobbyTools starts it, apart from saving and the other lobby features.
using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace RainCheck
{
    static class ReadyWait
    {
        internal static ConfigEntry<bool> WaitForEveryone, HideClock, ShowLine, ShowHahaha;

        // HostReady's Always Allow Multiplayer Pause was on. Lobby Setup keeps that choice here, so LobbyTools hands it over.
        internal static bool PauseWasAllowed { get; private set; }

        public static void Bind(ConfigFile config)
        {
            const string wait = "Wait For Everyone";
            // Before the setting is made, which writes it to the file.
            bool isNew = !File.Exists(config.ConfigFilePath) || !File.ReadAllLines(config.ConfigFilePath).Any(l => l.StartsWith(wait));
            WaitForEveryone = config.Bind("Lobby", wait, false,
                "Host only. On: the run starts only when every player in the lobby has pressed Ready, 1 second after the last one. Off: it starts when the countdown ends, as in the normal game. Also in the lobby, under Lobby Setup.");
            HideClock = config.Bind("Lobby", "Hide Countdown Clock", false,
                "Host only. On: hides the lobby countdown while Wait For Everyone is on, since it no longer starts the run. Off: it shows, and stops at zero. Does nothing with Wait For Everyone off.");
            ShowLine = config.Bind("Lobby", "Show Waiting Line", true,
                "On: once the countdown has ended, a line under the lobby box names who isn't ready. Off: nothing is shown. Only changes your own screen, in your own lobby or a friend's.");
            ShowHahaha = config.Bind("Lobby", "Show HAHAHA", false,
                "On: instead of the waiting line, the Lobby title rolls over into a panel like the one in a run, with how long you have waited and a difficulty bar. The bar starts polite, gets ruder the longer somebody isn't ready, and reaches HAHAHA after 2 minutes. Press the panel to put the title back, and the striped edge under the title to bring the panel out again. With several people missing it says how many, not who. Off: the line names them. Does nothing with Show Waiting Line off.");
            try { CarryOver(isNew); }
            catch (Exception e) { Plugin.Log.LogWarning("Could not carry over HostReady's settings: " + e.Message); }
        }

        // This was a mod of its own, HostReady, until 0.12.0. Its settings are copied the first time, and at every launch while it
        // is still installed, since its own are the ones that count until it is removed. Its file is left alone.
        static void CarryOver(bool isNew)
        {
            string path = System.IO.Path.Combine(Paths.ConfigPath, LobbyTools.HostReady + ".cfg");
            if (!File.Exists(path) || !isNew && !LobbyTools.HasHostReady) return;
            var old = new ConfigFile(path, false) { SaveOnConfigSet = false };
            WaitForEveryone.Value = old.Bind("Lobby", "Wait For Everyone", true).Value;
            HideClock.Value = old.Bind("Lobby", "Hide Countdown Clock", true).Value;
            ShowHahaha.Value = old.Bind("Lobby", "Show HAHAHA", false).Value;
            PauseWasAllowed = old.Bind("Multiplayer Pause", "Always Allow Multiplayer Pause", false).Value;
            Plugin.Log.LogInfo("Carried over your settings from HostReady.");
        }

        public static void Start(Harmony h)
        {
            // All found before any is patched, so a game update that removes one leaves the lobby as the game made it.
            var finishVote = LobbyTools.Find(typeof(VoteController), "FinishVote");
            var serverUpdate = LobbyTools.Find(typeof(VoteController), "ServerUpdate");
            var updateElements = LobbyTools.Find(typeof(VoteInfoPanelController), "UpdateElements");
            // The lobby's Ready button is a vote. When the vote ends (everyone voted, or the countdown
            // hit zero) the game calls VoteController.FinishVote, which starts the launch. Skipping it
            // while any player has not voted leaves the lobby as it was; the game calls it again every frame.
            h.Patch(finishVote, prefix: new HarmonyMethod(typeof(ReadyWait), "BeforeFinishVote"));
            h.Patch(serverUpdate, prefix: new HarmonyMethod(typeof(ReadyWait), "BeforeServerUpdate"));
            // The vote panel redraws here every frame: the countdown clock is hidden and the line drawn.
            h.Patch(updateElements, postfix: new HarmonyMethod(typeof(ReadyWait), "AfterUpdateElements"));
        }

        // Once the last player is ready the game cuts the countdown to a few seconds, in case somebody changes their mind. When
        // everyone had to press Ready there is nobody left to wait for, so it is this long instead.
        const float ReadySeconds = 1f;
        static VoteController lobbyVote;
        static float gameSeconds;       // what the game had, for when Wait For Everyone is turned off again

        public static void BeforeServerUpdate(VoteController __instance)
        {
            if (__instance != lobbyVote)
            {
                if (!__instance.GetComponent<PreGameController>()) return;
                lobbyVote = __instance;
                gameSeconds = __instance.minimumTimeBeforeProcessing;
            }
            __instance.minimumTimeBeforeProcessing = WaitForEveryone.Value ? Mathf.Min(gameSeconds, ReadySeconds) : gameSeconds;
        }

        // How long the countdown has sat at zero without the lobby launching.
        static float zeroSince = -1f;

        // False only for the lobby's vote, on the host, while a player in it has not pressed Ready.
        // Any error lets the game carry on as normal, so a bug here never traps a lobby.
        public static bool BeforeFinishVote(VoteController __instance)
        {
            try
            {
                if (!WaitForEveryone.Value || !NetworkServer.active) return true;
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
        // end-of-run vote) keep their clock. The clock is hidden only for the host, where the wait makes it meaningless. A
        // guest can't tell whether the host waits, and without that the lobby still launches at zero.
        // The launch normally follows a zero countdown within a frame, so the strip appears only after the
        // countdown has held at zero for a moment.
        public static void AfterUpdateElements(VoteInfoPanelController __instance)
        {
            try
            {
                var vote = __instance.voteController;
                if (!vote || !vote.GetComponent<PreGameController>()) return;
                SetClock(__instance.timerPanelObject, NetworkServer.active && WaitForEveryone.Value && HideClock.Value);

                bool stuck = ShowLine.Value && vote.timerIsActive && vote.timer <= 0f
                    && PreGameController.instance
                    && IsIdle(PreGameController.instance);
                if (!stuck) { zeroSince = -1f; WaitingLine.Hide(); return; }
                if (zeroSince < 0f) zeroSince = Time.unscaledTime;
                if (Time.unscaledTime - zeroSince < 0.5f) return;
                WaitingLine.Show(__instance, vote);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Lobby vote panel update failed: " + e);
            }
        }
    }
}
