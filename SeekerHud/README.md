# SeekerHud

Puts Seeker's petals, R cooldown and meditation arrows around the crosshair, so you don't have to look away from the fight.

**Who needs it:** only you. Seeker comes with the Seekers of the Storm DLC.

Two bars go under the crosshair: yellow for petals, white for R.

![Seeker's crosshair on a plain background. Before, it has nothing under it. After, it has a yellow bar and a white bar under it](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/7-reticle.png)

**Your choice while sprinting:** the bars hide while you sprint. Turn on **Show While Sprinting** in the settings to keep them on.

## In Combat

You can read both bars without looking away from your target. The game's own lotus and skill icons stay in the corner.

![Before, petals and R's cooldown are only in the bottom right corner. After, they are also two thin bars under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/1-in-combat.jpg)

## Meditating

The game's own arrows and timer move up under the crosshair, at half the size.

![Before, large arrows and a timer near the bottom of the screen. After, the same arrows and timer, smaller, just under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/2-meditating.jpg)

## Reading The Bars

- **Yellow** grows one step per petal.
- **White** fills outward from the centre as R recharges. Full means ready.
- Both turn off at 7 petals.

![Four close-ups of the crosshair: a full white bar, two part-filled bars, both bars under the sprint arrow with Show While Sprinting on, and no bars at 7 petals](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/3-bars.jpg)

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor or `BepInEx/config/chroma.seekerhud.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Petal Bar | On | Shows the yellow bar |
| Show Cooldown Bar | On | Shows the white bar |
| Show While Sprinting | Off | Keeps both bars on while you sprint. Off hides them until you stop |
| Move Meditation Arrows | On | Off leaves the arrows and timer where the game puts them |
| Move Everything Up | 4 | Moves the bars, arrows and timer together. Negative moves them down |

There are also settings for the height and size of each part.

## With Other Mods

ColoredMeditateArrows recolours the arrows this mod moves. The two haven't been tested together.

## Known Bugs

### Split-Screen: Two Players Share One Set Of Bars

In split-screen, Seeker's bars can stay hidden when the other player isn't Seeker. With two Seekers, only one of them has the bars at a time.

- **Cause:** `Plugin.overlay` is static, but each player's HUD has its own `CrosshairManager`, and `AfterUpdateCrosshair` runs for all of them every frame. A player who isn't Seeker hides the shared bars, and a second Seeker moves them to their own crosshair, so whichever HUD updates last wins.
- **Won't fix:** the mod was written for one player per screen. Fixing it means keeping a separate set of bars for each HUD, and clearing each one up when its HUD or crosshair is replaced. That changes the code every player's bars depend on, and I can't confirm it works without a split-screen setup. An uploaded version can't be replaced, so I won't ship that untested for a case nobody has reported.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
