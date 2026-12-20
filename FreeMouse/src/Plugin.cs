// FreeMouse: stops the game taking the mouse after launch until the player clicks into its window, and stops it acting on keys typed elsewhere.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using RoR2;
using RoR2.UI.MainMenu;
using Rewired;
using UnityEngine;

namespace FreeMouse
{
    [BepInPlugin(Guid, "FreeMouse", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.freemouse";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        Func<bool> inputThinksFocused;
        MethodInfo setInputFocus;

        void Awake()
        {
            Log = Logger;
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
            try
            {
                setInputFocus = AccessTools.Method(typeof(InputManager_Base), "OnApplicationFocus");
                if (setInputFocus == null) throw new MissingMethodException("InputManager_Base.OnApplicationFocus is gone");
                inputThinksFocused = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), AccessTools.PropertyGetter(typeof(ReInput), "applicationIsFocused"));
            }
            catch (Exception e)
            {
                inputThinksFocused = null;
                Log.LogError("FreeMouse can't stop the game hearing keys typed in other windows, probably because of a game update: " + e);
            }
        }

        // Rewired, which reads the game's input, starts out believing the game is in front and only hears otherwise when focus
        // changes. If the player keeps typing elsewhere through the launch, the game never gets focus to lose, so it acts on every
        // key: an Enter meant for another window started a lobby. Checked every frame, because Rewired starts over when it resets.
        void Update()
        {
            if (inputThinksFocused == null || !ReInput.isReady || inputThinksFocused() == InFront()) return;
            var input = FindObjectOfType<InputManager_Base>();
            if (!input) return;
            try { setInputFocus.Invoke(input, new object[] { InFront() }); }
            catch (Exception e)
            {
                inputThinksFocused = null;
                Log.LogError("FreeMouse could not tell the game's input that focus changed, so it has stopped trying: " + e);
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

        // The game asks for Confined when a menu is open and Locked when none is, which includes the whole of startup.
        static void SetLock(CursorLockMode wanted)
        {
            var mode = ClickedIn() && InFront() ? wanted : CursorLockMode.None;
            if (Cursor.lockState != mode) Cursor.lockState = mode;
        }

        // The game draws its own pointer in menus, so before the click the Windows one shows only until the first menu.
        static void SetVisible(bool wanted)
        {
            if (!menuReached && MainMenuController.instance) menuReached = true;
            Cursor.visible = wanted || !InFront() || (!ClickedIn() && !menuReached);
        }

        // Being in front isn't enough, because the game's window puts itself there when it opens. A click on another monitor can
        // reach the game before it loses focus, so the pointer has to be over the window too. A run counts as a click, since
        // aiming needs the lock and a controller can start one without the mouse.
        static bool ClickedIn()
        {
            if (clickedIn) return true;
            if (Run.instance) clickedIn = true;
            else if (InFront() && (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2)))
            {
                var p = Input.mousePosition;
                clickedIn = p.x >= 0f && p.y >= 0f && p.x < Screen.width && p.y < Screen.height;
            }
            if (clickedIn) Log.LogInfo("The game has the mouse from here on.");
            return clickedIn;
        }

        // Asks Windows, because Application.isFocused is wrong at launch: if the player keeps typing elsewhere, Windows refuses to
        // bring the game forward, but Unity still reports that it has focus.
        static bool InFront()
        {
            uint process;
            GetWindowThreadProcessId(GetForegroundWindow(), out process);
            return process == ownProcess;
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        static readonly uint ownProcess = (uint)Process.GetCurrentProcess().Id;
        static bool clickedIn;
        static bool menuReached;
    }
}
