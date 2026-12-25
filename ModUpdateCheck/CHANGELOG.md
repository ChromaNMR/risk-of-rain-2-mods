# Changelog

## 0.2.1

- Fixed the notice staying on "Reading the mod list" when the profile has no mods from Thunderstore.

## 0.2.0

- Added Update On Exit: when the game closes, r2modman installs each listed update through its install links, one at a time. r2modman must be open on the profile. Progress goes to `BepInEx\ModUpdateCheck-updates.log`.
- Added Update Now: closes the game, installs the same way, then relaunches the game through Steam.
- Removed Dismiss. Don't Show Again is now the X in the notice's corner.

## 0.1.0

- Added the update check: on launch, every Thunderstore mod in the r2modman profile is compared with its latest version, fetched on background threads.
- Added the main menu notice. It slides in from the right, shows the check's progress, then lists out-of-date mods with Dismiss and Don't Show Again. Any other result slides away after 4 seconds.
