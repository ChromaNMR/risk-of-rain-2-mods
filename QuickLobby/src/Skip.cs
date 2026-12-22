// Skip To Lobby: pressing Multiplayer hosts at once, from the main menu. The game makes the Steam lobby itself while the lobby
// loads, as it does whenever a host has none, so there is nothing to wait for.
// With crossplay on, online play needs an Epic login, which only the multiplayer menu checks for. There the menu opens as
// always, and this hosts from it as soon as its lobby is ready.
// It starts from the button, not from the menu opening, because the game opens that menu by itself in two other cases: after
// leaving a lobby, where hosting again would leave no way out, and after accepting a friend's invite.
using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using RoR2.UI.MainMenu;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace QuickLobby
{
    static class Skip
    {
        const float GiveUpAfter = 10f;      // seconds on the menu; Steam normally makes the lobby in under one

        static bool waiting;                // the menu is open and this will host from it
        static float openedAt = -1f;        // when the menu opened, or -1 before it has
        // What the menu opened on. It keeps the screen it was last left on, so this isn't always the first one.
        static MultiplayerMenuController.Subview openedOn;
        static readonly FieldInfo Black = AccessTools.Field(typeof(FadeToBlackManager), "alpha");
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
            waiting = false;
            var menu = MainMenuController.instance;
            if (!isInternet || !Plugin.SkipToLobby.Value || !menu || menu.desiredMenuScreen != menu.multiplayerMenuScreen) return;
            try
            {
                if (CanHostNow())
                {
                    Plugin.Instance.StartCoroutine(HostNow(menu));
                    return;
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Could not host straight from the main menu, so the multiplayer menu opens: " + e); }
            waiting = true;
            openedAt = -1f;
        }

        static bool CanHostNow()
        {
            var lobby = PlatformSystems.lobbyManager;
            return lobby is SteamworksLobbyManager
                && LocalUserManager.isAnyUserSignedIn && !NetworkServer.active && !NetworkClient.active
                && !lobby.isInLobby && !lobby.awaitingJoin && !lobby.awaitingCreate;
        }

        static IEnumerator HostNow(MainMenuController menu)
        {
            // The press has only asked for the menu, which opens on the next update. Transitions stay off because the main menu
            // opens it again as soon as the Steam lobby exists, a moment before the lobby has loaded.
            menu.desiredMenuScreen = menu.currentMenuScreen;
            menu.SetAllowTransition(false);
            bool loaded = false;
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> onLoaded = (scene, mode) => loaded = true;
            SceneManager.sceneLoaded += onLoaded;
            FadeToBlackManager.fadeCount++;     // over the main menu while the lobby loads behind it
            float pressed = Time.realtimeSinceStartup;
            try
            {
                try
                {
                    Remembered.Apply();
                    Remembered.FillHostScreen();
                    Host();
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("Could not host: " + e);
                    pressed = -GiveUpAfter;
                }
                while (!loaded && (NetworkServer.active || Time.realtimeSinceStartup - pressed < GiveUpAfter)) yield return null;
            }
            finally
            {
                SceneManager.sceneLoaded -= onLoaded;
                FadeToBlackManager.fadeCount--;
                if (menu) menu.SetAllowTransition(true);
            }
            if (!loaded)
            {
                Plugin.Log.LogWarning("The game didn't open a lobby, so the main menu stays open.");
                yield break;
            }
            while (!PreGameController.instance && Time.realtimeSinceStartup - pressed < GiveUpAfter) yield return null;
            FadeInNow();
            Plugin.Log.LogInfo("Opened a lobby in " + (Time.realtimeSinceStartup - pressed).ToString("0.0") + " seconds.");
        }

        // The game sets its black screen to 2 as a scene loads and takes it off at 1 a second, so the lobby stays hidden for a
        // second after it is ready. From 1 it fades in at once. Any lower shows an empty stage, before the survivor has loaded.
        static void FadeInNow()
        {
            if (Black != null && (float)Black.GetValue(null) > 1f) Black.SetValue(null, 1f);
        }

        // What the host screen's Start Game button sends.
        static void Host()
        {
            RoR2.Console.instance.SubmitCmd((NetworkUser)null, "host 1", false);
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
            Host();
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
