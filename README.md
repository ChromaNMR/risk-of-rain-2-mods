# Risk of Rain 2 Mods

Nine mods for Risk of Rain 2. Each needs only BepInExPack and works without the others.

| Mod | What it does | Who needs it |
| --- | --- | --- |
| [RainCheck](RainCheck) | Save a run and pick it up later, solo or multiplayer | Host |
| [HostReady](HostReady) | The lobby waits until everyone has pressed Ready | Host |
| [PartyDamage](PartyDamage) | Every player's damage, live, with a graph | Host |
| [ActiveHexes](ActiveHexes) | Every Hex in play and what it is doing to the run | Each player who wants it |
| [MimicMarker](MimicMarker) | Marks Mimics posing as chests | Each player who wants it |
| [SeekerHud](SeekerHud) | Seeker's petals and R cooldown around the crosshair | Each player who wants it |
| [PlayStationIcons](PlayStationIcons) | PS5 button icons instead of Xbox ones | Each player who wants it |
| [QuietWarBonds](QuietWarBonds) | Silences War Bonds' countdown sound | Each player who wants it |
| [FreeMouse](FreeMouse) | Stops the game taking the mouse after launch until you click into it | Each player who wants it |

[ChromaPack](ChromaPack) installs the first eight at once; FreeMouse isn't on Thunderstore yet. [ModUpdateCheck](ModUpdateCheck) is for my own use and isn't on Thunderstore, whose rules leave updating to mod managers.

I recommend backing up your profile as a precaution before using RainCheck, as it can write data to it. [Here is how](RainCheck/README.md#back-up-your-profile).

Found a bug? [Open an issue](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues) and add your `BepInEx/LogOutput.log`.

## How It Is Laid Out

Each folder is one mod. Its `README.md`, `CHANGELOG.md`, `manifest.json` and `icon.png` go into the package as they are, so they are written for players; build and release notes live here instead. Files in a mod's `ship` folder go beside its dll. `shared` holds code compiled into more than one mod, so that no mod has to depend on another. `ChromaPack` is a modpack: it has no `src`, only a manifest listing the other mods.

## Building

`just build RainCheck`, or `scripts/build.ps1 RainCheck` from PowerShell. It compiles with the .NET Framework C# compiler that ships with Windows, so no SDK is needed, and the code stays at C# 5. It needs the game, and an r2modman Default profile with BepInExPack and Risk Of Options installed; pass `-Game` or `-Profile` if either lives elsewhere. Risk Of Options is needed only to compile the settings pages.

The result is `<Mod>/build/Chroma-<Mod>.zip`: the Thunderstore package, also importable through r2modman's *Import local mod*.

## Testing

`just clean-test` starts the game with BepInExPack and one mod at a time, then reports anything that failed to load or logged an error the bare game doesn't. It proves a mod needs nothing else; it stops at the main menu, so whether the mod does its job still takes a run.

## Releasing

1. Raise the version in `manifest.json` and `src/Plugin.cs`, and add it to the top of `CHANGELOG.md`. r2modman reads the first, BepInEx logs the second, and **an uploaded version can never be changed**, so a mismatch is there for good.
2. Commit and push, so GitHub has what players get.
3. `just publish RainCheck` checks the package, builds it, shows the changelog entry and uploads it once you answer `y`. Add `-DryRun` to stop before the upload. The first time, it asks for a Thunderstore service account token, which Windows encrypts into `~/.thunderstore-token`, outside the repo.
4. Once it is live, put the new version in `ChromaPack/manifest.json`, then release `ChromaPack` the same way. The pack goes last because Thunderstore rejects one that lists a version it doesn't have.

A mod's first version is uploaded on the website instead, which is where its categories are chosen. `just release RainCheck` builds it and opens the folder with the zip. It needs the **AI Generated** category, because mods made with AI tools may be removed without it.

## How It Was Made

The code was written with the help of Claude, an AI. Licensed under [PolyForm Noncommercial 1.0.0](LICENSE).
