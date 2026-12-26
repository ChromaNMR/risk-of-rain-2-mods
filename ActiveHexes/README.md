# ActiveHexes

Shows every Hex in play under your health bar, whichever player holds it. If you have no Hexes but a teammate does, you still see what theirs are doing to the run.

**Who needs it:** only you. It works in anyone's lobby. Hexes come with the Hallowed Concepts DLC.

![Tab opens the scoreboard for three players, and the list drops down under it: four global effects on the left in red, four personal effects on the right in purple, each with its holder and what it does](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/1-list.webp)

## What You See

During play, a row of small icons with their stacks: global effects first (red edge), then your personal effects (purple edge).

![Six Hex icons under the health bar: four after a red edge, two after a purple edge](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/2-icons.jpg)

While the scoreboard (Tab) is open, the full list drops down under it. Each Hex has its icon, name, stacks, who holds it, and its effect at the current stacks.

![The Tab screen up close: three players and their items, with Global Effects under a red heading on the left and Personal Effects under a purple heading on the right. Each Hex shows who holds it and what it does](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/ActiveHexes/screenshots/3-tab.jpg)

- **Global Effects** (red) reach the whole team. Rain, Strife and Patience add up over all players, so they are one line each. Mimicry, Haunting, Ossification and Greed work around their holder, so each holder has a line.
- **Personal Effects** (purple) only hurt the player named, such as less health or shorter vision. Other players' personal effects are only in the full list, not the row of icons.

A Hex leaves the screen while it does nothing: when Hex of Loss switches it off, or when its holder is dead. Rain, Strife and Patience stay after a death, because the game still counts them.

The numbers are what the game applies, which is not always what the item text says. Hex of Pain reads 30% but takes 23% of your health, and Hex of Famine reads 40% but takes 29% of your healing.

The icons stay put under your health bar however many allies and drones you have. The list moves down as players join, and when you click an item on the scoreboard to read about it. A very long list gets smaller to fit.

## If No Hexes Show

- Nothing shows until a player holds a Hex.
- Check that **Show Panel** is on in the settings. In 1.0.0 the F8 key switched it off, and it stays off after updating.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.activehexes.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel | On | Shows the icons and the list |
| Toggle Key | Not set | A key that switches Show Panel during a run |
| Show Effects | On | Off leaves only names and holders, for a shorter list |
| Show Personal Effects | On | Off leaves only the global effects |
| Show Hexes On Other Players | On | Off hides Hexes that only hurt someone else |
| Panel Size | 1 | Bigger or smaller icons and list text |
| Move Right, Move Down | 0 | Moves the icons, not the list. Use these if they overlap another mod's panel |

## With Other Mods

Hexes added by other mods show with the game's own description, under Personal Effects.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
