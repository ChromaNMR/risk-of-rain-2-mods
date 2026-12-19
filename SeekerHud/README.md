# SeekerHud

Shows Seeker's petals and R cooldown around the crosshair, so you don't have to look at the corner of the screen. The original UI stays where it is.

**Who needs it:** only you. Seeker comes with the Seekers of the Storm DLC.

## What You See

- A white bar under the crosshair that fills outward from the centre as R recharges.
- A thin yellow bar above it that grows one step per petal.
- The game's own meditation arrows, moved up under the crosshair and made smaller, with the meditation timer under them.

The bars are hidden at 7 petals, and whenever the game hides the crosshair. They stay while sprinting.

## In A Run

**1.** No petals yet, and R is ready, so the white bar is full.

![A full white bar under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/1-no-petals.jpg)

**2.** One petal. R was just used and has 12 seconds left.

![A short yellow bar and a short white bar under the crosshair](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/2-one-petal.jpg)

**3.** Three petals. The white bar has grown outward, with 5 seconds left on R.

![A longer yellow bar and a mostly full white bar](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/3-recharging.jpg)

**4.** Meditating. The arrows are under the crosshair, with the timer under them.

![Five small meditation arrows under the bars](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/4-meditating.jpg)

**5.** Sprinting. The game swaps the round crosshair for a small arrow. Both bars stay on.

![The small sprint arrow in place of the round crosshair, with both bars under it](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/5-sprinting.jpg)

**6.** All seven petals. Both bars turn off, because you no longer need them.

![No bars under the crosshair, and all seven petals lit in the corner](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/SeekerHud/screenshots/6-seven-petals.jpg)

In these screenshots **Petal Bar Height** is set to -55, which puts the yellow bar under the white one. By default it is above. The stats and damage graph on the right come from LookingGlass and [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/), not this mod.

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
