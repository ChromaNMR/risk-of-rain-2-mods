// Skip To Lobby: pressing Multiplayer opens the multiplayer menu as always, waits for the Steam lobby the menu makes, then
// hosts, as pressing Create Multiplayer Game and Start Game would.
// It starts from the button, not from the menu opening, because the game opens that menu by itself in two other cases: after
// leaving a lobby, where hosting again would leave no way out, and after accepting a friend's invite.
using System;
using System.Reflection;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using RoR2.UI.MainMenu;
using UnityEngine;

namespace QuickLobby
{
    static class Skip
    {
        const float GiveUpAfter = 10f;      // seconds on the menu; Steam normally makes the lobby in under one

        static bool waiting;                // Multiplayer was pressed and the lobby isn't open yet
        static float openedAt = -1f;        // when the menu opened, or -1 before it has
        // What the menu opened on. It keeps the screen it was last left on, so this isn't always the first one.
        static MultiplayerMenuController.Subview openedOn;
        static FieldInfo onlineCheck;       // set while the menu checks that online play is allowed, then null

        public static void FindFields()
        {
            onlineCheck = AccessTools.Field(typeof(MultiplayerMenuController), "checkCanPlayOnlineCoroutine");
            if (onlineCheck == null) throw new MissingFieldException("The game changed: MultiplayerMenuController.checkCanPlayOnlineCoroutine not found");
        }

        // The Multiplayer button makes two calls: one opens the menu, then this one says it is for online play. Only the main
        // menu's buttons make it. TitleMenuController.OnMultiplayerButtonPressed looks like the button's own, but nothing calls it.
        public static void AfterMultiplayerPressed(bool isInternet)
        {
            var menu = MainMenuController.instance;
            waiting = isInternet && Plugin.SkipToLobby.Value && menu && menu.desiredMenuScreen == menu.multiplayerMenuScreen;
            openedAt = -1f;
        }

        // Before the menu makes its Steam lobby, which takes its visibility from here. The game never sets it, so without this
        // every lobby starts Private.
        public static void BeforeMenuOpens()
        {
            if (!Plugin.SkipToLobby.Value) return;
            try { Remembered.Apply(); }
            catch (Exception e) { Plugin.Log.LogError("Could not set the game mode and visibility from last time: " + e); }
        }

        public static void AfterMenuCloses()
        {
            waiting = false;
        }

        public static void AfterMenuUpdate(MultiplayerMenuController __instance)
        {
            if (!waiting) return;
            try { Step(__instance); }
            catch (Exception e)
            {
                waiting = false;
                Plugin.Log.LogError("Skip To Lobby failed, so the multiplayer menu stays open: " + e);
            }
        }

        static void Step(MultiplayerMenuController menu)
        {
            if (openedAt < 0f)
            {
                openedAt = Time.unscaledTime;
                openedOn = menu.GetCurrentSubview();
            }
            string stop = WhyStop(menu);
            if (stop != null)
            {
                waiting = false;
                Plugin.Log.LogInfo("Staying on the multiplayer menu: " + stop);
                return;
            }
            if (!Ready(menu)) return;

            waiting = false;
            // Opening the host screen fills in the server name and swaps a game mode you don't own for one you do. It is also
            // the right place to be left if hosting fails.
            menu.SetSubview(MultiplayerMenuController.Subview.HostGame);
            // What the Start Game button sends.
            RoR2.Console.instance.SubmitCmd((NetworkUser)null, "host 1", false);
            Plugin.Log.LogInfo("Opened a lobby " + (Time.unscaledTime - openedAt).ToString("0.0") + " seconds after the multiplayer menu.");
        }

        // Anything that means a lobby of your own is no longer what was asked for.
        static string WhyStop(MultiplayerMenuController menu)
        {
            var lobby = PlatformSystems.lobbyManager;
            if (menu.GetCurrentSubview() != openedOn) return "another screen was opened";
            if (SimpleDialogBox.instancesList.Count > 0) return "the game is showing a message";
            if (lobby.awaitingJoin) return "joining someone else's lobby";
            if (lobby.isInLobby && lobby.GetLobbyMemberCount() > 1) return "already in a lobby with other players";
            if (Time.unscaledTime - openedAt > GiveUpAfter) return "no lobby after " + GiveUpAfter + " seconds";
            return null;
        }

        static bool Ready(MultiplayerMenuController menu)
        {
            if (onlineCheck.GetValue(menu) != null) return false;
            var lobby = PlatformSystems.lobbyManager;
            if (lobby.awaitingCreate || !lobby.isInLobby || !lobby.ownsLobby) return false;
            // The host's player limit is read from the lobby's data, which arrives a moment after the lobby does.
            var data = lobby.newestLobbyData;
            return data != null && data.totalMaxPlayers > 0;
        }
    }
}
