# RainCheck

Save a Risk of Rain 2 run and pick it up later, solo or multiplayer. Every save is kept, and the end screen shows the whole run, not only the last session.

**Who needs it:** only the host.

**This is an early version.**

![Opening the saves screen from the lobby, looking through a few runs, and loading an earlier save of one](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/1-load-a-save.webp)

The runs in these pictures are made up to show what the mod can do.

## Back Up Your Profile

Before use, I recommend backing up your profile as a precaution, as this mod can write data to it.

With the game closed, copy this folder to a backup location:

```
<Steam folder>\userdata\<Steam ID>\632360\remote\UserProfiles
```

## Quick Start

1. During a run, open the pause menu and press **Save**. The run is also saved by itself at the start of every stage.
2. Later, open a lobby and click the RainCheck strip under Ready. Pick a run and press **Load** on the save you want.
3. Start the run. You are at the start of the saved stage, with everything you had.

## In The Lobby

A strip under the green box below Ready (the one showing who is ready) says what starting the run will do. Only the host sees it.

- Grey **New Run:** it starts from scratch.
- Orange **Loading Save:** it loads the save you picked.
- Orange **Continuing Last Run:** Auto Resume carries on your last run.

![The strip under Ready: grey New Run, and orange Loading Save with the stage and run time](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/3-lobby-strip.jpg)

Click the strip to open the saves screen. Back returns to the lobby.

## With Another Save Mod

Each mod keeps its own saves. Whichever mod's save you load is the one that loads, and RainCheck can save the run either way.

- **ProperSave:** its Load button starts the run with its save. If you had picked a RainCheck save, that is skipped and chat says so.
- **CheepSave:** if you pick a save in both, CheepSave's loads. The lobby strip says **CheepSave Will Load**. Clear it in CheepSave to use RainCheck's.
- **Auto Resume** steps aside, so a run starts fresh unless you pick a save. Turn on **Prefer RainCheck** in RainCheck's settings to keep Auto Resume working.

If an update to the other mod means RainCheck can't tell what it is doing, RainCheck's saving, loading and Checkpoint & End turn off, and the lobby strip says **RainCheck Saving Off**. Your RainCheck saves are kept.

## Pause Menu

The host gets these buttons:

- **Save** (during a run, under Resume) saves it. Every save is kept as a new file.
- **Load** (in the lobby, under Resume) opens the saves screen. Start the run to continue the save you pick.
- **RainCheck** (under Settings) opens RainCheck's settings. During a run it also has End After Stage.

## Saves Screen

Click the RainCheck strip under Ready in the lobby, or **Load** in the pause menu. It has three tabs: **Runs**, **Archive** and **Settings**. Runs and Archive show solo or multiplayer saves, whichever the lobby is.

![The Runs tab, with runs of one to four players on the left and the chosen run on the right](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/2-saves-screen.jpg)

- **Left:** your saved runs, last played first. Each shows its survivors, stage, run time, when you last played it and how it ended.
- **Right:** what is in the chosen run. Each player's survivor, items, allies and damage, the stage, difficulty and loop, and every save in the run. Click a save to see what it held, or press **Load** next to it.
- **Quick load:** double-click a run to load its newest save. On a controller, press the button on it twice.

Each run says where it stands:

- **In Progress:** no ending yet, including a run you quit or ended with Checkpoint & End.
- **The game's own ending**, such as "Victory!", "Defeat!" or "Fate Unknown..". Runs from before 0.10.0 get theirs from the game's run history, which only goes back about 30 runs.
- **Abandoned:** you pressed **Mark Abandoned** because you won't finish it. Auto Resume leaves it alone, and its saves are kept. **Mark In Progress** undoes it.

Loading a save of a finished or abandoned run puts it back in progress once you start.

**Loads Next** marks the run that will load when you start. **Clear** on the picked save undoes the pick.

**New Run** returns to the lobby with the next run set to start from scratch, and clears a save you picked. It lasts for one run: Auto Resume stays on and works again once that run has started. To undo it before starting, pick a save. The old run's saves are kept.

