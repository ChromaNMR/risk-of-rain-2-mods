# Risk of Rain 2 Mods

Eight mods for Risk of Rain 2. Each needs only BepInExPack and works without the others.

| Mod | What it does | Who needs it |
| --- | --- | --- |
| [RainCheck](RainCheck) | Save a run and pick it up later, solo or multiplayer, and set up the lobby faster | Host |
| [PartyDamage](PartyDamage) | Every player's damage, live, with a graph | Host |
| [ActiveHexes](ActiveHexes) | Every Hex in play and what it is doing to the run | Each player who wants it |
| [MimicMarker](MimicMarker) | Marks Mimics posing as chests | Each player who wants it |
| [SeekerHud](SeekerHud) | Seeker's petals and R cooldown around the crosshair | Each player who wants it |
| [PlayStationIcons](PlayStationIcons) | PS5 button icons instead of Xbox ones | Each player who wants it |
| [QuietWarBonds](QuietWarBonds) | Silences War Bonds' countdown sound | Each player who wants it |
| [FreeMouse](FreeMouse) | Stops the game taking the mouse after launch until you click into it | Each player who wants it |

[ChromaPack](ChromaPack) installs the first seven at once; FreeMouse is on Thunderstore on its own. [ModUpdateCheck](ModUpdateCheck) is for my own use and isn't on Thunderstore, whose rules leave updating to mod managers.

[What each mod puts on screen](SCREENS.md) has a map of every screen, showing which mod each part belongs to.

