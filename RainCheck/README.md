# RainCheck

RainCheck adds saving to Risk of Rain 2, solo or multiplayer. Every save stays, so you can go back to any of them. Stats are kept across sessions, so the end screen shows the whole run, not just the session you played. It also sets up your lobby faster, with one button to invite the friends you always play with.

**Who needs it:** only the host. A friend who has it too gets **Quit** and the warning before leaving in their own lobby screen.

![A three-player lobby: opening the saves screen, looking through a few runs, and loading one that is in progress, which changes everyone to the survivors they had](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/1-load-a-save.webp)

## Back Up Your Profile

RainCheck changes how a loaded run's stats reach your player profile, and Mark All Seen clears the NEW tags on it. Back up the profile before you first use the mod. With the game closed, copy this folder somewhere safe:

```
<Steam folder>\userdata\<Steam ID>\632360\remote\UserProfiles
```

## Quick Start

1. During a run, open the pause menu and press **Save**. The run also autosaves at the start of every stage.
2. Later, open a lobby and click the RainCheck strip under Ready. Pick a run and press **Load** on the save you want.
3. Start the run. You're at the start of the saved stage, with everything you had.

![The pause menu, with Save under Resume, and RainCheck under Settings](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/10-pause-menu.jpg)

## In The Lobby

The **RainCheck** strip under Ready opens the saves screen, and closes it again. Its second line tells the host what starting the run will do: grey **New Run**, or teal **Loads** and the save's stage, or **Continues** when Auto Resume carries on your last run.

![The RainCheck strip under Ready: grey with New Run, and teal with the stage, place and run time it loads](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/3-lobby-strip.jpg)

### Inviting Friends

**Invite Default** is the button at the left of the **Lobby** title, at the top right. One press sends a Steam invite to each of your default friends who is online and not in the lobby yet. Until you have picked anyone, it opens a list of your Steam friends to pick from. To change them later, press **Lobby**, then **Default Friends**.

![Picking three default friends, inviting them with one press, changing three settings in Lobby Setup, then folding away Artifacts and Expansions](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/8-lobby.webp)

A friend set to Invisible on Steam shows as Offline and isn't invited. With crossplay on, both buttons are greyed out, because Steam can't invite anyone to an Epic lobby.

### Lobby Setup

Press **Lobby**, then **Lobby Setup**. Each change applies at once, for everyone already in the lobby.

| Setting | What it does |
| --- | --- |
| Game Mode | Classic, Eclipse or Simulacrum. Locked once the run is starting |
| Visibility | Private, Friends Only or Public |
| Wait For Everyone | On starts the run only once every player has pressed Ready |
| Multiplayer Pause | On lets any player pause the game for everyone |
| Remote Operation | On lets dead players pay to come back as a drone |
| Password | Players type it to join |
| Open Host Screen | Kicks everyone else, takes you to the menu and opens Create Multiplayer Game, for the game name, tags and rule voting |

Wait For Everyone, Multiplayer Pause and Remote Operation are kept for your next lobby. Game Mode and Visibility are kept too while Skip To Lobby is on.

### Waiting For Everyone

With **Wait For Everyone** on, the lobby holds when the countdown ends until the last player presses Ready. A line under the RainCheck strip names who isn't ready, which you can turn off. Someone who leaves isn't waited on, and players without RainCheck notice nothing but the wait. The host's console command `pregame_start_run` still starts the run at once.

This was a mod of its own, HostReady. Its settings carry over, so remove it: while both are installed, HostReady does the waiting.

### Folding Sections

The arrow in the title of Difficulty, Expansions, Artifacts and Karma folds that section away, and is kept for your next lobby.

### Leaving

A host who leaves kicks everyone, so **Back** asks first when anyone else is in the lobby or joining it. It asks friends who have RainCheck too. A click anywhere off the menu is **Stay**. Alone, Back leaves at once.

**Quit**, beside Back, closes the game. The first click turns it red and it says **Confirm**, and a second click within 3 seconds quits. It doesn't ask again, even if you're hosting.

