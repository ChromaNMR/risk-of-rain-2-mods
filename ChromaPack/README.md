# ChromaPack

Installs seven of my Risk of Rain 2 mods at once. The pack has no code of its own, so you can disable or remove any mod you don't want and the rest keep working.

**Who needs it:** only you. Nobody else in your lobby has to install anything.

**Before you start:** In order to stop a loaded run from counting twice in your lifetime stats, [RainCheck](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/RainCheck/) interacts with your player profile. As a precaution, I recommend backing up your profile first. Close the game, then copy this folder somewhere safe. On Steam, it's here by default: `<Steam folder>\userdata\<Steam ID>\632360\remote\UserProfiles`

**Recommended:** [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/), which isn't part of the pack. With it, your own stats and everyone's damage from [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/) share one panel.

## What You Get

| Mod | What it does | Works |
| --- | --- | --- |
| [RainCheck](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/RainCheck/) | Saves a run so you can carry on later, and sets up your lobby | When you host |
| [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/) | Shows every player's damage live, and what most of yours came from | When you host |
| [ActiveHexes](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/ActiveHexes/) | Shows every Hex in play and what it is doing to the run | In any lobby |
| [MimicMarker](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/MimicMarker/) | Marks Mimics posing as chests | In any lobby |
| [SeekerHud](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/SeekerHud/) | Shows Seeker's petals and R cooldown around the crosshair | In any lobby |
| [PlayStationIcons](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PlayStationIcons/) | Shows PS5 button icons instead of Xbox ones | In any lobby |
| [QuietWarBonds](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/QuietWarBonds/) | Silences War Bonds' countdown sound | In any lobby |

They all work in single player too. [PlayStationIcons](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PlayStationIcons/) changes the icons for Xbox controllers too, so disable it if you want to keep the Xbox ones.

## Save A Run And Come Back To It

[RainCheck](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/RainCheck/) saves solo and multiplayer runs. Open the saves screen in the lobby, pick a run and press **Load**. The saves are on the host's PC, so the same person has to host next time. One button invites the friends you always play with.

![A three-player lobby: opening the saves screen, looking through a few runs, and loading one that is in progress, which changes everyone to the survivors they had](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/1-load-a-save.webp)

To stop for the night, End After Stage saves the run at the next teleporter or portal and ends it for everyone at once, on the end screen.

![End After Stage: Drifter sprints into the blue portal in the Bazaar Between Time, the run is saved, and the end screen opens. The Damage tab then shows each player's sources, and the run's graph up close](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/6-end-of-run.webp)

## See Who Did The Damage

[PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/) lists every player's damage as it happens. When the run ends, a **Damage** tab on the end screen shows the whole run as a graph, with each player's sources and biggest hit. Only the host sees the panel and the tab, even if friends have the mod too.

This clip has [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/) installed too.

![Tab opens the scoreboard for three players with the damage graph under it. The mouse changes the graph from 5 to 10 minutes, presses a player to see their sources, then opens and closes the list of stat priorities](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/7-tab.avif)

## Know What Every Hex Does

Open the scoreboard and [ActiveHexes](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/ActiveHexes/) lists each Hex, who holds it and what it is doing to the run.

![Tab opens the scoreboard for three players, and the list opens along the bottom of the screen: four global effects under a red heading, four personal effects under a purple one. The mouse stops on two Hexes, and a box above the list explains each one](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/1-list.avif)

## Settings

Each mod's page lists its settings. Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change them in the game, under Settings > Mod Options. It is optional and not part of the pack.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, say which mod it is and add your `BepInEx/LogOutput.log`.

## Disclaimer

I made these mods for myself and my friends, and I'm happy to share them. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and they're provided as is. Updates aren't guaranteed, a game update may break them, and showcase media may not match the latest version.

The mods' code was written with the help of Claude, an AI.
