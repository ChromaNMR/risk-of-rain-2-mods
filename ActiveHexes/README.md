# ActiveHexes

Shows every Hex in play and what it is doing to the run, whichever player holds it. If a teammate has a Hex and you don't, you still see it.

**Who needs it:** only you. It works in anyone's lobby. Hexes come with the Hallowed Concepts DLC.

![Tab opens the scoreboard for three players, and the list opens along the bottom of the screen: four global effects under a red heading, four personal effects under a purple one. The mouse stops on two Hexes, and a box above the list explains each one](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/1-list.avif)

## On The Scoreboard

Hold Tab for the full list. Each Hex has its name, a portrait for each player who holds it, and its effect at the current stacks. Your own portrait has a yellow edge.

![The list up close: four Hexes under Global Effects in red, four under Personal Effects in purple, each with its holders' portraits and its effect. The mouse is on Famine, and a box above it gives your healing loss and Player 2's](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/3-tab.jpg)

- **Global Effects** (red) reach the whole team.
- **Personal Effects** (purple) only hurt the players shown, such as less health or shorter vision.
- **Put the mouse on a Hex** for all of what it does, with a line for each player who holds it.
- **Press a heading** to close the list down to its two headings, and again to open it. It stays that way in later runs.

The numbers are what the game applies, which is not always what the item text says. Hex of Pain reads 30% but takes 23% of your health.

## During Play

Small icons under your health bar show the global effects, then your own personal ones, with their stacks.

![Six Hex icons under the health bar: four after a red edge, two after a purple edge](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/2-icons.jpg)

A Hex leaves the screen while it does nothing: when Hex of Loss switches it off, or when its holder is dead. Rain, Strife and Patience stay after a death, because the game still counts them.

## Customization

### List Under The Scoreboard

Turn on **List Under Scoreboard** to have the list drop down from the scoreboard instead of sitting along the bottom.

![The same list with List Under Scoreboard on: it opens right under the three players and is as wide as the scoreboard, with the box for each Hex below it](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/4-under-scoreboard.avif)

## With Other Mods

- **[PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/):** its graph is under the scoreboard, so the list is always along the bottom.
- **Hexes from other mods** show with the game's own description, under Personal Effects.

## Settings

You can change these in the game with [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/), under Settings > Mod Options. It's optional. Without it, use your mod manager's config editor or `BepInEx/config/chroma.activehexes.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel | On | Shows the icons and the list. If no Hexes show, check this first: 1.0.0's F8 key could turn it off |
| Toggle Key | Not set | A key that switches Show Panel during a run |
| Show Effects | On | Off leaves only names and holders. The mouse still shows the rest |
| Close The List | Off | On keeps the list closed to its headings, the same as pressing one |
| Show Personal Effects | On | Off leaves only the global effects |
| Show Hexes On Other Players | On | Off hides Hexes that only hurt someone else |
| List Under Scoreboard | Off | Covers the middle of the screen. Does nothing when a long scoreboard leaves no room |
| Panel Size | 1 | Bigger or smaller icons and list text |
| Move Right, Move Down | 0 | Moves the icons, not the list, if they overlap another mod's panel |

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