![Left, the menu over Back: Leave The Lobby? with Stay and Leave. Right, Quit after one click, red and saying Confirm](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/9-leaving.jpg)

### Skip To Lobby

Turn on **Skip To Lobby** and Multiplayer on the main menu opens a lobby straight away, with the game mode and visibility you last hosted with. Press Back in the lobby to reach the multiplayer menu. Accepting a friend's invite still joins their lobby.

![On the main menu, one click on Multiplayer opens a lobby. Back goes to the multiplayer menu, then the main menu](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/11-skip-to-lobby.webp)

With crossplay on, the multiplayer menu shows for a moment first, while the game checks your Epic login.

## Saves Screen

**Load** in the pause menu opens it too, and **RainCheck** opens its Settings tab. Escape, B or the lobby's Back closes it, so the next press does what it normally does. The chat still works while it is open.

![The Runs tab, with the saved runs on the left, and the chosen run with its players, items and saves on the right](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/2-saves-screen.jpg)

Pick a run to see each player's survivor, items, allies and damage, and every save in it. **More** opens everything a player holds. Press **Load** on a save, or double-click a run to load its newest save. **Loads Next** marks the run that will load when you start.

Each run is **In Progress**, **Abandoned**, or shows how the game ended it. Press **Mark Abandoned** on a run you won't finish, so Auto Resume leaves it alone. **New Run** skips Auto Resume for one run.

**Delete** removes a run and all its saves for good, after a second press. Use **Archive** if you might want it back.

### Archive

The Archive tab keeps runs out of the way without deleting them. **Archive Finished** puts away every ended or abandoned run at once, and **Restore** brings one back.

![Archiving every finished run, then restoring one from the Archive tab](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/4-archive.webp)

## Checkpoint & End

Ends the session on the end screen instead of quitting, so everyone sees the run's stats and the save is checked before anyone leaves. Host only, in classic or Eclipse runs.

