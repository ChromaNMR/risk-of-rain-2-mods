# Changelog

## 1.4.1

- Fixed a bug where the white outline on the end screen's Damage tab sat up and to the left of the row or button it was on.
- Fixed a bug where that outline stayed on the last row your mouse crossed, which made it look picked.
- Every line on the end screen's graph is now the same thickness. The picked player's was thicker.

## 1.4.0

- **Hold Tab for more.** While the scoreboard is open, the live graph opens under it at the scoreboard's full width, with buttons for the last 1, 5, 10 or 20 minutes.
- The live graph now shows **Damage Per Minute**: each line rises in a fight and falls after it. Before, it showed the damage added up over the time on the graph.
- Press a player on Tab to see what their damage came from. The list is as long as there is room for, with their biggest hit under it.
- With LookingGlass, its stats now make room for the damage panel. Each stat is Pin, 1, 2 or 3: when space runs short, 3 hides first, then 2, then 1, and Pin never does. To set them, hold Tab and press **Priority** beside Stats. Turn off Hide Stats To Make Room to always see every stat.
- Your Top Sources is now only there while the scoreboard is open. Show Top Sources During Play brings it back to the rest of the run.
- Press a title on Tab to fold that part away, and again to open it.
- The crosshair fades out while the scoreboard is open, so it doesn't cover the graph. Turn off Hide Crosshair On Tab to keep it.
- The panel reacts as soon as objectives are added or finished, and its parts fade in and out where they are.
- Fixed a bug where the times under the live graph ran into each other late in a long run.

## 1.3.4

- Fixed a bug where one error in the panel inside LookingGlass kept it off until you restarted the game. It now comes back in the next run, or when you press Panel Key.
- Fixed a bug where one error in the end screen's Damage tab kept the tab off until you restarted the game. It now comes back in the next run.
- Fixed a bug where a skill's name could carry over from an earlier run, so damage was counted under a skill nobody was using.
- Fixed a bug where one damaged entry in a RainCheck save could turn the panel off for the run.
- Fixed a bug where some player names, such as one with `&lt;` in it, showed wrongly on the graph's web page.
- Fixed a bug where a player name starting with `=`, `+`, `-` or `@` could run as a formula when a .csv file was opened in a spreadsheet. It now has an apostrophe before it.

## 1.3.3

- After a RainCheck load, a player who changed their name keeps their graph line and damage sources. So does a character someone else takes over. This needs RainCheck 1.0.2 or later.
- A player who misses a session no longer loses their biggest hit from the save.
- War Bonds now has its own name and icon in the damage sources and in Biggest Hit. It used to count as Other.

## 1.3.2

- Panel Key, Report Key and Open Graph Key now work while you hold another key, such as when you are moving.
- They no longer do anything while you type in chat.
- An error in the panel no longer turns Show Panel off in your settings. The panel comes back in the next run, or when you press Panel Key.

## 1.3.1

- The end screen opens on the game's own Stats, with Damage one press away. If you already started the game with 1.3.0, it still opens on Damage: set End Screen Tabs to Stats First to change it.

## 1.3.0

- The screen at the end of a run has a new Damage tab beside Stats, for the host. It shows every player's total and share, and a graph of the whole run.
- Scroll to zoom the graph, drag to move it, or press a stage to see only that stage. Point at it for everyone's total at that moment.
- Press a player to see everything their damage came from, their biggest hit and what hit just before it.
- It works with a controller, and with RainCheck's Checkpoint & End.
- New End Screen Tabs setting: open on Damage, open on Stats, or turn the tab off.
- Fixed the graph leaving out the last few seconds of a run ended with RainCheck's Checkpoint & End.

## 1.2.1

- The live graph now has a heading, such as Last 5 Minutes. The players can be in a different order there from Total Damage, which covers the whole run, and nothing said why. The number follows Live Graph Minutes. When there isn't room for it, such as under LookingGlass's stats, only the graph shows.
- A faint line under each heading in Bars And Your Sources and Short.
- Fixed Classic's graph sometimes staying above the panel after changing to Bars And Your Sources.

## 1.2.0

- The panel has a new look, called Bars And Your Sources. It shows each player's icon, total, share of the team's damage and a bar, then the three things that dealt most of your own damage, then the graph.
- When players share a survivor, a small diamond in each player's colour tells their icons apart.
- The live graph has no icons now, outside Colour Blind Mode, because they covered the newest damage. Each line's colour matches the player's bar or name, and a line on the right marks the present moment.
- New Panel Style setting. Short is only the players, in the least space. Classic is the panel as it was before.
- Without LookingGlass, the panel now sits on the right under the objective, and follows the game's HUD. Turn off Panel Under Objective to place it yourself. If you had already moved it, it stays where you put it.
- The report lists everything each player's damage came from: skills, items, equipment, minions and damage over time.
- New Colour Blind Mode setting, with player colours made for Protanopia, Deuteranopia, Tritanopia and Achromatopsia. It also puts each player's portrait beside their line on the live graph.
- New player colours that are easier to tell apart. K, M and B are now grey, because they used to share the players' colours.
- Fixed a player who disconnects, and everyone in the report when a run closes, being called PlayerMaster(Clone). It also split their graph line in two.
- Fixed the graphs stopping while the run timer is stopped, such as in the Void Fields. They now carry on whenever anyone is fighting, and end on the run's final totals.
- Each graph's .csv has a new Timer Stopped column, for the seconds of fighting while the timer was stopped.
- Fixed the graphs leaving out the first few seconds of damage from a player who joins during a run.
- Fixed two players with the same name swapping graph lines, and a third one being left out.

## 1.1.0

- Total Damage now counts minions: drones, turrets and other allies. It used to leave them out.
- Under each total, a line shows how much the survivor dealt and how much their minions dealt. Turn it off with Show Survivor And Minion Damage.
- The graphs, the report and each player's share of the damage count minions too.
- The live graph shows run time along the bottom. The "Damage, Last" heading is gone.
- Each line on the live graph ends in that player's survivor icon. When icons overlap, the one with the most damage is on top.
- Fixed Most Damage Dealt showing a minion's hit as the cause beside the number for a smaller hit by the survivor.
- Saves made with RainCheck on 1.0.0 still load with their graph.

## 1.0.0

- First public release.
