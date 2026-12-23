# PartyDamage

Shows every player's damage live, with a graph, and records what caused each player's biggest single hit.

**Who needs it:** only the host, and only the host sees it. The host's game is the only one that sees every hit.

## What You See

- **Total Damage** for each player, as short numbers. It counts their minions: drones, turrets and other allies.
- **Survivor and minion damage** under that total, for each player whose minions have dealt any.
- **A live graph** of the damage each player and their minions dealt over the last 5 minutes. Every line starts at zero on the left, so its height on the right is that player's damage in that time. Each line ends in the player's survivor icon, and its colour matches their name. Run time is along the bottom, and dashed lines mark the start of a stage. When the run timer is stopped, the graph still moves while anyone is fighting.

**Best with [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/):** the totals and the graph go inside its stats panel, under your own stats and DPS. Without it, they have a panel of their own.

Survivor and minion damage are the game's own numbers, called Damage Dealt and Minion Damage Dealt there. Biggest hits count minions, which the game's Most Damage Dealt does not.

## Reports

These are written to `BepInEx/PartyDamage` by themselves:

- **last-report.txt**, when a run ends: every player's total, its survivor and minion parts, their biggest hit, what caused it, and the hits just before it.
- **graphs**, at every stage and when a run ends: a web page showing total damage over the whole run, and a .csv beside it.
- **top-hits.json** and **top-hits.csv**: the 100 biggest hits from all your runs, each with its cause.

Set **Report Key** to print the report to your chat during a run, and **Open Graph Key** to open the graph in your browser.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.partydamage.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Show Panel | On | Shows the damage section |
| Panel Style | Classic | Classic is text with the graph under it. Short is icons and bars: it takes less space, and leaves out the graph, survivor and minion damage, and biggest hits |
| Show Survivor And Minion Damage | On | Splits each total into survivor and minion damage, on a line under it |
| Show Most Damage Dealt | Off | Adds each player's biggest hit and its cause |
| Show Live Graph | On | Shows the graph |
| Live Graph Minutes | 5 | How far back the graph goes, from 1 to 20 |
| Panel Key | F7 | Shows or hides the panel during a run |
| Panel X, Panel Y, Text Size | 430, 200, 22 | Place and size of the panel, without LookingGlass |
| Report Key | Not set | Prints the report to your chat |
| Chain Window Seconds | 1 | How many seconds of hits before the biggest one are kept |
| Open Graph Key | Not set | Opens the graph in your browser |
| Sample Seconds | 5 | How often the graph takes a reading |
| Export Top Hits | On | Keeps the top hits files |
| Top Hits Kept | 100 | How many hits those files hold |

## With Other Mods

- **RainCheck:** each save carries every player's biggest hit and the graph, and loading brings them back.
- **LookingGlass:** if an update changes its panel, PartyDamage goes back to its own.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