Four buttons sit over the survivors, and act on the whole run:

- **Edit** does nothing yet.
- **Archive** or **Restore**: see below.
- **Mark Abandoned** or **Mark In Progress**: see above.
- **Delete** removes the run and all its saves from your disk. It asks first: press again to go ahead. This can't be undone, so use Archive if you might want it back.

Runs with more than four players, which needs another mod, show up to eight of them.

### Archive

The archive keeps runs off the Runs tab without deleting them. Auto Resume can't pick an archived run.

![Archiving every finished run, then restoring one from the Archive tab](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/4-archive.webp)

- **Archive** puts away the run you are looking at.
- **Archive Finished** puts away every run that has ended or been abandoned, except one you picked to load.
- **Archive All** puts away everything on the tab. This one and Archive Finished ask first: press again to go ahead.
- **Undo Archive** brings back what you just archived. It is there until you close the screen.
- **Restore**, on the Archive tab, puts a run back among your runs so you can load it.

## Autosave And Other Options

With **Autosave** on, the run is saved at the start of every stage. Each run keeps one autosave, which every new stage replaces, and it shows as "Autosave" on the saves screen.

With **Keep Every Stage** on as well, each stage's autosave is kept as its own file instead, so you can go back to any earlier stage. The folder grows by one file per stage, usually under 100 KB each and up to about 1 MB late in a long run. They sit inside their run on the saves screen, so they don't crowd out other runs. It is off by default.

With **Auto Resume** on (it is off by default), starting a run loads the last run's newest save if that run did not end in a defeat or an ending and you did not abandon it. A run you quit, or ended with Checkpoint & End, carries on. After a defeat or an ending, or if the last run never reached a save, the next run starts fresh. A save you pick is used instead. Use New Run to skip it once, or turn Auto Resume off to always start fresh.

Gaps split the pause menu into three groups: Resume and Save, the game's own menus, and the two Quit buttons.

With **Pause On Escape** on (it is off by default), opening the pause menu in a multiplayer run pauses the game for everyone, as in single player, and closing it resumes. It needs the lobby's Allow Multiplayer Pause.

In a multiplayer run the game's Pause button follows the game's state: **Pause** while it runs, **Unpause** while it is paused, whoever paused it. Resume is always green and closes the menu.

With **Mark All Seen** on (it is off by default), every NEW tag on your profile is cleared and kept clear: logbook, characters, skills, skins and artifacts. It checks on the title screen, when the pause menu opens, when you unlock something and at the end of a run. Turning it off stops the clearing, but tags already cleared don't come back.

## Data From Other Mods

Saves can carry other mods' data. PartyDamage uses this to keep each player's best hit, its cause and the damage graph across a save and load. Loading any save brings back the data from that save. Without such a mod nothing changes.

## Commands

