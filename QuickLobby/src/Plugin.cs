// QuickLobby: the main menu's Multiplayer button opens a lobby straight away, without the two screens before it, and Invite
// Default in the lobby invites the Steam friends you always play with. Lobby Setup there has the settings of the screens skipped. Only the host
// needs it. Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using RoR2.UI.MainMenu;

namespace QuickLobby
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "QuickLobby", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.quicklobby";
        public const string Version = "1.0.0";

        internal static Plugin Instance;
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> SkipToLobby;

        void Awake()
        {
            Instance = this;
            Log = Logger;
            SkipToLobby = Config.Bind("Lobby", "Skip To Lobby", true,
                "On: Multiplayer on the main menu opens a lobby straight away, with the game mode and visibility you last hosted with. Back from the lobby still shows the multiplayer menu. Off: Multiplayer opens that menu first, as in the normal game.");
            Remembered.Load();

            var h = new Harmony(Guid);
            try
            {
                // All found before any is patched, so a game update that removes one leaves the menu as the game made it.
                var pressed = Find(typeof(MultiplayerMenuController), "SetNetworkType");
                var opened = Find(typeof(MultiplayerMenuController), "OnEnable");
                var closed = Find(typeof(MultiplayerMenuController), "OnDisable");
                var update = Find(typeof(MultiplayerMenuController), "Update");
                var lobbyUpdate = Find(typeof(PreGameController), "Update");
                Skip.FindFields();
                h.Patch(pressed, postfix: new HarmonyMethod(typeof(Skip), "AfterMultiplayerPressed"));
                h.Patch(opened, prefix: new HarmonyMethod(typeof(Skip), "BeforeMenuOpens"));
                h.Patch(closed, postfix: new HarmonyMethod(typeof(Skip), "AfterMenuCloses"));
                h.Patch(update, postfix: new HarmonyMethod(typeof(Skip), "AfterMenuUpdate"));
                h.Patch(lobbyUpdate, postfix: new HarmonyMethod(typeof(Remembered), "AfterLobbyUpdate"));
                Log.LogInfo("QuickLobby loaded.");
            }
            catch (Exception e)
            {
                Log.LogError("QuickLobby failed to start and is off: " + e);
                try { h.UnpatchSelf(); }
                catch (Exception undo) { Log.LogWarning("Some hooks could not be removed: " + undo.Message); }
            }
            // Apart from the hooks above, so a game update that breaks one feature leaves the other working.
            try
            {
                var panel = Find(typeof(LobbyUserList), "Update");
                var pause = Find(typeof(PauseManager), "TogglePauseScreen");
                var input = Find(typeof(HGGamepadInputEvent), "Update");
                var chat = Find(typeof(ChatBox), "Update");
                h.Patch(chat, prefix: new HarmonyMethod(typeof(LobbySetup), "BeforeChatUpdate"));
                h.Patch(pause, prefix: new HarmonyMethod(typeof(Overlay), "BeforeTogglePause"));
                h.Patch(input, prefix: new HarmonyMethod(typeof(Overlay), "BeforeGamepadInput"));
                h.Patch(panel, postfix: new HarmonyMethod(typeof(LobbyPanel), "AfterListUpdate"));
            }
            catch (Exception e) { Log.LogError("Invite Default and Lobby Setup failed to start and are off: " + e); }
            SettingsPage.Add(this, Config, Log, "Multiplayer opens a lobby straight away, Invite Default invites the friends you pick, and Lobby Setup changes the host settings. For the host.");
        }

        static MethodInfo Find(Type type, string method)
        {
            var found = AccessTools.Method(type, method);
            if (found == null) throw new MissingMethodException("The game changed: " + type.Name + "." + method + " not found");
            return found;
        }
    }
}
