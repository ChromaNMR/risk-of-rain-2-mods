// Puts every one of a mod's settings in the game's own menu (Settings > Mod Options) when Risk Of Options is installed.
// Without it they are still in the config file. It reads the mod's config instead of a list kept by hand, so a new setting
// can't be forgotten. Compiled into each mod that uses it, so no mod needs another to be installed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using RiskOfOptions;
using RiskOfOptions.OptionConfigs;
using RiskOfOptions.Options;
using UnityEngine;

namespace ChromaShared
{
    static class SettingsPage
    {
        public const string Guid = "com.rune580.riskofoptions";

        // Call once every setting is bound. atNextLaunch names the settings that only take effect then, so the menu says so.
        public static void Add(BaseUnityPlugin plugin, ConfigFile config, ManualLogSource log, string description, params string[] atNextLaunch)
        {
            if (!Chainloader.PluginInfos.ContainsKey(Guid)) return;
            try { AddAll(plugin, config, log, description, atNextLaunch); }
            catch (Exception e) { log.LogWarning("Could not add the settings to Mod Options: " + e); }
        }

        // Kept apart from Add, because running a method that names Risk Of Options' types fails when it isn't installed.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void AddAll(BaseUnityPlugin plugin, ConfigFile config, ManualLogSource log, string description, string[] atNextLaunch)
        {
            var info = plugin.Info.Metadata;
            ModSettingsManager.SetModDescription(description, info.GUID, info.Name);
            int added = 0;
            foreach (var key in config.Keys)
            {
                var option = Option(config[key], atNextLaunch.Contains(key.Key));
                if (option != null)
                {
                    ModSettingsManager.AddOption(option, info.GUID, info.Name);
                    if (option is ChoiceOption) SpaceChoices(config[key].SettingType);
                    added++;
                }
                else log.LogWarning("Mod Options has no control for " + key.Key + "; change it in the config file.");
            }
            log.LogInfo("Added " + added + " of " + config.Count + " settings to Mod Options.");
            try
            {
                var icon = Icon(Path.GetDirectoryName(plugin.Info.Location));
                if (icon) ModSettingsManager.SetModIcon(icon, info.GUID, info.Name);
            }
            catch (Exception e) { log.LogInfo("No icon in Mod Options: " + e.Message); }
        }

        // Risk Of Options shows a choice by its name in the code, and has no way to give it another. So its own list of texts is
        // changed: BarsAndGraph reads as "Bars And Graph". If that list ever moves, the names only lose their spaces.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SpaceChoices(Type type)
        {
            var api = typeof(ChoiceOption).Assembly.GetType("RiskOfOptions.Lib.LanguageApi");
            var field = api != null ? api.GetField("LanguageEntries", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public) : null;
            var texts = field != null ? field.GetValue(null) as Dictionary<string, string> : null;
            if (texts == null) return;
            foreach (var token in texts.Keys.Where(t => t.Contains(".ITEM.") && Enum.IsDefined(type, texts[t])).ToList())
                texts[token] = Regex.Replace(texts[token], "(?<=[a-z])(?=[A-Z])", " ");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static BaseOption Option(ConfigEntryBase entry, bool restart)
        {
            var range = entry.Description.AcceptableValues;

            var onOff = entry as ConfigEntry<bool>;
            if (onOff != null) return new CheckBoxOption(onOff, restart);

            var shortcut = entry as ConfigEntry<KeyboardShortcut>;
            if (shortcut != null) return new KeyBindOption(shortcut, restart);

            if (entry.SettingType.IsEnum) return new ChoiceOption(entry, restart);

            var number = entry as ConfigEntry<float>;
            var floats = range as AcceptableValueRange<float>;
            if (number != null && floats != null)
            {
                // Risk Of Options writes a % after every slider unless told otherwise.
                float span = floats.MaxValue - floats.MinValue;
                return new StepSliderOption(number, new StepSliderConfig
                {
                    min = floats.MinValue, max = floats.MaxValue, increment = span >= 100f ? 1f : span >= 10f ? 0.5f : 0.05f,
                    formatString = "{0:0.##}", restartRequired = restart
                });
            }
            if (number != null) return new FloatFieldOption(number, restart);

            var whole = entry as ConfigEntry<int>;
            var ints = range as AcceptableValueRange<int>;
            if (whole != null && ints != null)
                return new IntSliderOption(whole, new IntSliderConfig { min = ints.MinValue, max = ints.MaxValue, formatString = "{0}", restartRequired = restart });
            if (whole != null) return new IntFieldOption(whole, restart);
            return null;
        }

        // The package's own icon. Mod managers leave it beside the dll's folder.
        static Sprite Icon(string dir)
        {
            var path = new[] { dir, Path.GetDirectoryName(dir) }.Select(d => Path.Combine(d, "icon.png")).FirstOrDefault(File.Exists);
            if (path == null) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path))) return null;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
    }
}
