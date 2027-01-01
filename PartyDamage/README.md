# PartyDamage

See every player's damage live, what most of yours came from, and a graph of the last few minutes. When the run ends, a Damage tab shows the whole run and each player's biggest hit.

**Who needs it:** the host. Only the host's game knows what made each hit, so only the host sees the panel and the Damage tab, even if friends have PartyDamage too.

**Planned feature:** sharing the panel and the Damage tab with friends who also have PartyDamage.

**Recommended:** [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/). PartyDamage works without it, but together your own stats and everyone's damage share one panel. This clip has both installed.

![Tab opens the scoreboard for three players with the damage graph under it. The mouse changes the graph from 5 to 10 minutes, presses a player to see their sources, then opens and closes the list of stat priorities](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/7-tab.avif)

## In A Run

The panel sits on the right, under the objective, and **F7** shows or hides it. With [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/) it goes inside that mod's stats panel, under your own stats.

![A fight in Treeborn Colony, with the panel on the right under the objective: each player's total damage, share and bar, then the live graph](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/10-in-a-run.jpg)

- **Total Damage:** each player's total, their share of the team's damage and a bar. Drones, turrets and other allies count towards their owner.
- **Damage Per Minute:** a live graph of the last 5 minutes. It rises in a fight and falls after it. Dashed lines mark the start of a stage. If the colours are hard to tell apart, turn on **Colour Blind Mode**.

## On The Scoreboard

Hold Tab for the rest. The mouse works on all of it.

![The scoreboard with the graph under it, set to 10 minutes. Player 3 is pressed, so the panel on the right lists Player 3's sources](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/11-scoreboard.jpg)

- **The graph** opens under the scoreboard, just as wide. Press **1m**, **5m**, **10m** or **20m** for how many minutes it covers.
- **Your Top Sources** are what dealt most of your damage: a skill, an item, equipment, a minion, or damage over time like Bleed. Press another player to see theirs.
- **Press a title** to fold that part away until you close the game. A folded graph is gone during play too.

## At The End Of A Run

The end screen gets a **Damage** tab beside the game's own **Stats**.

![A run ending in the Bazaar Between Time: the end screen opens on Stats, then the Damage tab shows each player's sources, and the cursor moves along the run's graph and zooms in](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/6-end-of-run.webp)

- **Graph:** scroll to zoom, drag to move, or press a stage to see only that one. Point at it for everyone's total at that moment.
- **Players:** press one, or use the arrows, to see what their damage came from, their biggest hit and what hit just before it.

The run in this clip is ended with [RainCheck](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/RainCheck/)'s End After Stage.

## Customization

### Colour Blind Mode

Gives each player a colour made for Protanopia, Deuteranopia, Tritanopia or Achromatopsia, in the panel and the graphs. It also puts their portrait beside their line on the live graph.

![The panel in each of the four modes, side by side, with a portrait at the end of every graph line](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/3-colour-blind.jpg)

### Panel Styles

**Bars And Your Sources** is the default. **Short** is only the players, in the least space. **Classic** is text with the graph under it, and can split each total into survivor and minion damage.

![The three styles side by side: bars with a graph, bars only, and text with a graph](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/2-styles.jpg)

### Stat Priority

With [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/), stats hide when the panel runs short of space, and come back when there is room. To choose which go first, hold Tab and press **Priority** beside **Stats**. **3** hides first, then **2**, then **1**. **Pin** never hides.

![Left, the stats with the Priority button beside them. Right, after pressing it: every stat with Pin, 1, 2 and 3 to choose from](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/12-stat-priority.jpg)

## Reports

These are written to `BepInEx/PartyDamage`:

- **graphs:** a web page of the whole run's damage, with a .csv beside it, at every stage and when a run ends.
- **last-report.txt:** every player's total, everything it came from and their biggest hit, when a run ends.
- **top-hits.json** and **top-hits.csv:** the biggest hits from all your runs, each with its cause.

![The web page for a 90-minute run: three players' total damage by run time, with a dashed line at each stage](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/4-graph.jpg)

Totals are the game's own Damage Dealt and Minion Damage Dealt, added together. Biggest hits count minions, which the game's Most Damage Dealt does not.

## With Other Mods

- **[LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/):** if an update changes its panel, PartyDamage goes back to its own.
- **[RainCheck](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/RainCheck/):** each save carries every player's sources, biggest hit and graph, and loading brings them back. Saves from before PartyDamage 1.2.0 have no sources, so the Damage tab lists that part as Not Recorded.

## Settings

You can change these in the game with [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/), under Settings > Mod Options. It's optional. Without it, use your mod manager's config editor or `BepInEx/config/chroma.partydamage.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel, Panel Key | On, F7 | Shows or hides the panel |
| Panel Style | Bars And Your Sources | Or Short, or Classic |
| Colour Blind Mode | Off | Only your screen changes |
| Show Survivor And Minion Damage | On | Classic only. A line under each player who has minion damage |
| Show Most Damage Dealt | Off | Classic only. Each player's biggest hit and its cause |
| Show Live Graph | On | Every style but Short |
| Show Top Sources During Play | Off | Lists your sources all the time. Takes the room of about four stats |
| Live Graph Minutes | 5 | 1 to 20. The buttons on Tab change it too |
| Hide Crosshair On Tab | On | Off keeps the crosshair over the scoreboard and the graph |
| Hide Stats To Make Room | On | With [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/). Off always shows every stat, and the panel gives up its own parts instead |
| Pinned Stats, Priority 1 Stats, Priority 2 Stats | A list each | What the Priority button sets |
| Panel Under Objective | On | Off lets you place the panel yourself, without [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/) |
| Panel X, Panel Y, Text Size | 1536, 375, 14 | Place and size when Panel Under Objective is off |
| End Screen Tabs | Stats First | Damage First opens on the Damage tab. Off removes it |
| Report Key | Not set | Prints the report to chat during a run |
| Open Graph Key | Not set | Opens the graph in your browser during a run |
| Chain Window Seconds | 1 | How many seconds of hits before the biggest one are kept |
| Sample Seconds | 5 | How often the graphs take a reading. Lower is finer, with bigger files |
| Export Top Hits, Top Hits Kept | On, 100 | Keeps the top-hits files, and how many hits they hold |

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
