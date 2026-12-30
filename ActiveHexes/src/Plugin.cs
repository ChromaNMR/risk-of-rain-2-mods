// ActiveHexes: shows every Hex in play, whoever holds it. Icons under the health bar; Tab opens the full list along the
// bottom of the screen or under the scoreboard, with what each one is doing right now.
// Reads only what the game already sends every player, so it works in anyone's lobby. Client-side only.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;

namespace ActiveHexes
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "ActiveHexes", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.activehexes";
        public const string Version = "1.2.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> ShowPanel, ShowEffects, ShowPersonal, ShowOthersOwn, CloseList, UnderBoard;
        internal static ConfigEntry<KeyboardShortcut> PanelKey;
        internal static ConfigEntry<float> PanelSize, MoveRight, MoveDown;

        bool failed;      // for the rest of this run

        void Awake()
        {
            Log = Logger;
            ShowPanel = Config.Bind("Panel", "Show Panel", true, "Show the Hex icons during a run, and the full list while the scoreboard (Tab) is open.");
            // Was "Panel Key", on F8. A new name, because BepInEx would keep the F8 saved by 1.0.0.
            PanelKey = Config.Bind("Panel", "Toggle Key", new KeyboardShortcut(KeyCode.None),
                "Switches Show Panel during a run. Not set by default, so it can't be pressed by accident.");
            ShowEffects = Config.Bind("Panel", "Show Effects", true,
                "In the full list, show what each Hex does in a few words. Off leaves only names and holders. Putting the mouse on a Hex shows all of what it does either way.");
            CloseList = Config.Bind("Panel", "Close The List", false,
                "Keep the full list closed to its two headings, with how many Hexes each has. It is the same as pressing a heading while the scoreboard is open, which also opens it again. Leaves more room for other mods.");
            ShowPersonal = Config.Bind("Panel", "Show Personal Effects", true,
                "Show Hexes that only hurt their holder, such as reduced health: the purple icons and the Personal Effects list. " +
                "Off leaves only the global effects, which reach everyone.");
            ShowOthersOwn = Config.Bind("Panel", "Show Hexes On Other Players", true,
                "In the full list, also show other players' personal effects. They never get an icon during play. Needs Show Personal Effects.");
            PanelSize = Config.Bind("Layout", "Panel Size", 1f,
                new ConfigDescription("Size of the icons and of the lines in the list. At 1, all 14 Hexes fit the health bar's width. With more than five Hexes on one side of the list, its lines get smaller.",
                    new AcceptableValueRange<float>(0.5f, 2f)));
            UnderBoard = Config.Bind("Layout", "List Under Scoreboard", false,
                "On: the full list drops down from the scoreboard, as wide as it is. Off: it is along the bottom of the screen, clear of the middle. " +
                "Does nothing while PartyDamage is installed, because its graph is under the scoreboard, or when a long scoreboard leaves no room there.");
            MoveRight = Config.Bind("Layout", "Move Right", 0f, new ConfigDescription("Moves the icons right, in HUD units. Negative moves them left. The list stays where it is.",
                new AcceptableValueRange<float>(-500f, 1500f)));
            MoveDown = Config.Bind("Layout", "Move Down", 0f, new ConfigDescription("Moves the icons down, in HUD units. Negative moves them up. The list stays where it is.",
                new AcceptableValueRange<float>(-800f, 800f)));
            SettingsPage.Add(this, Config, Log, "Every player's active Hexes, and what each is doing to the run.");
            // What failed in the last run is tried again in this one.
            Run.onRunStartGlobal += run => { failed = false; Panel.RetryIcons(); };
            Log.LogInfo("ActiveHexes loaded.");
        }

        // Not KeyboardShortcut.IsDown: that refuses the press while any other key is held, such as a movement key.
        static bool Pressed(KeyboardShortcut shortcut)
        {
            if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey)) return false;
            foreach (var modifier in shortcut.Modifiers)
                if (!Input.GetKey(modifier)) return false;
            // The key can be a letter, which must not switch the panel while it is typed in chat.
            foreach (var events in MPEventSystem.readOnlyInstancesList)
            {
                var selected = events ? events.currentSelectedGameObject : null;
                if (selected && selected.GetComponent<TMP_InputField>()) return false;
            }
            return true;
        }

        void Update()
        {
            if (failed) return;
            try
            {
                if (Pressed(PanelKey.Value)) ShowPanel.Value = !ShowPanel.Value;
                Panel.Update();
            }
            catch (Exception e)
            {
                failed = true;
                Panel.Destroy();
                Log.LogError("ActiveHexes failed and is off for this run: " + e);
            }
        }
    }
}
