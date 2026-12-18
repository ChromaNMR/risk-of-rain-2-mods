// Always Allow Multiplayer Pause: ticks the lobby's Allow Multiplayer Pause setting each time you host, because the game
// creates every lobby with it off. Once per lobby, so unticking it by hand sticks for that lobby.
using System;
using HarmonyLib;
using RoR2;
using UnityEngine.Networking;

namespace HostReady
{
    static class MultiplayerPause
    {
        static int handledLobby;

        // Its own patches, so a game update that breaks this leaves the wait working, and the other way round.
        public static void Apply()
        {
            var h = new Harmony(Plugin.Guid + ".pause");
            try
            {
                var lobbyUpdate = Plugin.Find(typeof(PreGameController), "Update");
                var menuStart = Plugin.Find(typeof(RoR2.UI.MainMenu.MainMenuController), "Start");
                // Start can run before the server is active, so this waits for the lobby's first Update where it is.
                h.Patch(lobbyUpdate, postfix: new HarmonyMethod(typeof(MultiplayerPause), "AfterLobbyUpdate"));
                // The Create Multiplayer Game screen shows the tick box before any lobby exists.
                h.Patch(menuStart, postfix: new HarmonyMethod(typeof(MultiplayerPause), "SwitchOn"));
                RoR2Application.onLoad += SwitchOn;
                Plugin.AlwaysAllowPause.SettingChanged += (s, e) => SwitchOn();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Always Allow Multiplayer Pause failed to start and is off: " + e);
                Plugin.Undo(h);
            }
        }

        static void SwitchOn()
        {
            if (!Plugin.AlwaysAllowPause.Value) return;
            try { PreGameController.cvSvAllowMultiplayerPause.SetString("1"); }
            catch (Exception e) { Plugin.Log.LogError("Could not allow multiplayer pause: " + e); }
        }

        static void AfterLobbyUpdate(PreGameController __instance)
        {
            if (!NetworkServer.active || !Plugin.AlwaysAllowPause.Value) return;
            int id = __instance.GetInstanceID();
            if (id == handledLobby) return;
            handledLobby = id;
            SwitchOn();
            // The game copies the setting onto the pause controller only every few seconds, so it is set there too.
            try
            {
                var pause = PauseStopController.instance;
                if (pause) pause.allowMultiplayerPause = true;
            }
            catch (Exception e) { Plugin.Log.LogError("Could not allow multiplayer pause in this lobby: " + e); }
        }
    }
}
