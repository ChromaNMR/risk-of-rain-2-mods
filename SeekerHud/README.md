# SeekerHud

Shows Seeker's petals and R cooldown around the crosshair, so you don't have to look at the corner of the screen. The original UI stays where it is.

**Who needs it:** only you. Seeker comes with the Seekers of the Storm DLC.

## What You See

- A white bar under the crosshair that fills outward from the centre as R recharges.
- A thin yellow bar above it that grows one step per petal.
- The game's own meditation arrows, moved up under the crosshair and made smaller, with the meditation timer under them.

The bars are hidden at 7 petals, and whenever the game hides the crosshair. They stay while sprinting.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.seekerhud.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Petal Bar | On | Shows the yellow bar |
| Show Cooldown Bar | On | Shows the white bar |
| Move Meditation Arrows | On | Off leaves the arrows where the game puts them |
| Move Everything Up | 4 | Moves the whole group at once |
| Bar, arrow and timer heights, lengths and sizes |  | Fine tuning for each part |

## With Other Mods

ColoredMeditateArrows recolours the same arrows this mod moves. The two change different things, but haven't been tested together.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
