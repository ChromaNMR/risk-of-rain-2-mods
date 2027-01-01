# RainCheck

Save a Risk of Rain 2 run, solo or multiplayer, and carry on another day. Every save you make is kept, so you can go back to any of them. Stats carry over too, so the end screen shows the whole run, not just the last session. It also sets up your lobby faster, with one button to invite the friends you always play with.

**Who needs it:** only the host. Friends who have it too get **Quit** and the warning before leaving in their own lobby screen.

**Before you start:** In order to stop a loaded run from counting twice in your lifetime stats, RainCheck interacts with your player profile. As a precaution, I recommend backing up your profile first. Close the game, then copy this folder somewhere safe. On Steam, it's here by default: `<Steam folder>\userdata\<Steam ID>\632360\remote\UserProfiles`

![Multiplayer on the main menu opens a lobby straight away. Two default friends are picked and invited, and join. A saved run is loaded, which changes everyone to the survivors they had. The others press Ready, and the Lobby title rolls over into the AFK panel until the host leaves for the main menu](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/13-showcase.avif)

## Save And Load A Run

1. During a run, open the pause menu and press **Save**. The run also autosaves at the start of every stage.
2. Next time, open a lobby and click the **RainCheck** button under Ready. Pick a run, then press **Load** on the save you want.
3. Start the run. You're at the start of the saved stage, with everything you had.

![A three-player lobby: opening the saves screen, looking through a few runs, and loading one that is in progress, which changes everyone to the survivors they had](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/1-load-a-save.webp)

### Playing With Friends

Only the host needs RainCheck. The saves are on the host's PC, so the same person has to host next time. Everyone gets their own character back, matched by account, and new players fill unclaimed survivors.

Friends see the whole run's stats on the end screen too, but extras like [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/)'s Damage tab only show for the host.

## Saves Screen

Pick a run to see each player's survivor, items, allies and damage, and every save in it. **More** opens everything a player holds. To load a run's newest save, double-click the run. **Loads Next** marks the one that will load when you start.

![The Runs tab, with the saved runs on the left, and the chosen run with its players, items and saves on the right](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/2-saves-screen.jpg)

- **Mark Abandoned** is for a run you won't finish, so Auto Resume leaves it alone.
- **New Run** skips Auto Resume for one run.
- **Archive** puts a run out of the way, and **Restore** brings it back. **Archive Finished** does it for every ended or abandoned run at once.
- **Delete** removes a run and all its saves, after a second press. **This can't be undone.**

![Archiving every finished run, then restoring one from the Archive tab](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/4-archive.webp)

During a run, **Load** in the pause menu opens this screen too, and **RainCheck** opens its Settings tab.

## Checkpoint & End

Stop for the night on the end screen instead of quitting. Everyone sees the run's stats, and the save is checked before anyone leaves. Host only, in classic or Eclipse runs.

