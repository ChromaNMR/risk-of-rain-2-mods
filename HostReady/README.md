# HostReady

The lobby waits for everyone. If the countdown reaches zero while any player hasn't pressed Ready, the run doesn't start until they do. A line under the lobby box names who isn't ready.

**Who needs it:** only the host. Players without it notice nothing but the wait.

## What It Does

- **Waits for everyone.** The run starts the moment the last player readies. Someone who leaves the lobby isn't waited on.
- **Hides the countdown for the host**, since it no longer starts the run. Other players keep theirs.
- **Can keep Allow Multiplayer Pause ticked.** The game unticks that lobby setting every time you host. Turn on Always Allow Multiplayer Pause and it is ticked for you. You can still untick it for one lobby.

The host's console command `pregame_start_run` still starts the run at once.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.hostready.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Wait For Everyone | On | Off starts the run when the countdown ends, as in the normal game |
| Hide Countdown Clock | On | Off shows the clock, which stops at zero |
| Show HAHAHA | Off | On scrolls HAHAHA instead of naming who isn't ready |
| Always Allow Multiplayer Pause | Off | On ticks the lobby setting every time you host |

## With Other Mods

Wait_For_All_Ready_Votes and ReadyConfig change the same Ready vote. Use one or the other.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
