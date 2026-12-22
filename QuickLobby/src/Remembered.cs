// The game mode and visibility you last hosted with, for the next lobby. The game forgets both when it closes, and a solo
// Simulacrum or Eclipse run leaves its own mode behind, which skipping the host screen would then host without showing you.
// Kept in a file of its own, not in the settings, where each would show as a setting to type into.
using System;
using BepInEx;
using BepInEx.Configuration;
using RoR2;
using UnityEngine.Networking;

namespace QuickLobby
{
    static class Remembered
    {
        const string DefaultMode = "ClassicRun";

        static ConfigEntry<string> gameMode;
        static ConfigEntry<LobbyType> visibility;
        static int handledLobby;

        public static void Load()
        {
            var file = new ConfigFile(System.IO.Path.Combine(Paths.ConfigPath, Plugin.Guid + ".remembered.cfg"), true);
            gameMode = file.Bind("Last Lobby", "Game Mode", DefaultMode, "The game mode you last hosted. QuickLobby writes this each time you host.");
            visibility = file.Bind("Last Lobby", "Visibility", LobbyType.Private, "Who could join the lobby you last hosted. QuickLobby writes this each time you host.");
        }

        public static void Apply()
        {
            var mode = GameModeCatalog.FindGameModePrefabComponent(gameMode.Value);
            SetMode(mode && mode.userPickable ? gameMode.Value : DefaultMode);
            PlatformSystems.lobbyManager.preferredLobbyType = CanKeep(visibility.Value) ? visibility.Value : LobbyType.Private;
        }

        static void SetMode(string name)
        {
            var setting = RoR2.Console.instance.FindConVar("gamemode");
            if (setting.GetString() != name) setting.SetString(name);
        }

        // Once for each lobby you host, however it was opened. Its first Update, because Start can run before the server is
        // active. A solo lobby is a server that doesn't listen, and isn't kept.
        public static void AfterLobbyUpdate(PreGameController __instance)
        {
            if (!NetworkServer.active || NetworkServer.dontListen) return;
            int id = __instance.GetInstanceID();
            if (id == handledLobby) return;
            handledLobby = id;
            try
            {
                var mode = GameModeCatalog.GetGameModePrefabComponent(__instance.gameModeIndex);
                if (mode && mode.userPickable) gameMode.Value = mode.name;
                var lobby = PlatformSystems.lobbyManager;
                if (lobby.isInLobby && CanKeep(lobby.currentLobbyType)) visibility.Value = lobby.currentLobbyType;
                Plugin.Log.LogInfo("Hosting " + gameMode.Value + ", " + visibility.Value + ".");
            }
            catch (Exception e) { Plugin.Log.LogError("Could not remember this lobby's game mode and visibility: " + e); }
        }

        // The other two are Invisible, which the game doesn't offer, and Error.
        static bool CanKeep(LobbyType type)
        {
            return type == LobbyType.Private || type == LobbyType.FriendsOnly || type == LobbyType.Public;
        }
    }
}
