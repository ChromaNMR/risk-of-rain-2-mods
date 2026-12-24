# SeekerHud

Puts Seeker's petals, R cooldown and meditation arrows around the crosshair, so you don't have to look away from the fight.

**Who needs it:** only you. Seeker comes with the Seekers of the Storm DLC.

## In Combat

Two small bars sit under the crosshair: yellow for petals, white for R. The game's own lotus and skill icons stay in the corner.

![Before, petals and R's cooldown are only in the bottom right corner. After, they are also two thin bars under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/1-in-combat.jpg)

## Meditating

The game's own arrows and timer move up under the crosshair, at half the size.

![Before, large arrows and a timer near the bottom of the screen. After, the same arrows and timer, smaller, just under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/2-meditating.jpg)

## Reading The Bars

- **Yellow** grows one step per petal.
- **White** fills outward from the centre as R recharges. Full means ready.
- Both stay on while you sprint, and turn off at 7 petals.

![Four close-ups of the crosshair: a full white bar, two part-filled bars, both bars under the sprint arrow, and no bars at 7 petals](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/3-bars.jpg)

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor or `BepInEx/config/chroma.seekerhud.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Petal Bar | On | Shows the yellow bar |
| Show Cooldown Bar | On | Shows the white bar |
| Move Meditation Arrows | On | Off leaves the arrows and timer where the game puts them |
| Move Everything Up | 4 | Moves the bars, arrows and timer together. Negative moves them down |

There are also settings for the height and size of each part.

## With Other Mods

ColoredMeditateArrows recolours the arrows this mod moves. The two haven't been tested together.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
