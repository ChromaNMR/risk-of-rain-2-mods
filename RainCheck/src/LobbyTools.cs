// The lobby features that have nothing to do with saving: Skip To Lobby (Skip.cs), Invite Default, Lobby Setup and the folding
// sections (LobbyPanel.cs). They start apart from saving, with patches of their own, so a game update that breaks either one
// leaves the other working.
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
        // The mod these came from. With it still installed, both would add the same buttons, so these stay off.
        public const string QuickLobby = "chroma.quicklobby";

        // False when Skip To Lobby can't do anything, which the Settings tab shows.
        public static bool SkipWorks { get; private set; }

        public static void Start()
        {
            if (Chainloader.PluginInfos.ContainsKey(QuickLobby))
            {
                Plugin.Log.LogWarning("QuickLobby is part of RainCheck now. Remove it to use RainCheck's own Skip To Lobby, Invite Default and Lobby Setup, which are off until then.");
                return;
            }
            try { Remembered.Load(); }
            catch (Exception e)
            {
                Plugin.Log.LogError("The lobby features failed to start and are off. Saving still works: " + e);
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

        static MethodInfo Find(Type type, string method)
        {
            var found = AccessTools.Method(type, method);
            if (found == null) throw new MissingMethodException("The game changed: " + type.Name + "." + method + " not found");
            return found;
        }
    }
}