RainCheck can write to your player profile, so back the profile up before you first use it. [Here is how](RainCheck/README.md#back-up-your-profile).

Found a bug? [Open an issue](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues) and add your `BepInEx/LogOutput.log`.

The rest of this file is for building and releasing the mods.

## Layout

| Path | What it holds |
| --- | --- |
| `<Mod>/src/` | The C# source. `Plugin.cs` is the entry point and holds the version |
| `<Mod>/manifest.json`, `README.md`, `CHANGELOG.md`, `icon.png` | The mod's Thunderstore page, packed as they are |
| `<Mod>/art/` | Pictures compiled into the dll. Only RainCheck has one, drawn by `scripts/raincheck-art.py`, which needs Python with Pillow, Edge and the Nasalization font |
| `<Mod>/ship/` | Extra files packed beside the dll: ModUpdateCheck's updater, and the licence of the font RainCheck's numbers are in |
| `<Mod>/screenshots/` | Pictures for the mod's README. Not packed |
| `<Mod>/build/` | The dll, the unpacked package and `Chroma-<Mod>.zip`. Not tracked |
| `ChromaPack/` | The modpack: a manifest listing the other mods, with no `src` |
| `SCREENS.md`, `screens/` | Which mod owns what on each screen, and its maps. Update both when a mod's part moves |
| `shared/` | Source compiled into every mod that calls it |
| `scripts/` | Build, check, test and publish, run through the `justfile` at the top |

A mod's README and changelog are read by players on Thunderstore, so build and release notes live here instead. Its README links its screenshots by their full GitHub address, because Thunderstore shows no picture from inside the zip.

`shared/` is compiled into each mod rather than shipped as its own dll. A shared dll would be a second dependency, and every mod promises to need BepInExPack and nothing else.

## Commands

| Command | What it does |
| --- | --- |
| `just build <Mod>` | Compiles the mod and packs its zip |
| `just check [<Mod>,<Mod>]` | Catches what would spoil a release. With no mods it checks every public mod and the pack |
| `just clean-test [<Mod>,<Mod>]` | Starts the game with BepInExPack and one mod at a time, to prove each loads alone |
| `just release <Mod>` | Checks and builds a mod, then opens the folder with its zip, for a first upload |
| `just push [-DryRun]` | Pushes `main` to GitHub after checking nothing private goes with it |
| `just publish <Mod> [-DryRun]` | Uploads a new version to Thunderstore |
| `just update --all [-DryRun]` | Pushes `main`, then uploads every mod with a new version and the pack last, without asking |
| `just lunar [amount]` | Sets the lunar coins in your player profile, `max` by default, for testing. It refuses while the game is running, which would write the old count back on exit |

`just` on its own lists the recipes as they are now, which this table may not. Each recipe runs a script in `scripts/` with PowerShell 7, which also runs them directly: `scripts/build.ps1 RainCheck`. The `justfile` pins its shell to my Git install at `D:/dev/git/bin/bash.exe`. On another PC, change that line or call the scripts yourself.

## Building

`build.ps1` compiles with the .NET Framework `csc.exe` that ships with Windows, so no SDK is needed. That compiler stops at C# 5, so the code has no `$""` strings, `?.`, `nameof` or expression-bodied members; any of them fails the build.

It compiles against the game's own assemblies and the BepInEx in r2modman's Default profile, which also needs Risk Of Options installed. Pass `-Game` or `-Profile` if either lives somewhere else. Risk Of Options is only needed to compile the settings pages: the mods run without it. A mod gets `shared/SettingsPage.cs` when its source calls `SettingsPage.Add(`. A new shared file needs its own line in `build.ps1`.

The zip is the Thunderstore package. It also imports into r2modman through *Settings > Import local mod*.

## Checking

`just check` catches what Thunderstore would make permanent. It compares the version in `manifest.json`, `src/Plugin.cs` and the top of `CHANGELOG.md`: r2modman shows the first and BepInEx logs the second, so a mismatch confuses every bug report for that version. It fails a mod that needs anything beside BepInExPack, and checks each version the pack lists against that mod's own manifest. The rest of what it checks is listed in `scripts/check.ps1`.

**A new public mod has to be added to the default list in both `check.ps1` and `clean-test.ps1`.** Otherwise a bare `just check` or `just clean-test` skips it and still passes.

## Testing

`just clean-test` builds its own profile in `.testprofile/`, so r2modman's profiles are never touched. It starts BepInExPack alone first to learn the errors the bare game logs, then each mod in turn, and reports anything that failed to load or logged a new error. Logs go to `.testprofile-logs/`. `-With <package>` adds a package from r2modman's cache to every launch, and `-Together` loads all the mods in one launch. Every launch also has `Groove_Salad-SkipIntro_UltraDeluxeEdition` from that cache, so the intro doesn't play each time; `-PlayIntro` leaves it out.

The game loads the real player profile whatever mods it has, so the script copies it to `.testprofile-backups/` before it starts. Steam has to be running, or the game quits at once; the script starts Steam if it isn't. The game folder needs BepInEx's `winhttp.dll`, which r2modman puts there the first time it starts the game modded.

It stops at the main menu, so it proves a mod loads, not that it works. That still takes a run with the zip imported into r2modman.

## Releasing

| What changed | How it reaches players |
| --- | --- |
| Only a README or changelog | Edit it on the mod's Thunderstore page and here. No new version |
| Code, settings, icon or description | A new version, with the steps below |

1. Raise the version in `manifest.json` and `src/Plugin.cs`, and add it to the top of `CHANGELOG.md`. A fix goes from 1.0.0 to 1.0.1, a feature to 1.1.0.
2. `just build <Mod>`, import the zip into r2modman and play a run with it. This comes before anything else because **an uploaded version can never be changed or replaced**. A broken one can only be fixed by the next number up.
3. Commit, then `just push`, so GitHub has what players get.
4. `just publish <Mod>`.
5. Put the new version in `ChromaPack/manifest.json`, raise the pack's own version and changelog, push, then `just publish ChromaPack`. One pack update can carry several mods. The pack goes last because Thunderstore rejects a pack that lists a version it doesn't have.

`just push` pushes only `main`, by name, because `master` holds history kept off GitHub on purpose. It refuses when GitHub has commits this copy doesn't, when a tracked file is one meant to stay on this PC (`CLAUDE.md`, `.claude/`, `PLAN.md`, `Archive/`, test profiles, builds), or when the Thunderstore token appears in the commits going up. **A pushed file stays in the repo's history even after it is deleted**, so those checks come before the push, not after. It lists the commits and asks for `y`. It never forces.

`just publish` refuses to upload unless the check passes, the version is higher than the live one, and `main` is committed and pushed. It sends the live page's categories back with the upload, so an update can't drop one. Change them on the website. It refuses a page without AI Generated. Then it shows the changelog entry and asks for `y`. Afterwards it says if the live README isn't the one here, since a README edited on the website can outlive the update. `-DryRun` does everything except the upload and needs no token.

`just update --all` does steps 3 to 5 in one go once everything is committed, the pack's new version included. It answers yes to every question `just push` and `just publish` ask, but keeps all their checks. It compares each version here with the live one, so mods with nothing new are skipped, and it checks all the new ones before the first upload. If one fails it stops, and running it again carries on from there. **Nothing asks before an upload that can't be undone**, so test the zips first and look at `-DryRun`.

The first time, `just publish` asks for a token from a Thunderstore service account (*Teams > ChromaNMR > Service Accounts*). Windows encrypts it for my account into `~/.thunderstore-token`, outside the repo, so a copy of the file is no use to anyone else.

A mod's first version is uploaded on the website, because that is where its categories are chosen. `just release <Mod>` builds it and opens the folder with the zip. It needs the AI Generated category, because Risk of Rain 2 mods made with AI tools can be removed without it.

## How It Was Made

The code was written with the help of Claude, an AI. Licensed under [PolyForm Noncommercial 1.0.0](LICENSE).
