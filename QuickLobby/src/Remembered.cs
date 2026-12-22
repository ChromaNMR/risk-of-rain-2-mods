// The game mode and visibility you last hosted with, for the next lobby. The game forgets both when it closes, and a solo
// Simulacrum or Eclipse run leaves its own mode behind, which skipping the host screen would then host without showing you.
// Kept in a file of its own, not in the settings, where each would show as a setting to type into. Your default friends are
// in it too.
using System;
using BepInEx;
using BepInEx.Configuration;
using RoR2;
using RoR2.EntitlementManagement;
using RoR2.ExpansionManagement;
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
            Friends.Load(file);
        }

        public static void Apply()
        {
            var mode = GameModeCatalog.FindGameModePrefabComponent(gameMode.Value);
            Set("gamemode", mode && mode.userPickable && Owned(mode) ? gameMode.Value : DefaultMode);
            PlatformSystems.lobbyManager.preferredLobbyType = CanKeep(visibility.Value) ? visibility.Value : LobbyType.Private;
        }

        // What opening the host screen would have set, for when it never opens: a server name if there is none, and the player
        // limit, which the game otherwise takes from the Steam lobby.
        public static void FillHostScreen()
        {
            if (string.IsNullOrEmpty(RoR2.Console.instance.FindConVar("sv_hostname").GetString()))
                Set("sv_hostname", Language.GetStringFormatted("HOSTGAMEPANEL_DEFAULT_SERVER_NAME_FORMAT", RoR2Application.GetBestUserName()));
            Set("sv_maxplayers", RoR2Application.maxPlayers.ToString());
        }

        static void Set(string name, string value)
        {
            var setting = RoR2.Console.instance.FindConVar(name);
            if (setting.GetString() != value) setting.SetString(value);
        }

        // The host screen leaves out a game mode from a DLC you don't have.
        static bool Owned(Run mode)
        {
            var needs = mode.GetComponent<ExpansionRequirementComponent>();
            return !needs || !needs.requiredExpansion
                || EntitlementManager.localUserEntitlementTracker.AnyUserHasEntitlement(needs.requiredExpansion.requiredEntitlement);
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
