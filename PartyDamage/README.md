# PartyDamage

Shows every player's damage live, what most of yours came from, and a graph of the last few minutes. It also records what caused each player's biggest hit.

**Who needs it:** the host. Only the host's game knows what made each hit, so only the host sees it.

![A Loader playing with two teammates on five stages in turn, with PartyDamage's panel on the right under the objective](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/1-panel.webp)

## In A Run

- **Total Damage:** each player's total, their share of the team's damage and a bar. Drones, turrets and other allies count towards their owner. When players share a survivor, a small diamond in each player's colour tells their icons apart.
- **Damage Per Minute:** a live graph of the last 5 minutes. A line's height is what that player dealt in the minute before, so it rises in a fight and falls after it. Dashed lines mark the start of a stage.

The panel sits on the right, under the objective. With [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/) it goes inside that mod's stats panel, under your own stats. When it would reach your skill icons, stats hide and the graph shrinks until it fits. **F7** shows or hides the whole panel.

### On The Scoreboard

Hold Tab for the rest. The mouse works on all of it.

![Tab opens the scoreboard for three players with the damage graph under it. The mouse changes the graph from 5 to 10 minutes, presses a player to see their sources, then opens and closes the list of stat priorities](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/7-tab.avif)

- **The graph** opens under the scoreboard, as wide as the scoreboard. Press **1m**, **5m**, **10m** or **20m** for how many minutes it covers.
- **Your Top Sources:** what dealt most of your damage: a skill, an item, equipment, a minion, or damage over time like Bleed. Press another player to see theirs.
- **Titles:** press one to fold that part away until you close the game. A folded graph is gone during play too.

### Stat Priority

With LookingGlass, you choose which of its stats hide first when space runs short. Hold Tab and press **Priority** beside **Stats**, then set each one:

- **Pin** never hides.
- **3** hides first, then **2**, then **1**.

The stats keep their order, and come back when there is room.

### Panel Styles

**Bars And Your Sources** is the default, and shows your top sources while you hold Tab. **Short** is only the players, in the least space. **Classic** is text with the graph under it, and can split each total into survivor and minion damage.

![The three styles side by side: bars with a graph, bars only, and text with a graph](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/2-styles.jpg)

### Colour Blind Mode

Gives each player a colour made for Protanopia, Deuteranopia, Tritanopia or Achromatopsia, in the panel and the graphs. It also puts their portrait beside their line on the live graph.

![The panel in each of the four modes, side by side, with a portrait at the end of every graph line](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/3-colour-blind.jpg)

![Tab held open while the graph and the panel change through the four modes, with the current one named along the top](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/3-colour-blind.webp)

## At The End Of A Run

The end screen gets a **Damage** tab beside **Stats**. It opens on the game's own Stats, and Damage is one press away.

![A run ending in the Bazaar Between Time: the end screen opens on Stats, then the Damage tab shows each player's sources, and the cursor moves along the run's graph and zooms in](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/6-end-of-run.webp)

The run in this clip is ended with [RainCheck](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/RainCheck/)'s End After Stage.

- **Graph:** scroll to zoom, drag to move, or press a stage to see only that one. Point at it for everyone's total at that moment.
- **Players:** press one, or use the arrows, to see what their damage came from, their biggest hit and what hit just before it.

## Reports

These are written to `BepInEx/PartyDamage`:

- **graphs**, at every stage and when a run ends: a web page with the whole run's damage, and a .csv beside it. Set **Open Graph Key** to open it during a run.
- **last-report.txt**, when a run ends: every player's total, everything it came from, their biggest hit and the hits just before it. Set **Report Key** to print it to chat during a run.
- **top-hits.json** and **top-hits.csv**: the biggest hits from all your runs, each with its cause.

![The web page for a 90-minute run: three players' total damage by run time, with a dashed line at each stage](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/4-graph.jpg)

Totals are the game's own Damage Dealt and Minion Damage Dealt, added together. Biggest hits count minions, which the game's Most Damage Dealt does not.

## With Other Mods

- **LookingGlass:** if an update changes its panel, PartyDamage goes back to its own.
- **RainCheck:** each save carries every player's sources, biggest hit and graph, and loading brings them back. Saves from before 1.2.0 have no sources, so those count from the load, and the Damage tab lists the rest as Not Recorded. The tab is there after Checkpoint & End too.

## Settings

You can change these in the game with [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/), under Settings > Mod Options. It's optional. Without it, use your mod manager's config editor or `BepInEx/config/chroma.partydamage.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel, Panel Key | On, F7 | Shows or hides the panel |
| Panel Style | Bars And Your Sources | Or Short, or Classic |
| Colour Blind Mode | Off | Only your screen changes. Portraits make the live graph a little narrower |
| Show Survivor And Minion Damage | On | Classic only. A line under each player who has minion damage |
| Show Most Damage Dealt | Off | Classic only. Each player's biggest hit and its cause |
| Show Live Graph | On | Every style but Short |
| Show Top Sources During Play | Off | On lists your sources all the time, which takes the room of about four stats |
| Live Graph Minutes | 5 | 1 to 20. Fewer shows recent fights in more detail. The buttons on Tab change it too |
| Hide Crosshair On Tab | On | Off keeps the crosshair over the scoreboard and the graph |
| Hide Stats To Make Room | On | With LookingGlass. Off always shows every stat, and the panel gives up its graph, sources and players instead |
| Pinned Stats, Priority 1 Stats, Priority 2 Stats | A list each | What the Priority button sets, for changing in the config file. A stat in none of them is a 3 |
| Panel Under Objective | On | Off lets you place the panel yourself, without LookingGlass |
| Panel X, Panel Y, Text Size | 1536, 375, 14 | Place and size when Panel Under Objective is off |
| End Screen Tabs | Stats First | Or Damage First, which opens on the Damage tab, or Off |
| Report Key, Open Graph Key | Not set | Print the report to chat, and open the graph in your browser |
| Chain Window Seconds | 1 | How many seconds of hits before the biggest one are kept |
| Sample Seconds | 5 | How often the graphs take a reading. Lower is finer, bigger files |
| Export Top Hits, Top Hits Kept | On, 100 | Keeps the top-hits files, and how many hits they hold |

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
