# PartyDamage

Shows every player's damage live, what most of yours came from, and a graph of the last few minutes. It also records what caused each player's biggest hit.

**Who needs it:** only the host, and only the host sees it. The host's game is the only one that knows what made each hit.

![A run on Stage 9 with three players, and PartyDamage's panel on the right under the objective](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/1-panel.jpg)

The totals and graphs in these pictures are from real runs, with the players' names changed. The top sources are from a later fight in the same run.

## In A Run

- **Total Damage:** each player's total, their share of the team's damage and a bar. Drones, turrets and other allies count towards their owner. When players share a survivor, a small diamond in each player's colour tells their icons apart.
- **Your Top Sources:** the three things that dealt most of your own damage. A source is a skill, an item, an equipment, a minion or a damage over time like Bleed.
- **Live graph:** the damage each player dealt over the last 5 minutes. Every line starts at zero on the left, so its height on the right is that player's damage in that time. Dashed lines mark the start of a stage.

The panel sits on the right, under the objective. With [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/) it goes inside that mod's stats panel, under your own stats. When it would reach your skill icons, it lists fewer sources and shrinks or hides the graph. **F7** shows or hides the whole panel.

![The same run with LookingGlass, with PartyDamage's section under the Stats list](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/2-lookingglass.jpg)

### Panel Styles

**Bars And Your Sources** is the default. **Short** is only the players, in the least space. **Classic** is text with the graph under it, and can split each total into survivor and minion damage.

![The three styles side by side: bars with sources and a graph, bars only, and text with a graph](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/3-styles.jpg)

### Colour Blind Mode

Gives the players colours made for Protanopia, Deuteranopia, Tritanopia or Achromatopsia, in the panel and the graphs. It also puts each player's portrait beside their line on the live graph.

![The panel in each of the four modes, with a portrait at the end of every graph line](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/4-colour-blind.jpg)

## Reports

These are written to `BepInEx/PartyDamage` by themselves:

- **graphs**, at every stage and when a run ends: a web page with the whole run's damage, and a .csv beside it. Set **Open Graph Key** to open it during a run.
- **last-report.txt**, when a run ends: every player's total, everything it came from, their biggest hit and the hits just before it. Set **Report Key** to print it to your chat during a run.
- **top-hits.json** and **top-hits.csv**: the biggest hits from all your runs, each with its cause.

![The web page for a 90-minute run: three players' total damage by run time, with a dashed line at each stage](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/PartyDamage/screenshots/5-graph.jpg)

Totals are the game's own Damage Dealt and Minion Damage Dealt, added together. Biggest hits count minions, which the game's Most Damage Dealt does not.

## With Other Mods

- **LookingGlass:** if an update changes its panel, PartyDamage goes back to its own.
- **RainCheck:** each save carries every player's sources, biggest hit and graph, and loading brings them back. Saves from before 1.2.0 have no sources, so those count from the load.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.partydamage.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel, Panel Key | On, F7 | Shows or hides the panel |
| Panel Style | Bars And Your Sources | Or Short, or Classic |
| Colour Blind Mode | Off | Only your screen changes. The portraits make the live graph a little narrower |
| Show Survivor And Minion Damage | On | Classic only. Adds a line under each player who has minion damage |
| Show Most Damage Dealt | Off | Classic only. Adds each player's biggest hit and its cause |
| Show Live Graph | On | In every style but Short |
| Live Graph Minutes | 5 | From 1 to 20. Fewer shows recent fights in more detail |
| Panel Under Objective | On | Off lets you place the panel yourself, without LookingGlass |
| Panel X, Panel Y, Text Size | 1536, 375, 14 | Its place and size when Panel Under Objective is off |
| Report Key, Open Graph Key | Not set | Print the report to your chat, and open the graph in your browser |
| Chain Window Seconds | 1 | How many seconds of hits before the biggest one are kept |
| Sample Seconds | 5 | How often the graphs take a reading. Lower is finer and makes bigger files |
| Export Top Hits, Top Hits Kept | On, 100 | Keeps the top hits files, and how many hits they hold |

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
