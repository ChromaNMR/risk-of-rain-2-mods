// PlayStationIcons: shows the game's own PS5 button icons wherever it would show Xbox ones. Each player who wants it installs it.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using RoR2;

namespace PlayStationIcons
{
    [BepInPlugin(Guid, "PlayStationIcons", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.playstationicons";
        public const string Version = "1.0.0";

        const string XboxSpriteAsset = "tmpsprXboxOneGlyphs";

        // Indexed by Xbox element id. The PS5 entries cannot be copied by id, because the two controllers number
        // their buttons differently from 14 up: Xbox id 16 is D-Pad Up, while PS5 id 16 is L3.
        static readonly string[] Ps5SpriteByXboxElement =
        {
            "LS", "LS", "RS", "RS", "L2", "R2",
            "Cross", "Circle", "Square", "Triangle",
            "L1", "R1", "Create", "Options", "L3", "R3",
            "Up", "Right", "Down", "Left"
        };

        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            // Waits for the game to finish loading, because reading the icon table runs the game's static setup for it.
            RoR2Application.onLoad += SwapIcons;
        }

        static void SwapIcons()
        {
            try
            {
                const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic;
                var table = (IDictionary)typeof(Glyphs).GetField("glyphMap", Any | BindingFlags.Static).GetValue(null);
                FieldInfo elementId = null;
                int swapped = 0, skipped = 0;
                // Every name that means "Xbox pad" is swapped, including the "Gamepad" and "XInput Gamepad" names,
                // since a PlayStation pad running through Steam Input or DS4Windows reports itself as one of those.
                foreach (object key in new ArrayList(table.Keys))
                {
                    var glyph = table[key] as string;
                    if (glyph == null || glyph.IndexOf(XboxSpriteAsset, StringComparison.Ordinal) < 0) continue;
                    if (elementId == null) elementId = key.GetType().GetField("elementId", Any | BindingFlags.Instance);
                    int id = (int)elementId.GetValue(key);
                    if (id < 0 || id >= Ps5SpriteByXboxElement.Length) { skipped++; continue; }
                    table[key] = "<sprite=\"tmpsprPS5GlyphsUnified\" name=\"texPS5GlyphsUnified_" + Ps5SpriteByXboxElement[id] + "\">";
                    swapped++;
                }
                Log.LogInfo("Swapped " + swapped + " Xbox icons for PS5 ones, left " + skipped + " unknown buttons as they were.");
            }
            catch (Exception e)
            {
                Log.LogError("Could not swap the controller icons, so they stay as Xbox: " + e);
            }
        }
    }
}