Open the console with **Ctrl + Alt + `**.

- `rc_save`: during a run, save it. Every save is kept as a new file.
- `rc_list`: in a lobby, list the saves for that kind of lobby (solo or multiplayer), newest first.
- `rc_load` or `rc_load 2`: in the lobby, pick a save (1 is the newest). Then start the run.
- `rc_cancel`: undo the pick. Auto Resume may still continue the last run; chat says which will happen.

## Checkpoint & End

Ends a session with the end screen instead of quitting. Both keys are for the host during a classic or Eclipse run.

![End Now: the run is saved, counts down from 5, everyone vanishes and the Fate Unknown end screen shows](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/6-checkpoint-and-end.webp)

- **F4 (End):** with the safety on, turns End After Stage on or off. With the safety off, starts End Now.
- **F1 (Safety):** turns the safety off or on. It is on at the start of every run, and turning it back on cancels an End Now countdown.

While End After Stage is on, the host sees an orange **RC** square left of the HP bar, as tall as the "Lv:" row and the bar together. While the safety is off, a red **SAFE OFF** box shows in the same place. With both on they sit side by side.

![The orange RC square, and the red SAFE OFF box, left of the health bar](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/7-status-boxes.jpg)

### End After Stage (F4, safety on)

Press F4, use RainCheck in the pause menu, or type `raincheck` in chat to turn it on or off for this run. Chat tells everyone who did it. Any player can type it, in any case, unless Teammates Can Toggle is off. After each change, typing it does nothing for 5 seconds, so two players typing it together don't cancel each other out.

The host's input always wins. The host is never held up by the 5 seconds or the locks:

- **Host Lock:** once the host turns it on or off, teammates can't change it until the next stage.
- **Exit Lock:** once a teleporter or portal exit starts, teammates can't change it. The host can still press F4 while gold turns into experience.

A teammate who is locked out gets a chat reply saying why.

When someone next uses the teleporter or a portal:

1. Gold turns into experience as normal.
2. Instead of the teleporter's exit and the new stage loading, the run is saved at that stage's start and the save is checked.
3. Everyone glows, then vanishes together with the obelisk's effect, and sees the "Fate Unknown.." end screen. Loading the save starts on the new stage.

If the save fails its check, the new stage loads straight away and the run carries on. The Colossus portal plays its own exit instead, with no obelisk effect. Winning or losing while it is on ends the run as usual.

### End Now (F4, safety off)

1. The run is saved, and the file is read back and checked. If anything is wrong, the run carries on and the host sees why.
2. Everyone gets a chat warning, and 5 seconds later the characters and their allies glow like a teleporter exit, then all vanish at once with the obelisk's effect. Cameras stay where they are, including for anyone already dead. Pressing F4 again in those 5 seconds cancels. The save is kept.
3. Everyone sees the "Fate Unknown.." end screen with the whole run's stats.

The run records no win or loss. No coins, unlocks or run history entry come from it, so the save is its only record. Kills in the final 5 seconds are not in the save. Other mods that wait for a run to end will not see this one end.

## What A Save Holds

- The run: stage, stages cleared, loops, seed, rules and artifacts, run timer, team level,
  one-off progress flags and the random number generators.
- Each player: survivor, items (including temporary, channeled and rented ones), equipment in every slot,
  gold, void coins, Infusion and Prayer Beads bonuses, key item, bought drones and turrets with their items,
  and end-of-run stats.

Loading replays the saved stage from its start, generated the same as before. Players are matched by
account; anyone new takes over a saved character nobody has claimed.

Restored stats reach each player before the game starts counting their lifetime totals, so the end
screen shows the whole run and nobody's profile counts the same kills twice.

## Settings

![The Settings tab, with what each setting does](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/5-settings.jpg)

All but the two keys are on RainCheck's Settings tab. Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.raincheck.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Autosave | On | Saves at the start of every stage, one file per run |
| Keep Every Stage | Off | Keeps every stage's autosave as its own file |
| Auto Resume | Off | A new run continues your last unfinished run |
| Prefer RainCheck | Off | Only with another save mod installed. Keeps Auto Resume working beside it |
| Save Items At Stage Start | Off | A save keeps what you had when the stage began, so you can't loot the stage twice |
| Safety Key | F1 | Turns the safety off or on |
| End Key | F4 | End After Stage, or End Now with the safety off |
| Teammates Can Toggle | On | Any player can type `raincheck` to turn End After Stage on or off |
| Host Lock, Exit Lock | On | The two locks above |
| Pause On Escape | Off | Opening the pause menu pauses a multiplayer run for everyone |
| Mark All Seen | Off | Clears every NEW tag on your profile, for good |

## Files

`BepInEx/RainCheck/Saves/Solo/` and `.../Multiplayer/`, one `.xml` per save, named
`<run id>_<date-time>.xml`. A run's autosave is `<run id>_autosave.xml`.

Archived saves go to `BepInEx/RainCheck/Archive/Solo/` and `.../Multiplayer/`, one dated folder each time you archive.

`BepInEx/RainCheck/Endings.txt` holds how each run ended and which you abandoned. Deleting it only loses what the saves screen says about them.

## Not Supported Yet

Simulacrum and Prismatic Trials. Artifacts that change survivors or allies (Metamorphosis, Devotion)
are saved as rules but their extra state is not.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
