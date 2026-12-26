# ModUpdateCheck

Checks your r2modman profile for mod updates when the game starts, and tells you on the main menu.

The notice lists out-of-date mods and can have r2modman update them, now or when you exit.

## Requirements

- Windows and r2modman. The check reads r2modman's profile files, and the update buttons drive r2modman itself.
- Update Now relaunches the game through Steam.
- At launch it asks thunderstore.io for each mod's latest version, one request per mod. It contacts nothing else.

## How it checks

It reads the profile's `mods.yml`, the list r2modman keeps of every installed mod and its version. Mods you imported locally are skipped. Each Thunderstore mod's latest version is fetched on background threads, so the game doesn't wait; 40 mods take about a second. If those requests fail, it falls back to the game's own web requests, which are slower while the game loads.

## The notice

Slides in from the right of the title screen as soon as it opens and shows the check's progress. Then:

- **Mods out of date:** names as many as fit on one line, then "+N more", plus the buttons below. The log lists each with its old and new version.
- **Nothing out of date, or all of it hidden with the X:** says so, then slides away after 4 seconds.

Once closed, it stays away until the next launch.

- **Update Now:** closes the game, has r2modman install each listed update, then relaunches the game through Steam. Steam applies its own launch options, so the doorstop arguments that load BepInEx need to be set there.
- **Update On Exit:** the same, when you close the game yourself, without the relaunch.
- **X:** there while mods are listed. Hides the notice until one of the listed mods gets a newer update, or another mod falls out of date. The list is kept in `BepInEx\config\chroma.modupdatecheck.dismissed.txt`.

Both update buttons need r2modman open on this profile, because a link that starts it cold stops at its profile picker and is lost. The game holds its mod files open, so nothing installs until it has closed. The buttons start the small PowerShell script `Updater.ps1`, shipped next to the mod, which waits for the game to close and then sends r2modman each install link. Each step is written to `BepInEx\ModUpdateCheck-updates.log`.

## Settings

`Testing > Pretend Outdated` in `chroma.modupdatecheck.cfg`: mod names (as in r2modman's folders, like `DropPod-LookingGlass`), separated by commas, to list even when they are up to date. For testing the notice.
