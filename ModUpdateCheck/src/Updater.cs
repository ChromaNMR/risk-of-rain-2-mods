// Update Now and Update On Exit: start Updater.ps1 hidden, which waits for the game to close and then has r2modman
// install each update through its ror2mm:// links. The mod can't do this itself: the game holds the mod files open
// until it exits. For Update Now the script also relaunches the game through Steam when it's done.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx;

namespace ModUpdateCheck
{
    static class Updater
    {
        static bool queued;

        public static string LogPath { get { return Path.Combine(Paths.BepInExRootPath, "ModUpdateCheck-updates.log"); } }

        // Returns null once the updater is running, or a short line for the notice saying why it isn't.
        public static string Queue(List<OutdatedMod> mods, bool relaunch)
        {
            if (queued) return "Already queued.";
            // A link that starts r2modman cold stops at its profile picker and is dropped, so it has to be open already.
            if (Process.GetProcessesByName("r2modman").Length == 0) return "Open r2modman on this profile first.";
            string script = Path.Combine(Plugin.Dir, "Updater.ps1");
            if (!File.Exists(script))
            {
                Plugin.Log.LogError("Update: " + script + " is missing.");
                return "Updater.ps1 is missing. Reinstall the mod.";
            }

            try
            {
                Directory.CreateDirectory(Paths.CachePath);
                string job = Path.Combine(Paths.CachePath, "ModUpdateCheck-job.txt");
                var lines = new List<string>
                {
                    Process.GetCurrentProcess().Id.ToString(),
                    Path.Combine(Checker.ProfileDir, "mods.yml"),
                    LogPath,
                    relaunch ? "relaunch" : "stay closed",
                };
                lines.AddRange(mods.Select(o => o.Mod.FullName + "|" + o.Mod.Author + "|" + o.Mod.Name + "|" + o.Latest));
                File.WriteAllLines(job, lines.ToArray());

                // Windows PowerShell ships with every Windows. Bypass applies to this one run only, since script
                // running is often switched off machine-wide.
                var psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\" -JobFile \"" + job + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                var p = Process.Start(psi);
                queued = true;
                Plugin.Log.LogInfo((relaunch ? "Update Now" : "Update On Exit") + ": updater started (process " + p.Id + ") for " +
                    mods.Count + " mod(s). Its log: " + LogPath);
                return null;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Update failed to start the updater: " + e);
                return "Couldn't start the updater. See the log.";
            }
        }
    }
}
