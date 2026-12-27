// RainCheck: save a Risk of Rain 2 run and continue it later, solo or multiplayer, and set up the lobby faster. Only the host needs it.
// Written in C# 5 because it is built with the .NET Framework csc.exe (no SDK on this machine).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using UnityEngine.Networking;

namespace RainCheck
{
    // Soft, so these load first when installed and OtherSaveMod and LobbyTools can see them.
    [BepInDependency(OtherSaveMod.ProperSave, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(OtherSaveMod.CheepSave, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LobbyTools.QuickLobby, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LobbyTools.HostReady, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "RainCheck", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.raincheck";
        public const string Version = "1.0.3";

        internal static Plugin Instance;
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> ItemsAtStageStart;
        internal static ConfigEntry<KeyboardShortcut> SafetyKey;
        internal static ConfigEntry<KeyboardShortcut> EndKey;
        internal static ConfigEntry<bool> TeammatesCanToggle;
        internal static ConfigEntry<bool> PauseOnEscape;
        internal static ConfigEntry<bool> Autosave;
        internal static ConfigEntry<bool> KeepEveryStage;
        internal static ConfigEntry<bool> AutoResume;
        internal static ConfigEntry<bool> PreferRainCheck;
        internal static ConfigEntry<bool> HostLock;
        internal static ConfigEntry<bool> ExitLock;
        internal static ConfigEntry<bool> MarkAllSeen;
        internal static ConfigEntry<bool> KeepDifficulty;
        internal static ConfigEntry<bool> HideTutorialBox;
        internal static ConfigEntry<bool> ConfirmLeaving;
        internal static ConfigEntry<bool> SkipToLobby;
        // False until everything is hooked in. Hooks does nothing while it is false, so a hook that could not be taken back
        // out after a failed start is harmless.
        internal static bool Started { get; private set; }

        void Awake()
        {
            Instance = this;
            Log = Logger;
            ItemsAtStageStart = Config.Bind("Saving", "Save Items At Stage Start", false,
                "Save items, gold and allies as they were at the start of the stage instead of when you press save. " +
                "Loading always replays the stage from its start, so with this off you keep what you picked up there " +
                "and can loot the stage again. Turn it on to prevent that.");
            AutoResume = Config.Bind("Saving", "Auto Resume", false,
                "Host only. On: starting a run loads the last run's newest save if that run did not end in a defeat or an ending and you did not abandon it, " +
                "so a run you quit or ended with Checkpoint & End carries on. A save you pick is used instead. " +
                "New Run, on the saves screen, skips it for one run. " +
                "Off: every run starts fresh unless you pick a save.");
            PreferRainCheck = Config.Bind("Saving", "Prefer RainCheck", false,
                "Only matters with another save mod installed, such as ProperSave or CheepSave. " +
                "Off: Auto Resume steps aside for that mod, so a run starts fresh unless you pick a save. " +
                "On: Auto Resume works as usual. Either way, a save you load from the other mod is the one that loads.");
            SafetyKey = Config.Bind("Checkpoint & End", "Safety Key", new KeyboardShortcut(UnityEngine.KeyCode.F1),
                "Host only. Turns the safety off or on. With it on, the End key can only turn End After Stage on or off. " +
                "With it off, the End key is End Now. Turning it back on cancels an End Now countdown. " +
                "The safety is on at the start of every run.");
            EndKey = Config.Bind("Checkpoint & End", "End Key", new KeyboardShortcut(UnityEngine.KeyCode.F4),
                "Host only. Safety on: turns End After Stage on or off. The next stage exit then ends the run instead of loading " +
                "the new stage, and the save starts on that stage. If the save fails its check, the run carries on. " +
                "Safety off: End Now saves and ends the run after a 5 second countdown, and loading replays the current stage. " +
                "Press again to cancel. Neither records a win, loss, coins, unlocks or run history entry.");
            Autosave = Config.Bind("Saving", "Autosave", true,
                "Save automatically at the start of each stage. Each run keeps one autosave, which every new stage replaces, " +
                "so the folder grows by one file per run. Off: only Save, rc_save and Checkpoint & End write saves.");
            KeepEveryStage = Config.Bind("Saving", "Keep Every Stage", false,
                "Needs Autosave on. On: each stage's autosave is kept as its own file instead of replacing the last, so any " +
                "earlier stage can be loaded. The folder grows by one file per stage, usually under 100 KB each and up to about " +
                "1 MB late in a long run. They sit inside their run on the saves screen. " +
                "Off: each run keeps one autosave.");
            HostLock = Config.Bind("Checkpoint & End", "Host Lock", true,
                "On: when the host turns End After Stage on or off, teammates can't change it until the next stage. " +
                "Off: teammates can change it after the host, subject to the 5 second wait.");
            ExitLock = Config.Bind("Checkpoint & End", "Exit Lock", true,
                "On: once a teleporter or portal exit starts, teammates can't change End After Stage. The host still can. " +
                "Off: teammates can change it until the stage loads.");
            PauseOnEscape = Config.Bind("Menu", "Pause On Escape", false,
                "Host only, multiplayer runs. On: opening the pause menu pauses the game for everyone, as in single player, " +
                "and closing it resumes. Needs the lobby's Allow Multiplayer Pause. Off: the menu opens without pausing, " +
                "and its Pause button pauses.");
            TeammatesCanToggle = Config.Bind("Checkpoint & End", "Teammates Can Toggle", true,
                "On: any player can type raincheck in chat to turn End After Stage on or off, with a 5 second wait between " +
                "toggles so two players typing it together don't cancel out. Off: only the host can, by key, chat or the pause menu.");
            MarkAllSeen = Config.Bind("Menu", "Mark All Seen", false,
                "On: clears every NEW tag on your profile (logbook, characters, skills, skins, artifacts) and keeps them " +
                "cleared, checking on the title screen, when the pause menu opens, on an unlock and at run end. " +
                "Turning it off stops the clearing but can't bring back tags already cleared.");
            KeepDifficulty = Config.Bind("Lobby", "Keep Difficulty", false,
                "Host only. On: the difficulty you pick in a lobby, such as Monsoon, is picked again in every lobby after it. " +
                "Off: each lobby starts on the game's own choice.");
            HideTutorialBox = Config.Bind("Lobby", "Hide Tutorial Box", false,
                "On: hides the Enable Tutorial box above the lobby's Ready button, and keeps the tutorial off. " +
                "Off: the box is there, as in the game.");
            ConfirmLeaving = Config.Bind("Lobby", "Confirm Leaving", true,
                "On: Back in a lobby with other players asks before it leaves, since a host who leaves kicks everyone, and a friend " +
                "has to join again. Off: one press of Back leaves at once.");
            SkipToLobby = Config.Bind("Lobby", "Skip To Lobby", false,
                "Host only. On: Multiplayer on the main menu opens a lobby straight away, with the game mode and visibility you last hosted with. " +
                "Back from the lobby still shows the multiplayer menu. Off: Multiplayer opens that menu first, as in the normal game.");
            ReadyWait.Bind(Config);
            OtherSaveMod.Find();
            SettingsPage.Add(this, Config, Log, "Save a run and pick it up later, and set up your lobby faster. For the host. Saving and loading are in the pause menu.");
            Started = TryStart();
            LobbyTools.Start();
        }

        // All or nothing. A RainCheck that is only partly hooked in can load a run without its players' items, then
        // autosave that over the good save.
        static bool TryStart()
        {
            var h = new Harmony(Guid);
            try
            {
                Game.Init();
                Store.Init();
                Endings.Init();
                Hooks.Apply(h);
                // Only once every patch is in, since these can't be taken back by removing the patches.
                Seen.Init();
                Run.onPlayerFirstCreatedServer += (run, pc) => Hooks.Safe("restoring a player", () => Loader.OnPlayerCreated(run, pc));
                Run.onRunStartGlobal += run => Hooks.Safe("picking up a run another mod loaded", () => Loader.OnRunStartEvent(run));
                Stage.onServerStageBegin += stage => Hooks.Safe("taking the players' first snapshot", Tracker.OnStageBegin);
                Run.onRunDestroyGlobal += run => { Tracker.OnRunEnd(); Loader.OnRunEnd(); CheckpointEnd.OnRunEnd(); Hooks.Safe("marking everything seen", Seen.Sweep); };
                Log.LogInfo("RainCheck loaded. Saves: " + Store.Root);
                return true;
            }
            catch (Exception e)
            {
                Log.LogError("RainCheck failed to start and is off. Saves are untouched: " + e);
                try { h.UnpatchSelf(); }
                catch (Exception u) { Log.LogWarning("Some of RainCheck's hooks could not be removed. They do nothing: " + u.Message); }
                return false;
            }
        }

        void Update()
        {
            if (!Started) return;
            try { Loader.Update(); }
            catch (Exception e) { Log.LogError("RainCheck update failed: " + e); }
            try { CheckpointEnd.Update(); }
            catch (Exception e) { Log.LogError("Checkpoint & End failed: " + e); CheckpointEnd.OnRunEnd(); }
            try { StatusIcon.Update(); }
            catch (Exception e) { Log.LogError("RainCheck status icon failed: " + e); StatusIcon.Disable(); }
            LobbyStatus.Update();
            Lobby.Update();
        }
    }

    static class Hooks
    {
        // Finds every method before patching any, so a game update that removes one stops RainCheck before it has changed
        // anything.
        public static void Apply(Harmony h)
        {
            var patches = new List<Action>();
            Find(patches, h, typeof(Run), "Start", "BeforeRunStart", "AfterRunStart");
            Find(patches, h, typeof(Run), "PickNextStageScene", "BeforePickStage", null);
            Find(patches, h, typeof(Run), "AdvanceStage", "BeforeAdvanceStage", "AfterAdvanceStage");
            Find(patches, h, typeof(Run), "BeginGameOver", "BeforeGameOver", null);
            Find(patches, h, typeof(SceneExitController), "SetState", "BeforeExitSetState", null);
            Find(patches, h, typeof(RoR2.Networking.NetworkManagerSystem), "ServerChangeScene", "BeforeServerChangeScene", null);
            // Game 1.5.1 added RunCmd(ConsoleInternalCommandArgs), which every command now passes through; the old overload only forwards to it.
            Find(patches, h, AccessTools.Method(typeof(RoR2.Console), "RunCmd", new[] { typeof(ConsoleInternalCommandArgs) }), "RoR2.Console.RunCmd", "BeforeRunCmd", null);
            Find(patches, h, typeof(RoR2.UI.PauseScreenController), "Awake", null, "AfterPauseScreenAwake");
            Find(patches, h, typeof(RoR2.UI.PauseScreenController), "Start", null, "AfterPauseScreenStart");
            Find(patches, h, typeof(RoR2.Chat), "CCSay", null, "AfterChatSay");
            Find(patches, h, typeof(RoR2.UI.MainMenu.MainMenuController), "Start", null, "AfterMainMenuStart");
            foreach (var patch in patches) patch();

            // Cosmetic, so a game change here only loses the eased view instead of turning RainCheck off.
            try
            {
                var camera = new List<Action>();
                Find(camera, h, typeof(CameraRigController), "SetCameraState", null, "AfterSetCameraState");
                foreach (var patch in camera) patch();
            }
            catch (Exception e) { Plugin.Log.LogWarning("The ending will not ease the camera view: " + e.Message); }

            // On its own, so a game change here only brings back the extra item with the Artifact of Rebirth.
            try
            {
                var rebirth = new List<Action>();
                Find(rebirth, h, typeof(Run), "ServerGiveRebirthItems", "BeforeRebirthItems", null);
                foreach (var patch in rebirth) patch();
            }
            catch (Exception e) { Plugin.Log.LogWarning("With the Artifact of Rebirth, loading a run will give everyone an extra item: " + e.Message); }

            // Also only comfort: without them Escape opens the pause menu, and B presses Back, while a screen of RainCheck's is open.
            try
            {
                var input = new List<Action>();
                Find(input, h, typeof(PauseManager), "TogglePauseScreen", "BeforeTogglePause", null);
                Find(input, h, typeof(RoR2.UI.HGGamepadInputEvent), "Update", "BeforeGamepadInput", null);
                foreach (var patch in input) patch();
            }
            catch (Exception e) { Plugin.Log.LogWarning("Escape and B will not close the saves screen first: " + e.Message); }

            try
            {
                var lobby = new List<Action>();
                Find(lobby, h, typeof(RoR2.UI.CharacterSelectController), "Update", null, "AfterLobbyUpdate");
                foreach (var patch in lobby) patch();
            }
            catch (Exception e) { Plugin.Log.LogWarning("Hide Tutorial Box will not work: " + e.Message); }

            try
            {
                var grid = new List<Action>();
                Find(grid, h, typeof(CharacterSelectBarController), "PickIconBySurvivorDef", "BeforeProfilePick", "AfterProfilePick");
                Find(grid, h, typeof(CharacterSelectBarController), "PickIcon", null, "AfterPickIcon");
                foreach (var patch in grid) patch();
            }
            catch (Exception e) { Plugin.Log.LogWarning("After a save is picked, going back to your own survivor takes a click on another one first: " + e.Message); }
        }

        static void BeforeProfilePick() { SurvivorGrid.BeforeProfilePick(); }
        static void AfterProfilePick() { SurvivorGrid.AfterProfilePick(); }

        static void AfterPickIcon(RoR2.UI.SurvivorIconController __0)
        {
            Safe("picking a survivor in the lobby", () => SurvivorGrid.AfterPick(__0));
        }

        // Every frame in the lobby, so it returns at once unless the box is to be hidden.
        static void AfterLobbyUpdate(RoR2.UI.CharacterSelectController __instance)
        {
            if (!Plugin.HideTutorialBox.Value) return;
            Safe("hiding the tutorial box", () => Lobby.AfterLobbyUpdate(__instance));
        }

        // Escape, which in the lobby opens the pause menu, and during a run closes it.
        static bool BeforeTogglePause()
        {
            bool runOriginal = true;
            Safe("closing a RainCheck screen", () => runOriginal = !LeaveMenu.CloseOnCancel() && !SavesScreen.CloseOnCancel());
            return runOriginal;
        }

        // A controller's B, which presses the lobby's Back, and during a run closes the pause menu. Every frame for every such button, so it returns at once when the
        // screen or the menu over Back is not open. While one is, Back doesn't hear B at all, and the first B closes that.
        static bool BeforeGamepadInput(RoR2.UI.HGGamepadInputEvent __instance)
        {
            if (!SavesScreen.InLobby && !SavesScreen.JustClosed && !LeaveMenu.TakesCancel && !SavesScreen.IsOver(__instance)) return true;
            if (__instance.actionName != "UICancel") return true;
            Safe("closing a RainCheck screen", () =>
            {
                var events = Traverse.Create(__instance).Property("eventSystem").GetValue<RoR2.UI.MPEventSystem>();
                if (events && events.player != null && events.player.GetButtonDown(__instance.actionName) && !LeaveMenu.CloseOnCancel()) SavesScreen.CloseOnCancel();
            });
            return false;
        }

        // Every frame for every camera, so no Safe wrapper and its allocation.
        static void AfterSetCameraState(CameraRigController __instance)
        {
            try { CameraEase.AfterSetCameraState(__instance); }
            catch (Exception e) { CameraEase.End(); Plugin.Log.LogError("Easing the camera view failed: " + e); }
        }

        static void AfterMainMenuStart()
        {
            Safe("marking everything seen", Seen.Sweep);
        }

        static void AfterPauseScreenAwake(RoR2.UI.PauseScreenController __instance)
        {
            Safe("marking everything seen", Seen.Sweep);
            Safe("adding the pause menu buttons", () => Menu.AddButtons(__instance));
        }

        // The say command runs on the host for every player's chat line, after the line itself is sent out.
        static void AfterChatSay(ConCommandArgs __0)
        {
            if (__0.userArgs == null || __0.userArgs.Count == 0) return;
            string text = string.Join(" ", __0.userArgs.ToArray()).Trim();
            if (!string.Equals(text, CheckpointEnd.ChatWord, StringComparison.OrdinalIgnoreCase)) return;
            var user = __0.sender;
            Safe("toggling End After Stage from chat", () => CheckpointEnd.OnChatWord(user));
        }

        // Start, not Awake: whether this is the small pause screen is only known by then.
        static void AfterPauseScreenStart(RoR2.UI.PauseScreenController __instance)
        {
            Safe("pausing on open", () => Menu.PauseOnOpen(__instance));
            Safe("centring the pause menu", () => Menu.Recentre(__instance));
            Safe("making the Pause button a toggle", () => PauseToggle.Attach(__instance));
        }

        static void Find(List<Action> patches, Harmony h, Type type, string method, string prefix, string postfix)
        {
            Find(patches, h, AccessTools.Method(type, method), type.Name + "." + method, prefix, postfix);
        }

        static void Find(List<Action> patches, Harmony h, MethodInfo target, string name, string prefix, string postfix)
        {
            if (target == null) throw new GameChangedException(name);
            patches.Add(() => h.Patch(target,
                prefix == null ? null : new HarmonyMethod(typeof(Hooks).GetMethod(prefix, BindingFlags.NonPublic | BindingFlags.Static)),
                postfix == null ? null : new HarmonyMethod(typeof(Hooks).GetMethod(postfix, BindingFlags.NonPublic | BindingFlags.Static))));
        }

        // A failure in RainCheck must never break the game's own code it hooks into.
        public static void Safe(string what, Action a)
        {
            if (!Plugin.Started) return;
            try { a(); }
            catch (Exception e) { Plugin.Log.LogError("RainCheck failed while " + what + ": " + e); }
        }

        static void BeforeRunStart(Run __instance)
        {
            Safe("starting a loaded run", () => Loader.BeforeRunStart(__instance));
        }

        static void AfterRunStart(Run __instance)
        {
            if (!NetworkServer.active) return;
            Safe("restoring the run", () => Loader.AfterRunStart(__instance));
            Safe("taking the first snapshot", () => Tracker.OnRunStart(__instance, Loader.LoadedByOther));
        }

        static bool BeforeRebirthItems()
        {
            bool runOriginal = true;
            Safe("keeping Rebirth items out of a loaded run", () => runOriginal = Loader.BeforeRebirthItems());
            return runOriginal;
        }

        static bool BeforePickStage(Run __instance)
        {
            bool runOriginal = true;
            Safe("picking the saved stage", () => runOriginal = Loader.BeforePickStage(__instance));
            return runOriginal;
        }

        static void BeforeGameOver(Run __instance, GameEndingDef __0)
        {
            Safe("recording the end of the run", () => Tracker.OnGameOver(__instance, __0));
        }

        static void BeforeAdvanceStage(Run __instance)
        {
            Safe("checking for End After Stage", () => CheckpointEnd.BeforeAdvanceStage(__instance));
        }

        static bool BeforeExitSetState(SceneExitController __instance, SceneExitController.ExitState __0)
        {
            bool runOriginal = true;
            Safe("skipping the teleport exit", () => runOriginal = CheckpointEnd.BeforeExitState(__instance, __0));
            return runOriginal;
        }

        static bool BeforeServerChangeScene(string __0)
        {
            Tracker.RequestedScene = __0;
            return CheckpointEnd.BeforeChangeScene(__0);
        }

        static void AfterAdvanceStage(Run __instance, SceneDef nextScene)
        {
            if (!NetworkServer.active) return;
            Safe("taking the stage snapshot", () => Tracker.OnStageAdvanced(__instance, nextScene));
            Safe("ending after the stage", () => CheckpointEnd.AfterAdvanceStage(__instance));
            if (!CheckpointEnd.Ending) Safe("autosaving", () => Tracker.Autosave(__instance));
        }

        static bool BeforeRunCmd(ConsoleInternalCommandArgs __0)
        {
            string concommandName = __0.commandName;
            List<string> userArgs = __0.args;
            if (!Plugin.Started || concommandName == null || !concommandName.StartsWith("rc_", StringComparison.OrdinalIgnoreCase)) return true;
            Safe("running " + concommandName, () => Commands.Run(concommandName.ToLowerInvariant(), userArgs ?? new List<string>()));
            return false;
        }
    }

    // Console commands (Ctrl+Alt+` opens the console). Temporary until the menus exist.
    static class Commands
    {
        public static void Run(string name, List<string> args)
        {
            try
            {
                switch (name)
                {
                    case "rc_save": Save(); break;
                    case "rc_list": List(); break;
                    case "rc_load": Load(args); break;
                    case "rc_cancel": Loader.Cancel(); Chat.Say("Loading cancelled; " + Loader.NextRunText() + "."); break;
                    default: Help(); break;
                }
            }
            catch (UserError e) { Chat.Say(e.Message); }
        }

        static void Help()
        {
            UnityEngine.Debug.Log("RainCheck: rc_save (during a run), rc_list, rc_load [number] (in the lobby, 1 = newest), rc_cancel");
        }

        static void Save()
        {
            var f = Tracker.Save();
            Chat.Say("Saved: " + Describe(f));
        }

        static bool LobbyIsMultiplayer() { return !RoR2Application.isInSinglePlayer; }

        static void List()
        {
            bool multi = LobbyIsMultiplayer();
            var saves = Store.List(multi);
            if (saves.Count == 0) { Chat.Say("No " + (multi ? "multiplayer" : "solo") + " saves yet."); return; }
            UnityEngine.Debug.Log("RainCheck " + (multi ? "multiplayer" : "solo") + " saves, newest first:");
            for (int i = 0; i < saves.Count; i++) UnityEngine.Debug.Log("  " + (i + 1) + ". " + Describe(saves[i]));
            Chat.Say(saves.Count + " save(s). Newest: " + Describe(saves[0]) + ". Type rc_load to load it, or rc_load <number>.");
        }

        static void Load(List<string> args)
        {
            var saves = Store.List(LobbyIsMultiplayer());
            int n = 1;
            if (args.Count > 0 && !int.TryParse(args[0], out n)) throw new UserError("rc_load takes a number from rc_list.");
            if (n < 1 || n > saves.Count) throw new UserError("No save number " + n + ". Type rc_list to see them.");
            Loader.Choose(saves[n - 1]);
            Chat.Say("Selected " + Describe(saves[n - 1]) + ". Start the run to continue it; rc_cancel to undo.");
        }

        static string Describe(SaveFile f) { return Names.OneLine(f); }
    }
}
