// The game mode and visibility you last hosted with, for the next lobby. The game forgets both when it closes, and a solo
// Simulacrum or Eclipse run leaves its own mode behind, which skipping the host screen would then host without showing you.
// Kept in a file of its own, not in the settings, where each would show as a setting to type into. Your default friends, what
// you picked in Lobby Setup and the sections you folded are in it too.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using RoR2;
using RoR2.EntitlementManagement;
using RoR2.ExpansionManagement;
using UnityEngine.Networking;

namespace RainCheck
{
    static class Remembered
    {
        const string DefaultMode = "ClassicRun";

        static ConfigEntry<string> gameMode, folded;
        static ConfigEntry<LobbyType> visibility;
        static ConfigEntry<bool> pause, remote;
        static int handledLobby;
        static bool switchesSet;

        public static void Load()
        {
            string path = System.IO.Path.Combine(Paths.ConfigPath, Plugin.Guid + ".lobby.cfg");
            // These features were a mod of their own, QuickLobby, until 0.11.0. What it kept is copied once and its file left alone.
            string old = System.IO.Path.Combine(Paths.ConfigPath, LobbyTools.QuickLobby + ".remembered.cfg");
            if (!System.IO.File.Exists(path) && System.IO.File.Exists(old))
            {
                System.IO.File.Copy(old, path);
                Plugin.Log.LogInfo("Carried over your default friends and lobby setup from QuickLobby.");
            }
            var file = new ConfigFile(path, true);
            gameMode = file.Bind("Last Lobby", "Game Mode", DefaultMode, "The game mode you last hosted. RainCheck writes this each time you host.");
            visibility = file.Bind("Last Lobby", "Visibility", LobbyType.Private, "Who could join the lobby you last hosted. RainCheck writes this each time you host.");
            pause = file.Bind("Lobby Setup", "Multiplayer Pause", false, "What you last picked for it in Lobby Setup, which writes this.");
            remote = file.Bind("Lobby Setup", "Remote Operation", true, "What you last picked for it in Lobby Setup, which writes this.");
            folded = file.Bind("Settings Column", "Folded", "", "The sections you folded with their arrow, by the game's own names, separated by commas. Those arrows write this.");
            Friends.Load(file);
        }

        public static void Apply()
        {
            var mode = GameModeCatalog.FindGameModePrefabComponent(gameMode.Value);
            Set("gamemode", mode && mode.userPickable && Owned(mode) ? gameMode.Value : DefaultMode);
            PlatformSystems.lobbyManager.preferredLobbyType = CanKeep(visibility.Value) ? visibility.Value : LobbyType.Private;
            ApplySwitches();
        }

        // What you picked in Lobby Setup, however the lobby is opened.
        public static void ApplySwitches()
        {
            // Once, since the game keeps these two until it closes, and a change made on its own host screen should last. Only away
            // from the game's own default, so another mod that sets them isn't undone here.
            if (switchesSet) return;
            switchesSet = true;
            if (pause.Value) Set("sv_allow_multiplayer_pause", "1");
            if (!remote.Value) Set("sv_allow_remote_operation", "0");
        }

        public static void KeepMode(string name)
        {
            Set("gamemode", name);
            gameMode.Value = name;
        }

        public static void KeepVisibility(LobbyType type) { visibility.Value = type; }
        public static void KeepPause(bool on) { pause.Value = on; }
        public static void KeepRemote(bool on) { remote.Value = on; }

        public static bool IsFolded(string section) { return folded.Value.Split(',').Contains(section); }

        public static void KeepFolded(string section, bool on)
        {
            var all = folded.Value.Split(',').Where(s => s != "" && s != section).ToList();
            if (on) all.Add(section);
            folded.Value = string.Join(",", all.ToArray());
        }

        // The ones the host screen offers, in its order.
        public static List<Run> PickableModes()
        {
            var modes = new List<Run>();
            for (int i = 0; i < GameModeCatalog.gameModeCount; i++)
            {
                var mode = GameModeCatalog.GetGameModePrefabComponent((GameModeIndex)i);
                if (mode && mode.userPickable && Owned(mode)) modes.Add(mode);
            }
            return modes;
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
