# ActiveHexes

Shows every Hex in play on the left of the screen, whichever player holds it. If you have no Hexes but a teammate does, you still see what theirs are doing to the run.

**Who needs it:** only you. It works in anyone's lobby. Hexes come with the Hallowed Concepts DLC.

## What You See

During play, a small bar of icons with their stacks: global effects on the first row, your personal effects on the second.

While the scoreboard (Tab) is open, the bar opens into the full list. Each Hex has its icon, name, stacks, who holds it, and its effect at the current stacks.

- **Global Effects** (red) reach the whole team. Rain, Strife and Patience add up over all players, so they are one line each. Mimicry, Haunting, Ossification and Greed work around their holder, so each holder has a line.
- **Personal Effects** (purple) only hurt the player named, such as less health or shorter vision. Other players' personal effects are only in the full list, not the bar.

A Hex leaves the screen while it does nothing: when Hex of Loss switches it off, or when its holder is dead. Rain, Strife and Patience stay after a death, because the game still counts them.

The numbers are what the game applies, which is not always what the item text says. Hex of Pain reads 30% but takes 23% of your health, and Hex of Famine reads 40% but takes 29% of your healing.

It sits under the ally cards. If there is too little room, it moves to their right.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.activehexes.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel | On | Shows the icons and the list |
| Panel Key | F8 | Switches Show Panel during a run |
| Show Effects | On | Off leaves only names and holders, for a shorter list |
| Show Personal Effects | On | Off leaves only the global effects |
| Show Hexes On Other Players | On | Off hides Hexes that only hurt someone else |
| Panel Size | 1 | Bigger or smaller |
| Move Right, Move Down | 0 | Moves it. Use these if it overlaps another mod's panel |

## With Other Mods

Hexes added by other mods show with the game's own description, under Personal Effects.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
