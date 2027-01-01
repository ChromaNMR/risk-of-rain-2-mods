# SeekerHud

Puts Seeker's petals, R cooldown and meditation arrows around the crosshair, so you don't have to look away from the fight.

**Who needs it:** only you. Seeker comes with the Seekers of the Storm DLC.

![Seeker's crosshair on a plain background. Before, it has nothing under it. After, it has a yellow bar and a white bar under it](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/7-reticle.png)

## The Bars

Two bars sit under the crosshair, and the game's own lotus and skill icons stay in the corner.

![Before, petals and R's cooldown are only in the bottom right corner. After, they are also two thin bars under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/1-in-combat.jpg)

- **Yellow** is your petals. It grows one step for each.
- **White** is R. It fills outward from the centre as R recharges, and full means ready.
- Both turn off at 7 petals. They stay on while you sprint, unless you turn on **Hide While Sprinting**.

![Four close-ups of the crosshair: a full white bar, two part-filled bars, both bars under the sprint arrow, and no bars at 7 petals](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/3-bars.jpg)

## Meditating

The game's own arrows and timer move up under the crosshair, at half the size.

![Before, large arrows and a timer near the bottom of the screen. After, the same arrows and timer, smaller, just under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/2-meditating.jpg)

## Settings

You can change these in the game with [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/), under Settings > Mod Options. It's optional. Without it, use your mod manager's config editor or `BepInEx/config/chroma.seekerhud.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Petal Bar | On | Shows the yellow bar |
| Show Cooldown Bar | On | Shows the white bar |
| Hide While Sprinting | Off | Hides both bars while you sprint |
| Move Meditation Arrows | On | Off leaves the arrows and timer where the game puts them |
| Move Everything Up | 4 | Moves the bars, arrows and timer together. Negative moves them down |
| Petal Bar Height, Petal Bar Length, Petal Bar Thickness | -43, 80, 2 | Place and size of the yellow bar |
| Cooldown Bar Height, Cooldown Bar Length, Cooldown Bar Thickness | -48, 90, 4 | Place and size of the white bar |
| Arrow Height, Arrow Size, Timer Height | -95, 0.5, -140 | Place and size of the arrows and timer. Size 1 is the game's own |

## With Other Mods

[ColoredMeditateArrows](https://thunderstore.io/c/riskofrain2/p/SirFrogsAlot/ColoredMeditateArrows/) recolours the arrows this mod moves. The two haven't been tested together.

## Known Bugs

### Split-Screen: Two Players Share One Set Of Bars

**Issue:** In split-screen, Seeker's bars can stay hidden when the other player isn't Seeker. With two Seekers, only one of them has the bars at a time.

**Cause:** `Plugin.overlay` is static, but each player's HUD has its own `CrosshairManager`, and `AfterUpdateCrosshair` runs for all of them every frame. A player who isn't Seeker hides the shared bars, and a second Seeker moves them to their own crosshair, so whichever HUD updates last wins.

**Verdict:** Won't fix.

This mod was written for one player per screen. Fixing it means keeping a separate set of bars for each HUD, and clearing each one up when its HUD or crosshair is replaced. That changes the code every player's bars depend on, for a bug that only happens in split-screen.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
