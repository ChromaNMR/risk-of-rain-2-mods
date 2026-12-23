// Skip To Lobby: pressing Multiplayer moves the camera off as always, goes black on the way and hosts. The game makes the
// Steam lobby itself while the lobby loads, as it does whenever a host has none, so there is nothing to wait for.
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

namespace RainCheck
{
    static class Skip
    {
        const float GiveUpAfter = 10f;      // seconds on the menu; Steam normally makes the lobby in under one

        // Behind the black, where there is nothing to see and no way out, so these are short.
        const float ServerWithin = 3f;      // seconds for the game to start hosting; it normally takes a few frames
        const float LobbyWithin = 15f;      // and for the lobby to load, on a slow disk

        static bool waiting;                // the menu is open and this will host from it
        static float openedAt = -1f;        // when the menu opened, or -1 before it has
        // What the menu opened on. It keeps the screen it was last left on, so this isn't always the first one.
        static MultiplayerMenuController.Subview openedOn;
        static float hostScreenUntil = -1f; // opening the host screen from a lobby, or -1
        static FieldInfo onlineCheck;       // set while the menu checks that online play is allowed, then null

        public static void FindFields()
        {
            onlineCheck = AccessTools.Field(typeof(MultiplayerMenuController), "checkCanPlayOnlineCoroutine");
            if (onlineCheck == null) throw new MissingFieldException("The game changed: MultiplayerMenuController.checkCanPlayOnlineCoroutine not found");
            Sweep.FindFields();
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
            // Nothing else may change menus on the way.
            menu.SetAllowTransition(false);
            bool loaded = false;
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> onLoaded = (scene, mode) => loaded = true;
            float pressed = Time.realtimeSinceStartup;
            try
            {
                yield return Plugin.Instance.StartCoroutine(Sweep.Out(menu));
                SceneManager.sceneLoaded += onLoaded;
                // Asked again, because a friend's invite can be accepted during the fade.
                bool hosting = false;
                try
                {
                    if (menu && menu.currentMenuScreen == menu.multiplayerMenuScreen && CanHostNow())
                    {
                        Remembered.Apply();
                        Remembered.FillHostScreen();
                        Pointer.KeepFree();
                        Host("host 1");
                        hosting = true;
                    }
                }
                catch (Exception e) { Plugin.Log.LogError("Could not host: " + e); }
                float sent = Time.realtimeSinceStartup;
                while (hosting && !loaded && Time.realtimeSinceStartup - sent < (NetworkServer.active ? LobbyWithin : ServerWithin))
                {
                    Sweep.KeepMenuShut(menu);
                    yield return null;
                }
                if (loaded) yield return Plugin.Instance.StartCoroutine(Sweep.In());
            }
            finally
            {
                SceneManager.sceneLoaded -= onLoaded;
                Sweep.End();
                if (menu) menu.SetAllowTransition(true);
            }
            if (!loaded)
            {
                Plugin.Log.LogWarning("The game didn't open a lobby, so the multiplayer menu opens.");
                yield break;
            }
            Plugin.Log.LogInfo("Opened a lobby in " + (Time.realtimeSinceStartup - pressed).ToString("0.0") + " seconds.");
        }

        // Lobby Setup's way back. Leaving a lobby brings up the multiplayer menu, and the screen opens from there.
        public static void OpenHostScreen()
        {
            waiting = false;
            hostScreenUntil = Time.realtimeSinceStartup + 2f * GiveUpAfter;
            Pointer.KeepFree();
            Host("transition_command \"disconnect\";");
        }

        static void HostScreenStep(MultiplayerMenuController menu)
        {
            bool late = Time.realtimeSinceStartup > hostScreenUntil;
            if (!late && (onlineCheck.GetValue(menu) != null || !menu.hostGame.interactable)) return;
            hostScreenUntil = -1f;
            if (late || SimpleDialogBox.instancesList.Count > 0) return;
            menu.SetSubview(MultiplayerMenuController.Subview.HostGame);
            Plugin.Log.LogInfo("Opened the host screen.");
        }

        static void Host(string command)
        {
            RoR2.Console.instance.SubmitCmd((NetworkUser)null, command, false);
        }

        // Before the menu makes its Steam lobby, which takes its visibility from here. The game never sets it, so without this
        // every lobby starts Private. With Skip To Lobby off, the game mode and visibility are left alone, since you pick them there.
        public static void BeforeMenuOpens()
        {
            try
            {
                if (Plugin.SkipToLobby.Value) Remembered.Apply();
                else Remembered.ApplySwitches();
            }
            catch (Exception e) { Plugin.Log.LogError("Could not set the lobby up as it was last time: " + e); }
        }

        public static void AfterMenuCloses()
        {
            waiting = false;
        }

        public static void AfterMenuUpdate(MultiplayerMenuController __instance)
        {
            if (!waiting && hostScreenUntil < 0f) return;
            try
            {
                if (waiting) Step(__instance);
                else HostScreenStep(__instance);
            }
            catch (Exception e)
            {
                waiting = false;
                hostScreenUntil = -1f;
                Plugin.Log.LogError("Could not go on from the multiplayer menu, so it stays open: " + e);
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
            Pointer.KeepFree();
            Host("host 1");     // what the Start Game button sends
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
