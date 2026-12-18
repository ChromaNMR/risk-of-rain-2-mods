// ModUpdateCheck: compares the r2modman profile's Thunderstore mods with their latest versions and says so on the main menu.
// Written in C# 5 because it is built with the .NET Framework csc.exe (no SDK on this machine).
using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RoR2.UI.MainMenu;

namespace ModUpdateCheck
{
    [BepInPlugin(Guid, "ModUpdateCheck", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.modupdatecheck";
        public const string Version = "0.2.0";

        internal static ManualLogSource Log;
        // The plugin's own folder, where Updater.ps1 ships next to the dll.
        internal static string Dir;
        internal static ConfigEntry<string> PretendOutdated;

        void Awake()
        {
            Log = Logger;
            Dir = Path.GetDirectoryName(Info.Location);
            PretendOutdated = Config.Bind("Testing", "Pretend Outdated", "",
                "Mod names as in r2modman's folders (like DropPod-LookingGlass), separated by commas, to list as out of date " +
                "even when they are up to date. For testing the notice; leave empty otherwise.");
            try
            {
                new Harmony(Guid).Patch(AccessTools.Method(typeof(MainMenuController), "Start"),
                    postfix: new HarmonyMethod(typeof(Plugin), "AfterMainMenuStart"));
                // The check runs as a coroutine on this plugin, so its web requests never hold up loading.
                StartCoroutine(Checker.Run());
                Log.LogInfo("ModUpdateCheck loaded. Profile: " + Checker.ProfileDir);
            }
            catch (Exception e)
            {
                Log.LogError("ModUpdateCheck failed to start and is off: " + e);
            }
        }

        static void AfterMainMenuStart(MainMenuController __instance)
        {
            try { Toast.OnMainMenu(__instance); }
            catch (Exception e) { Log.LogError("Showing the update notice failed: " + e); }
        }
    }
}
