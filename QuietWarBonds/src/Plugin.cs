// QuietWarBonds: silences the sound War Bonds plays when its missile countdown starts at a boss. The missiles still fire.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using RoR2;

namespace QuietWarBonds
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "QuietWarBonds", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.quietwarbonds";
        public const string Version = "1.0.1";

        // BarrageOnBossBehaviour spawns this effect once per countdown, on the War Bonds holder, and sends it to every player.
        const string StartEffect = "BossMissileStart";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Mute Start Sound", true,
                "Silence the sound War Bonds plays when its missile countdown starts. Off plays it as normal. Takes effect at the next launch.");
            SettingsPage.Add(this, Config, Log, "Silences the sound War Bonds plays at a boss.", "Mute Start Sound");
            if (!Enabled.Value) { Log.LogInfo("QuietWarBonds loaded. Mute Start Sound is off, so the sound plays as normal."); return; }
            EffectCatalog.availability.CallWhenAvailable(OnEffectsReady);
            Log.LogInfo("QuietWarBonds loaded.");
        }

        static void OnEffectsReady()
        {
            try { Mute(); }
            catch (Exception e) { Log.LogError("QuietWarBonds could not mute the War Bonds sound, so it plays as normal: " + e); }
        }

        // The game plays the name held in its effect catalog, which is baked apart from the prefab: clearing soundName on the
        // prefab's EffectComponent changes nothing. Each player's game plays the sound from its own catalog, so this also
        // covers effects sent by a host without the mod.
        static void Mute()
        {
            var def = EffectCatalog.GetEffectDef(EffectCatalog.FindEffectIndex(StartEffect));
            if (def == null) { Log.LogError("QuietWarBonds found no effect called " + StartEffect + ", so the sound plays as normal."); return; }
            string sound = def.spawnSoundEventName;
            if (string.IsNullOrEmpty(sound)) { Log.LogWarning("QuietWarBonds found no sound on " + StartEffect + ", so there is nothing to mute."); return; }
            typeof(EffectDef).GetProperty("spawnSoundEventName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .GetSetMethod(true).Invoke(def, new object[] { "" });
            // Read back, so the log reports what the game will play and not what was attempted.
            if (string.IsNullOrEmpty(def.spawnSoundEventName)) Log.LogInfo("QuietWarBonds muted: " + sound);
            else Log.LogError("QuietWarBonds could not mute " + sound + ", so it plays as normal.");
        }
    }
}
