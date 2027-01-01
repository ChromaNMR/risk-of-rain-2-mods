# Changelog

## 1.2.0

- The RainCheck button under Ready has a new look. With a save picked it shows the stage's picture, its name, its number and the run time. With nothing to load it shows the RainCheck logo. Every change rolls into place.
- While the saves screen is open, the button changes: raincheck becomes raindrop, on a splash of the paint in its icon.
- With a controller, the button gets narrower so the button hints along the bottom don't cover it.
- Show Waiting Line is gone, along with the line that named who isn't ready. Show HAHAHA now works on its own.

## 1.1.1

- Show HAHAHA is now an AFK panel, made from the one at the top right in a run. When the countdown ends, the Lobby title rolls over into Stage 0, Lv. AFK, a clock of how long you have waited, and a difficulty bar.
- The bar starts polite, gets ruder the longer somebody isn't ready, and reaches HAHAHA after 5 minutes. If that somebody is you, it tells you so, and Ready flashes when it points you to the button.
- Press the panel to put the Lobby title back until the next wait. Invite Default is on the panel too, and its icon grows horns and turns red as the bar climbs.
- The line under the lobby box slides in when it appears.
- With Wait For Everyone on, the run starts 1 second after the last player is ready, not 5.
- Fixed a bug where RainCheck's strip in the lobby appeared up to a second after the rest of the lobby.
- Fixed a bug where RainCheck's strip in the lobby disappeared a moment before the game faded out into the run.

## 1.1.0

- Typing `save` in chat now turns End After Stage on or off, the same as `raincheck`.
- Fixed a bug where dying during End Now's countdown wasn't recorded as a defeat, so Auto Resume offered to carry on that run.
- Fixed a bug where Lobby Setup or Default Friends stayed open behind the saves screen, so one press of Escape or B closed both. Opening the saves screen now closes them.
- Fixed a bug where a teammate who typed `raincheck` could be told the host had locked End After Stage, when it can't be turned on in that run at all, such as in Simulacrum. They now see the real reason.
- Fixed a bug where picking a save for another game mode showed the game's internal names, such as EclipseRun. It now says Eclipse.
- Fixed a bug where a broken sound file in RainCheck's Sounds folder could freeze the game.
- Fixed a bug where Escape or B on RainCheck's screen during a run closed the whole pause menu. It now goes back to the pause menu.

## 1.0.2

- Loading a run with the Artifact of Rebirth no longer gives everyone an extra item, and a Rebirth item waiting for your next run is kept.
- A multiplayer save you picked no longer loads in a solo lobby, or a solo save in a multiplayer one, if you switch lobbies after picking it.
- Keep Difficulty keeps the difficulty you pick. It could keep the one your friends voted for instead.
- After you pick a save, the lobby highlights the survivor you'll play. The highlight stayed on your old one, and clicking that one to switch back did nothing.

## 1.0.1

- A returning player always gets their own character back. Someone new who joined the lobby before them could be given it instead.
- Damage on the saves screen now includes what a player's drones and turrets dealt.
- Saving in the first moments after a load keeps your drones and turrets. They could be left out of that save.

## 1.0.0

- Everything RainCheck does to the lobby's countdown is on the Settings tab now, so you can turn each part off: Wait For Everyone, Hide Countdown Clock, Show Waiting Line and Show HAHAHA.
- Show Waiting Line is new. Turn it off to hide the line that names who isn't ready.
- Hide Countdown Clock is off by default. If you already have RainCheck, your setting is kept.
- The Settings tab scrolls, and Checkpoint & End sits under Saving.

## 0.13.0

- Quit: a new button beside the lobby's Back closes the game. The first press turns it red and it says Confirm, and a second press within 3 seconds quits.
- The warning when you press Back in a lobby with others in it is now a small menu over Back, with Stay and Leave. A click anywhere off it is Stay.
- Friends who have RainCheck get Quit and the warning in their own lobby screen too.
- On a controller, press right from the RainCheck strip under Ready to reach Quit.

## 0.12.0

- HostReady is part of RainCheck now. Its settings carry over the first time you start the game, so you can remove it.
- Wait For Everyone: the run starts only when every player has pressed Ready, and a line under the lobby box names who isn't. Turn it on under Lobby, then Lobby Setup. Off by default, unless you had it on in HostReady.
- HostReady's Always Allow Multiplayer Pause is now Multiplayer Pause in Lobby Setup, which is kept for your next lobby.
- The red box beside the health bar says ARMED instead of SAFE OFF.

## 0.11.0

- Invite Default: one button in the lobby sends a Steam invite to the friends you always play with. Pick them under Lobby, then Default Friends.
- Lobby Setup: change the game mode, visibility, multiplayer pause, Remote Operation and password from the lobby.
- Difficulty, Expansions, Artifacts and Karma each fold away with an arrow in their title.
- Skip To Lobby: Multiplayer on the main menu opens a lobby straight away, set up as you last hosted. Off by default.
- These start apart from saving, so if a game update breaks them, saving still works.

## 0.10.0

- New saves screen. Each run shows its survivors, stage, run time, how it ended and when you last played it. Choose one to see every player's items, allies and damage before you load it. Each player's rarest items show as icons, More opens everything they hold, and pointing at an item says what it does.
- The strip under Ready is now called RainCheck, in the Ready button's shape. Press it to open the saves screen and again to close it. Its second line still says what will load, and scrolls when it is long.
- The saves screen sits over the lobby in two panels at the lobby's own angle, and never covers the chat box. The lobby's own panels slide off first, then the runs drop in one after another. Ready stays in sight, dimmed, and can't be pressed until the screen closes.
- In a multiplayer run's details, your own survivor has the lobby's yellow outline and diamond. Escape, B or the lobby's Back closes it first.
- Back in a multiplayer lobby asks before it leaves, since leaving ends the lobby for everyone. Turn off Confirm Leaving to skip it.
- Keep Difficulty: the difficulty you pick, such as Monsoon, is picked again in every new lobby. Off by default.
- Hide Tutorial Box: hides the Enable Tutorial box above Ready. Off by default.
- Mark a run as abandoned when you won't finish it. Auto Resume then leaves it alone.
- The archive has its own tab. Archive one run, every finished run or all of them, undo it, and restore a run with one press. Runs you archived before show up there too.
- The settings moved onto the same screen, each with what it does and what turning it off costs. They are also under RainCheck in the pause menu.
- Opening the saves no longer freezes the game. They are read in the background as the lobby opens.
- Dates are now when you last played a run. They used to be when it started.
- Start Fresh Run is now New Run, on the saves screen. It goes straight back to the lobby.
- Delete a run you no longer want. It asks first, and can't be undone.
- Fixed the red SAFE OFF box running off the left edge of the screen.
- Your existing saves work as they are.

## 0.9.0

- First public release, as an early version.
