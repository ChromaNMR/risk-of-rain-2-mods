// FreeMouse: stops the game locking the mouse to its window while it loads and in menus. Aiming in a run still locks it.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using RoR2.UI.MainMenu;
using UnityEngine;

namespace FreeMouse
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "FreeMouse", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.freemouse";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> WhileLoading;
        internal static ConfigEntry<bool> InMenus;

        void Awake()
        {
            Log = Logger;
            WhileLoading = Config.Bind("General", "Free Mouse While Loading", true,
                "On leaves the mouse free to move while the game starts up and loads outside a run. Off lets the game hide it and hold it in the middle of the window.");
            InMenus = Config.Bind("General", "Free Mouse In Menus", true,
                "On lets the mouse leave the window in any menu, including menus opened during a run, so it can slip onto another monitor. Off keeps it inside the window.");
            SettingsPage.Add(this, Config, Log, "Stops the game locking the mouse while it loads and in menus.");

            var harmony = new Harmony(Guid);
            try
            {
                // The game sets the mouse lock from both of these every frame, so freeing only one leaves the other to lock it again.
                var targets = new[]
                {
                    AccessTools.Method(typeof(MPEventSystemManager), "Update"),
                    AccessTools.Method(typeof(RoR2Application), "UpdateCursorState")
                };
                foreach (var target in targets) if (target == null) throw new MissingMethodException("a method that locks the mouse is gone");
                foreach (var target in targets) harmony.Patch(target, transpiler: new HarmonyMethod(typeof(Plugin), "ReplaceCursorCalls"));
                Log.LogInfo("FreeMouse loaded.");
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Log.LogError("FreeMouse could not start, probably because of a game update, so the game locks the mouse as normal: " + e);
            }
        }

        // Points the game's three cursor calls at the methods below and leaves the rest of each method alone.
        static IEnumerable<CodeInstruction> ReplaceCursorCalls(IEnumerable<CodeInstruction> code, MethodBase original)
        {
            var swaps = new Dictionary<MethodInfo, MethodInfo>
            {
                { AccessTools.PropertyGetter(typeof(Cursor), "lockState"), AccessTools.Method(typeof(Plugin), "CurrentLock") },
                { AccessTools.PropertySetter(typeof(Cursor), "lockState"), AccessTools.Method(typeof(Plugin), "SetLock") },
                { AccessTools.PropertySetter(typeof(Cursor), "visible"), AccessTools.Method(typeof(Plugin), "SetVisible") }
            };
            var found = new HashSet<MethodInfo>();
            var result = new List<CodeInstruction>(code);
            foreach (var line in result)
            {
                var called = line.operand as MethodInfo;
                MethodInfo ours;
                if (called == null || !swaps.TryGetValue(called, out ours)) continue;
                line.operand = ours;
                found.Add(called);
            }
            if (found.Count != swaps.Count) throw new InvalidOperationException(original.Name + " no longer sets the mouse lock the way it did");
            return result;
        }

        // The game only calls SetLock when the lock it wants differs from this, and what it wants doesn't change when the
        // player switches to another window. A value it never wants makes it call every frame.
        static CursorLockMode CurrentLock() { return (CursorLockMode)(-1); }

        // The game asks for Confined when a menu is open and Locked when none is, which includes the whole of startup. Only a run
        // has anything to aim at, so outside one Locked means loading. RoR2Application.loadFinished is no use for this: it turns
        // true about six seconds before the main menu appears.
        static void SetLock(CursorLockMode wanted)
        {
            var mode = wanted;
            if (!Application.isFocused) mode = CursorLockMode.None;
            else if (wanted == CursorLockMode.Confined && InMenus.Value) mode = CursorLockMode.None;
            else if (wanted == CursorLockMode.Locked && WhileLoading.Value && !Run.instance) mode = CursorLockMode.None;
            if (Cursor.lockState != mode) Cursor.lockState = mode;
        }

        // The game draws its own pointer in menus, and none for a controller, so the Windows one shows only until the first menu.
        static void SetVisible(bool wanted)
        {
            if (!menuReached && MainMenuController.instance) menuReached = true;
            Cursor.visible = wanted || !Application.isFocused || (!menuReached && WhileLoading.Value);
        }

        static bool menuReached;
    }
}
