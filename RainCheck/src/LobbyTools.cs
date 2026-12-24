// The lobby features that have nothing to do with saving: Wait For Everyone (ReadyWait.cs), Skip To Lobby (Skip.cs), Invite
// Default, Lobby Setup and the folding sections (LobbyPanel.cs). They start apart from saving, with patches of their own, so a
// game update that breaks one leaves the others working.
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using RoR2.UI.MainMenu;

namespace RainCheck
{
    static class LobbyTools
    {
        // The mods these came from. With one still installed, both would do the same thing, so what came from it stays off.
        public const string QuickLobby = "chroma.quicklobby", HostReady = "chroma.hostready";

        public static bool HasHostReady { get { return Chainloader.PluginInfos.ContainsKey(HostReady); } }

        // False when Skip To Lobby can't do anything, which the Settings tab shows.
        public static bool SkipWorks { get; private set; }

        // The same for Wait For Everyone, which Lobby Setup shows too.
        public static bool WaitWorks { get; private set; }

        public static void Start()
        {
            if (HasHostReady)
                Plugin.Log.LogWarning("HostReady is part of RainCheck now. Remove it to use RainCheck's own Wait For Everyone, which is off until then.");
            else WaitWorks = Try("Wait For Everyone", Plugin.Guid + ".wait", ReadyWait.Start);
            if (Chainloader.PluginInfos.ContainsKey(QuickLobby))
            {
                Plugin.Log.LogWarning("QuickLobby is part of RainCheck now. Remove it to use RainCheck's own Skip To Lobby, Invite Default and Lobby Setup, which are off until then.");
                return;
            }
            try
            {
                Remembered.Load();
                if (ReadyWait.PauseWasAllowed) Remembered.KeepPause(true);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Skip To Lobby, Invite Default and Lobby Setup failed to start and are off. Saving still works: " + e);
                return;
            }
            SkipWorks = Try("Skip To Lobby", Plugin.Guid + ".skip", StartSkip);
            Try("Invite Default and Lobby Setup", Plugin.Guid + ".lobby", StartPanel);
        }

        static bool Try(string what, string id, Action<Harmony> start)
        {
            var h = new Harmony(id);
            try { start(h); return true; }
            catch (Exception e)
            {
                Plugin.Log.LogError(what + " failed to start and is off. Saving still works: " + e);
                try { h.UnpatchSelf(); }
                catch (Exception undo) { Plugin.Log.LogWarning("Some hooks could not be removed: " + undo.Message); }
                return false;
            }
        }

        // In both, all are found before any is patched, so a game update that removes one leaves the game as it was.
        static void StartSkip(Harmony h)
        {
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
        }

        static void StartPanel(Harmony h)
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

        public static MethodInfo Find(Type type, string method)
        {
            var found = AccessTools.Method(type, method);
            if (found == null) throw new MissingMethodException("The game changed: " + type.Name + "." + method + " not found");
            return found;
        }
    }
}