![End After Stage: Drifter sprints over the bridge to the blue portal in the Bazaar Between Time, the run is saved, everyone vanishes, and the end screen shows each player's stats in turn](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/6-end-after-stage.webp)

With [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/) installed, the end screen also has a Damage tab.

- **End After Stage (F4):** the next teleporter or portal saves the run at the new stage and ends it there. Teammates can type `raincheck` in chat to turn it on or off, unless you turn that off.
- **End Now (F1, then F4):** F1 turns the safety off, then F4 saves and ends the run after a 5-second warning. The safety is back on at the start of every run, so a stray F4 won't end one on the spot.

An orange **RC** square left of the health bar means End After Stage is on. A red **ARMED** box means the safety is off, so F4 ends the run.

![The orange RC square, and the red ARMED box, left of the health bar](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/7-status-boxes.jpg)

If a save fails its check, the run carries on, so a bad save never ends it. An ended run counts as no win or loss, and kills in End Now's last 5 seconds aren't saved.

## Compatible Mods

| Mod | With RainCheck |
| --- | --- |
| [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/) | Its damage totals and graph are kept in each save, and come back when you load it |
| [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) | Shows every RainCheck setting under Settings > Mod Options |
| [ProperSave](https://thunderstore.io/c/riskofrain2/p/KingEnderBrine/ProperSave/) | Its Load button wins. A RainCheck save you picked is skipped, and chat says so |
| [CheepSave](https://thunderstore.io/c/riskofrain2/p/CheepTeam/CheepSave/) | If you pick a save in both, CheepSave's loads, and the lobby strip says so |

ProperSave and CheepSave keep their own saves, apart from RainCheck's. **Auto Resume** steps aside beside either. Turn on **Prefer RainCheck** to keep it.

If an update to ProperSave or CheepSave stops RainCheck telling what that mod is doing, RainCheck stops saving and loading rather than risk both mods loading at once. The strip says **Saving Off**, and your saves are kept.

**Not compatible:** Wait_For_All_Ready_Votes and ReadyConfig change the same Ready vote as Wait For Everyone. Use one or the other.

## Settings

![The Settings tab, with what each setting does](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/5-settings.jpg)

They're all on RainCheck's Settings tab except the keys, which are in your mod manager's config editor. [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) shows them all too, but RainCheck doesn't need it.

| Setting | Default | What it does |
| --- | --- | --- |
| Autosave | On | Saves at the start of every stage, one autosave per run |
| Keep Every Stage | Off | Keeps every stage's autosave, so you can go back to any of them. Up to 1 MB a stage late in a run |
| Save Items At Stage Start | Off | A save keeps what you had when the stage began, so you can't loot the stage twice |
| Auto Resume | Off | Starting a run carries on your last one, unless it ended or you abandoned it |
| Prefer RainCheck | Off | Keeps Auto Resume working beside another save mod |
| Safety Key, End Key | F1, F4 | The Checkpoint & End keys |
| Teammates Can Toggle | On | Anyone can type `raincheck` to turn End After Stage on or off |
| Host Lock, Exit Lock | On | Stop teammates changing End After Stage after you have, or once a stage exit starts |
| Pause On Escape | Off | The pause menu pauses a multiplayer run for everyone. Needs the lobby's Allow Multiplayer Pause |
| Mark All Seen | Off | Clears every NEW tag on your profile and keeps them clear. Turning it off doesn't bring them back |
| Keep Difficulty | Off | The difficulty you pick, such as Monsoon, is picked again in every new lobby |
| Hide Tutorial Box | Off | Hides the Enable Tutorial box above Ready, and keeps the tutorial off |
| Confirm Leaving | On | Back asks before it leaves a lobby with others in it. A host who leaves kicks everyone. Off leaves at once |
| Skip To Lobby | Off | Multiplayer on the main menu opens a lobby straight away. Off opens the multiplayer menu first, as in the normal game |
| Wait For Everyone | Off | The run starts only when every player has pressed Ready. Also in Lobby Setup |
| Hide Countdown Clock | Off | Hides the host's countdown while Wait For Everyone is on. Off shows it, and it stops at zero |
| Show Waiting Line | On | Names who isn't ready once the countdown has ended. Off shows nothing |
| Show HAHAHA | Off | On scrolls HAHAHA instead of naming who isn't ready |

## Good To Know

- Saves are in `BepInEx/RainCheck/Saves/`, one file each. Archived runs move to `BepInEx/RainCheck/Archive/`.
- A save holds the stage, every player's items, equipment, gold and allies, and the run's stats. Loading replays the saved stage from its start, generated the same as before.
- Players are matched by account. Anyone new takes over a saved character nobody has claimed.
- Console commands: `rc_save`, `rc_list`, `rc_load 2` and `rc_cancel`. Open the console with **Ctrl + Alt + `**.
- Not supported yet: Simulacrum and Prismatic Trials. Metamorphosis and Devotion are saved as rules, but not what they change.

## Known Bugs

### Split-Screen: A Second Controller Can't Cancel

With two controllers in split-screen, opening Lobby Setup or Default Friends disables the cancel button (B on Xbox, Circle on PlayStation) for every player except the one whose panel it is.

- **Cause:** while either is open, `Overlay.BeforeGamepadInput` returns `false` for every `UICancel` event, but only polls the panel owner's `Rewired.Player`.
- **Won't fix:** the block is deliberate, because otherwise the same press would also leave the lobby. Fixing it means changing code that handles every cancel press, and I can't confirm that works without a split-screen setup. An uploaded version can't be replaced, so I won't ship an untested input change for a case nobody has reported.

### Escape Skips The Settings Tab's Own Close

During a run, Escape on RainCheck's Settings tab closes the whole pause menu instead of going back to it.

- **Cause:** `SavesScreen.CloseOnCancel` returns `false` outside the lobby, so `PauseManager.TogglePauseScreen` destroys the menu with the tab inside it. `SavesScreen.Close` never runs, which leaves its static fields pointing at destroyed objects.
- **Won't fix:** there is nothing here for a player to lose. Settings are saved as you change them. The leftover state is cleaned up the next time the screen opens, because opening calls `Close` first and Unity treats the destroyed objects as null. I found no other effect, so a fix would only change which menu Escape leaves you on.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
