// ActiveHexes: shows every Hex in play on the left of the HUD, whoever holds it. Icons during play; Tab opens the full
// list with what each one is doing right now.
// Reads only what the game already sends every player, so it works in anyone's lobby. Client-side only.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using UnityEngine;

namespace ActiveHexes
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "ActiveHexes", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.activehexes";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> ShowPanel, ShowEffects, ShowPersonal, ShowOthersOwn;
        internal static ConfigEntry<KeyboardShortcut> PanelKey;
        internal static ConfigEntry<float> PanelSize, MoveRight, MoveDown;

        bool failed;

        void Awake()
        {
            Log = Logger;
            ShowPanel = Config.Bind("Panel", "Show Panel", true, "Show the Hex icons during a run, and the full list while the scoreboard (Tab) is open. Panel Key switches this.");
            PanelKey = Config.Bind("Panel", "Panel Key", new KeyboardShortcut(KeyCode.F8), "Shows or hides the Hexes during a run.");
            ShowEffects = Config.Bind("Panel", "Show Effects", true,
                "In the full list, show what each Hex does under its name. Off leaves only names and holders, which makes the list about half as tall.");
            ShowPersonal = Config.Bind("Panel", "Show Personal Effects", true,
                "Show Hexes that only hurt their holder, such as reduced health: the second row of icons and the Personal Effects list. " +
                "Off leaves only the global effects, which reach everyone.");
            ShowOthersOwn = Config.Bind("Panel", "Show Hexes On Other Players", true,
                "In the full list, also show other players' personal effects. They never get an icon during play. Needs Show Personal Effects.");
            PanelSize = Config.Bind("Layout", "Panel Size", 1f,
                new ConfigDescription("Size of the icons and the list. 1 makes them as wide as the money box above. A long list shrinks below this to fit the screen.",
                    new AcceptableValueRange<float>(0.5f, 2f)));
            MoveRight = Config.Bind("Layout", "Move Right", 0f, new ConfigDescription("Moves the icons and the list right, in HUD units. Negative moves it left.",
                new AcceptableValueRange<float>(-500f, 1500f)));
            MoveDown = Config.Bind("Layout", "Move Down", 0f, new ConfigDescription("Moves the icons and the list down, in HUD units. Negative moves it up.",
                new AcceptableValueRange<float>(-800f, 800f)));
            SettingsPage.Add(this, Config, Log, "Every player's active Hexes, and what each is doing to the run.");
            Log.LogInfo("ActiveHexes loaded.");
        }

        void Update()
        {
            if (failed) return;
            try
            {
                // Not KeyboardShortcut.IsDown: that refuses the press while any other key is held, such as a movement key.
                var key = PanelKey.Value.MainKey;
                if (key != KeyCode.None && Input.GetKeyDown(key)) ShowPanel.Value = !ShowPanel.Value;
                Panel.Update();
            }
            catch (Exception e)
            {
                failed = true;
                Panel.Destroy();
                Log.LogError("ActiveHexes failed and is off until the next launch: " + e);
            }
        }
    }
}
