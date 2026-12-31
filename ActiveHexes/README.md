# ActiveHexes

Shows every Hex in play under your health bar, whichever player holds it. If you have no Hexes but a teammate does, you still see what theirs are doing to the run.

**Who needs it:** only you. It works in anyone's lobby. Hexes come with the Hallowed Concepts DLC.

![Tab opens the scoreboard for three players, and the list opens along the bottom of the screen: four global effects under a red heading, four personal effects under a purple one. The mouse stops on two Hexes, and a box above the list explains each one](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/1-list.webp)

## What You See

During play, a row of small icons with their stacks: global effects first (red edge), then your personal effects (purple edge).

![Six Hex icons under the health bar: four after a red edge, two after a purple edge](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/2-icons.jpg)

While the scoreboard (Tab) is open, the full list is along the bottom, between your health bar and your skills. Each Hex is one line: its name, a portrait for each player who holds it, and its effect at the current stacks. Your own portrait has a yellow edge.

![The list up close: four Hexes under Global Effects in red, four under Personal Effects in purple, each with its holders' portraits and its effect. The mouse is on Famine, and a box above it gives your healing loss and Player 2's](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/3-tab.jpg)

To have the list drop down from the scoreboard instead, turn on **List Under Scoreboard**.

![The same list with List Under Scoreboard on: it opens right under the three players and is as wide as the scoreboard, with the box for each Hex below it](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/4-under-scoreboard.webp)

- **Global Effects** (red) reach the whole team. Rain, Strife and Patience add up over all players. Mimicry, Haunting, Ossification and Greed work around each holder.
- **Personal Effects** (purple) only hurt the players shown, such as less health or shorter vision. Other players' personal effects are only in the full list, not the row of icons.
- **Put the mouse on a Hex** for all of what it does. When several players hold it, each has a line there. The list itself shows your number, or the first holder's when you have none.
- **Press a heading** to close the list down to its two headings, and again to open it. It stays that way in later runs.

A Hex leaves the screen while it does nothing: when Hex of Loss switches it off, or when its holder is dead. Rain, Strife and Patience stay after a death, because the game still counts them.

The numbers are what the game applies, which is not always what the item text says. Hex of Pain reads 30% but takes 23% of your health, and Hex of Famine reads 40% but takes 29% of your healing.

The icons stay put under your health bar however many allies and drones you have. With more than five Hexes in a column, the lines in the list get smaller.

## If No Hexes Show

- Nothing shows until a player holds a Hex.
- Check that **Show Panel** is on in the settings. In 1.0.0 the F8 key switched it off, and it stays off after updating.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.activehexes.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel | On | Shows the icons and the list |
| Toggle Key | Not set | A key that switches Show Panel during a run |
| Show Effects | On | Off leaves only names and holders. The mouse still shows the rest |
| Close The List | Off | On keeps the list closed to its headings, the same as pressing one |
| Show Personal Effects | On | Off leaves only the global effects |
| Show Hexes On Other Players | On | Off hides Hexes that only hurt someone else |
| List Under Scoreboard | Off | On puts the list under the scoreboard, as wide as it is. It covers the middle of the screen. Does nothing with PartyDamage installed, or when a long scoreboard leaves no room |
| Panel Size | 1 | Bigger or smaller icons and list text |
| Move Right, Move Down | 0 | Moves the icons, not the list. Use these if they overlap another mod's panel |

## With Other Mods

[PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/)'s graph is under the scoreboard, so with it installed the list is always along the bottom. The graph ends above the list, however long that is.

Hexes added by other mods show with the game's own description, under Personal Effects.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