![End After Stage: Drifter sprints over the bridge to the blue portal in the Bazaar Between Time, the run is saved, everyone vanishes, and the end screen shows each player's stats in turn](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/6-end-after-stage.webp)

- **End After Stage (F4):** the next teleporter or portal saves the run at the new stage and ends it there. Teammates can turn it on or off by typing `raincheck` or `save` in chat.
- **End Now (F1, then F4):** F1 turns the safety off, then F4 saves and ends the run after a 5-second warning. Kills in those 5 seconds aren't saved. The safety is back on at the start of every run.

An orange **RC** square left of the health bar means End After Stage is on. A red **ARMED** box means the safety is off.

![The orange RC square, and the red ARMED box, left of the health bar](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/7-status-boxes.jpg)

If a save fails its check, the run carries on. An ended run counts as no win or loss.

## In The Lobby

### Inviting Friends

**Invite Default**, left of the **Lobby** title, sends a Steam invite to each of your default friends who is online and not in the lobby yet. The first time, it opens your friends list so you can pick them. To change them later, press **Lobby**, then **Default Friends**.

![Picking three default friends, inviting them with one press, changing three settings in Lobby Setup, then folding away Artifacts and Expansions](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/8-lobby.webp)

Friends set to Invisible on Steam show as Offline and aren't invited. With crossplay on, both buttons are greyed out, because Steam can't invite anyone to an Epic lobby.

### Lobby Setup

Press **Lobby**, then **Lobby Setup**, to change the game mode, visibility and password without leaving the lobby. **Multiplayer Pause** lets any player pause the game for everyone, and **Remote Operation** lets dead players pay to come back as a drone. Each change applies at once.

**Open Host Screen** is for the game name, tags and rule voting. **It kicks everyone else.**

### Waiting For Everyone

Turn on **Wait For Everyone** and the run starts only once every player has pressed Ready. To start anyway, the host can use the console command `pregame_start_run`.

For a wait with more attitude, turn on **Show HAHAHA** too. When the countdown ends, the Lobby title rolls over into an AFK panel, with a clock and a difficulty bar that loses its patience.

![The Lobby title rolls over into Stage 0, Lv. AFK. As the clock races to 4:39, the bar goes from Waiting For Player 2 to I'M COMING FOR YOU PLAYER 2, and the invite icon grows horns and turns red](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/RainCheck/screenshots/12-afk-panel.webp)

## Compatible Mods

| Mod | With RainCheck |
| --- | --- |
| [PartyDamage](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/PartyDamage/) | Each save keeps its damage totals and graph. The end screen gets its Damage tab |
| [ProperSave](https://thunderstore.io/c/riskofrain2/p/KingEnderBrine/ProperSave/) | Its Load button wins. A RainCheck save you picked is skipped, and chat says so |
| [CheepSave](https://thunderstore.io/c/riskofrain2/p/CheepTeam/CheepSave/) | If you pick a save in both, [CheepSave](https://thunderstore.io/c/riskofrain2/p/CheepTeam/CheepSave/)'s loads, and the RainCheck button says so |

If an update to [ProperSave](https://thunderstore.io/c/riskofrain2/p/KingEnderBrine/ProperSave/) or [CheepSave](https://thunderstore.io/c/riskofrain2/p/CheepTeam/CheepSave/) stops RainCheck telling what that mod is doing, RainCheck's button says **Saving Off**, and it stops saving and loading. Your saves are kept.

**Not compatible:** [Wait_For_All_Ready_Votes](https://thunderstore.io/c/riskofrain2/p/SeahorseJerky/Wait_For_All_Ready_Votes/) and [ReadyConfig](https://thunderstore.io/c/riskofrain2/p/Maci/ReadyConfig/) change the same Ready vote as Wait For Everyone, so use one or the other. Remove [HostReady](https://thunderstore.io/c/riskofrain2/p/ChromaNMR/HostReady/) too: RainCheck does its job now, and keeps its settings.

## Settings

They're all on RainCheck's Settings tab except the keys, which are in your mod manager's config editor. [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) shows them all too, but RainCheck doesn't need it.

| Setting | Default | What it does |
| --- | --- | --- |
| Autosave | On | Saves at the start of every stage. Each run keeps only its newest autosave |
| Keep Every Stage | Off | Keeps every stage's autosave. Up to 1 MB a stage late in a run |
| Save Items At Stage Start | Off | Saves what you had when the stage began, so you can't loot the stage twice |
| Auto Resume | Off | Starting a run carries on your last one, unless it ended or you abandoned it |
| Prefer RainCheck | Off | Keeps Auto Resume working beside [ProperSave](https://thunderstore.io/c/riskofrain2/p/KingEnderBrine/ProperSave/) or [CheepSave](https://thunderstore.io/c/riskofrain2/p/CheepTeam/CheepSave/), where it otherwise turns itself off |
| Safety Key, End Key | F1, F4 | The Checkpoint & End keys |
| Teammates Can Toggle | On | Anyone can type `raincheck` or `save` to turn End After Stage on or off |
| Host Lock, Exit Lock | On | Stop teammates changing End After Stage after you have, or once a stage exit starts |
| Pause On Escape | Off | The pause menu pauses a multiplayer run for everyone. Needs Multiplayer Pause on in Lobby Setup |
| Mark All Seen | Off | Clears every NEW tag on your profile and keeps them clear. Turning it off doesn't bring them back |
| Keep Difficulty | Off | Picks your last difficulty again in every new lobby |
| Hide Tutorial Box | Off | Hides the Enable Tutorial box above Ready, and keeps the tutorial off |
| Confirm Leaving | On | Back asks before it leaves a lobby with others in it. A host who leaves kicks everyone |
| Skip To Lobby | Off | Multiplayer on the main menu opens a lobby straight away, set up like your last one |
| Wait For Everyone | Off | The run starts only when every player is ready. Also in Lobby Setup |
| Hide Countdown Clock | Off | Hides the host's countdown while Wait For Everyone is on |
| Show HAHAHA | Off | The AFK panel. It reaches HAHAHA after 5 minutes. Press it to put the Lobby title back |

## Good To Know

- **Quit**, beside Back in the lobby, closes the game on the second click. It doesn't ask again, even if you're hosting.
- The arrows on Difficulty, Expansions, Artifacts and Karma fold each section away, and they stay that way in your next lobby.
- Saves are in `BepInEx/RainCheck/Saves/`, one file each. Archived runs move to `BepInEx/RainCheck/Archive/`.
- The saved stage is generated the same as before, and starts from its beginning.
- Console commands: `rc_save`, `rc_list`, `rc_load 2` and `rc_cancel`. Open the console with **Ctrl + Alt + `**.
- Not supported yet: Simulacrum and Prismatic Trials. Metamorphosis and Devotion are saved as rules, but not what they change.

## Known Bugs

### Split-Screen: A Second Controller Can't Cancel

**Issue:** With two controllers in split-screen, opening Lobby Setup or Default Friends disables the cancel button (B on Xbox, Circle on PlayStation) for every player except the one whose panel it is.

**Cause:** While either is open, `Overlay.BeforeGamepadInput` returns `false` for every `UICancel` event, but only polls the panel owner's `Rewired.Player`.

**Verdict:** Won't fix.

The block is deliberate, because otherwise the same press would also leave the lobby. Fixing it means changing code that handles every cancel press, for a bug that only happens in split-screen.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
