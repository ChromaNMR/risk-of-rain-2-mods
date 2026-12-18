// QuietWarBonds: silences the sound War Bonds plays when its missile countdown starts at a boss. The missiles still fire.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace QuietWarBonds
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "QuietWarBonds", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.quietwarbonds";
        public const string Version = "1.0.0";

        // BarrageOnBossBehaviour spawns this effect once per countdown, on the War Bonds holder, and sends it to every player.
        const string StartEffect = "RoR2/DLC2/Items/BarrageOnBoss/BossMissileStart.prefab";

        // Components that play a sound by themselves when the effect appears. EffectComponent's soundName is cleared
        // separately, since that component also places the effect and must stay on.
        static readonly HashSet<string> SoundComponents = new HashSet<string>
        {
            "AkEvent", "AkAmbient", "LoopSoundPlayer", "ParticleLifetimeSoundPlayer"
        };

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Mute Start Sound", true,
                "Silence the sound War Bonds plays when its missile countdown starts. Off plays it as normal. Takes effect at the next launch.");
            SettingsPage.Add(this, Config, Log, "Silences the sound War Bonds plays at a boss.", "Mute Start Sound");
            if (!Enabled.Value) return;
            RoR2Application.onLoad += OnLoad;
            Log.LogInfo("QuietWarBonds loaded.");
        }

        // The prefab itself is changed, so every copy the game makes from it is silent. That covers effects sent by a
        // host without this mod too, since each player builds the effect from their own copy of the prefab.
        static void OnLoad()
        {
            try
            {
                Addressables.LoadAssetAsync<GameObject>(StartEffect).Completed += h =>
                {
                    try { Mute(h.Result); }
                    catch (Exception e) { Log.LogError("QuietWarBonds could not mute the War Bonds sound: " + e); }
                };
            }
            catch (Exception e)
            {
                Log.LogError("QuietWarBonds could not load the War Bonds effect, so its sound plays as normal: " + e);
            }
        }

        static void Mute(GameObject prefab)
        {
            if (!prefab) { Log.LogError("QuietWarBonds found no War Bonds effect at " + StartEffect + "."); return; }
            var muted = new List<string>();
            foreach (var c in prefab.GetComponentsInChildren<Component>(true))
            {
                if (!c) continue;
                var ec = c as EffectComponent;
                if (ec != null && !string.IsNullOrEmpty(ec.soundName))
                {
                    muted.Add(ec.soundName);
                    ec.soundName = "";
                    continue;
                }
                var b = c as Behaviour;
                if (b != null && b.enabled && SoundComponents.Contains(c.GetType().Name))
                {
                    b.enabled = false;
                    muted.Add(c.GetType().Name + " on " + c.gameObject.name);
                }
            }
            // The component list goes to the log so a sound that still plays can be traced to whatever carries it.
            var all = prefab.GetComponentsInChildren<Component>(true).Where(c => c).Select(c => c.gameObject.name + "/" + c.GetType().Name);
            Log.LogInfo("War Bonds start effect holds: " + string.Join(", ", all.ToArray()));
            Log.LogInfo(muted.Count == 0
                ? "QuietWarBonds found no sound on the War Bonds start effect."
                : "QuietWarBonds muted: " + string.Join(", ", muted.ToArray()));
        }
    }
}
