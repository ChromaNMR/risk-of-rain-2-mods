# Changelog

## 0.2.2

- Fixed a bug where pressing the X during Updating stopped the game closing but left the updater waiting, so the game updated and reopened the next time you quit. The X is now only there while out-of-date mods are listed.
- Fixed a bug where pressing the X during the check closed the notice without hiding anything for the next launch.
- Fixed a bug where the fallback to the game's own web requests threw its replies away, so when every background request failed, so did the check.
- Fixed a bug where Update Now didn't reopen the game if its log file couldn't be written or its job file was damaged.
- Fixed a bug where an unexpected error left the notice on its progress. It now says Update Check Failed.
- Fixed a bug where the progress could count past the number of mods if Windows couldn't start every background thread.

## 0.2.1

- Fixed the notice staying on "Reading the mod list" when the profile has no mods from Thunderstore.

## 0.2.0

- Added Update On Exit: when the game closes, r2modman installs each listed update through its install links, one at a time. r2modman must be open on the profile. Progress goes to `BepInEx\ModUpdateCheck-updates.log`.
- Added Update Now: closes the game, installs the same way, then relaunches the game through Steam.
- Removed Dismiss. Don't Show Again is now the X in the notice's corner.

## 0.1.0

- Added the update check: on launch, every Thunderstore mod in the r2modman profile is compared with its latest version, fetched on background threads.
- Added the main menu notice. It slides in from the right, shows the check's progress, then lists out-of-date mods with Dismiss and Don't Show Again. Any other result slides away after 4 seconds.
