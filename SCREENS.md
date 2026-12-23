# What Each Mod Puts On Screen

One map for each screen of the game, with every mod installed. Each colour is a mod, and each number matches a row in the table under the map. Use it to find which mod something belongs to, or a free place for something new.

The boxes are where things sit on a 16:9 screen, not their exact size. Change the map when a mod's part moves: they are plain SVG files in `screens/`, with one line for each box.

| Mod | Where it shows |
| --- | --- |
| RainCheck | [Main menu](#main-menu), [lobby](#lobby), [saves screen](#raincheck-saves-screen), [pause menu](#pause-menu), [in a run](#in-a-run) |
| HostReady | [Lobby](#lobby) |
| PartyDamage | [In a run](#in-a-run) |
| ActiveHexes | [In a run](#in-a-run), [scoreboard](#scoreboard) |
| SeekerHud | [In a run](#in-a-run), as Seeker |
| MimicMarker | [In a run](#in-a-run), on the chests |
| ModUpdateCheck | [Main menu](#main-menu) |
| PlayStationIcons | Every button icon, on every screen |
| QuietWarBonds, FreeMouse | Nothing to see |

## Places Two Mods Share

Check these first when something looks wrong.

| Place | Who is there |
| --- | --- |
| Under Ready in the lobby | RainCheck's strip, then HostReady's line under it. HostReady looks for the strip and moves down to make room |
| Around the health bar | RainCheck's boxes on the left, ActiveHexes' icons underneath |
| LookingGlass's stats panel | PartyDamage adds its totals and graph to the bottom |
| The lobby's side panels | RainCheck slides them away when its saves screen opens. The slide when the lobby first opens is the game's own, and Skip To Lobby finishes it before the lobby is in sight |

## Main Menu

![The main menu: RainCheck on the Multiplayer button, ModUpdateCheck's notice at the bottom right](screens/1-main-menu.svg)

| Number | Mod | What it is |
| --- | --- | --- |
| 1 | RainCheck | Skip To Lobby: Multiplayer looks the same, but opens a lobby straight away. Off by default |
| 2 | ModUpdateCheck | Slides in from the right to say which mods are out of date |

## Lobby

![The lobby: RainCheck on the right, on Back and around the Ready button, with HostReady between](screens/2-lobby.svg)

| Number | Mod | What it is |
| --- | --- | --- |
| 1 | RainCheck | Invite Default |
| 2 | RainCheck | The Lobby title, which also says what an invite did. Press it to open the box under it |
| 3 | RainCheck | Default Friends: picks who Invite Default invites |
| 4 | RainCheck | Lobby Setup: the host settings. Host only |
| 5 | RainCheck | An arrow that folds the section away |
| 6 | RainCheck | The game's box, which Hide Tutorial Box removes. Off by default |
| 7 | HostReady | Hides the countdown clock, for the host |
| 8 | RainCheck | The strip: what starting the run will do. Opens and closes the saves screen |
| 9 | HostReady | Who isn't ready, or HAHAHA. Only once the countdown has ended |
| 10 | RainCheck | Back closes the saves screen first, and asks before leaving a multiplayer lobby |

## RainCheck Saves Screen

![The saves screen: two RainCheck panels over the lobby, with the chat, Ready, the strip and Back still in sight](screens/3-saves-screen.svg)

Everything here is RainCheck. During a run only the Settings tab opens, flat over the pause menu.

| Number | What it is |
| --- | --- |
| 1 | The Runs, Archive and Settings tabs |
| 2 | The saved runs, with New Run and the archive buttons under them |
| 3 | The chosen run: its buttons, its players and its saves |
| 4 | The strip, which closes the screen |
| 5 | Back, which closes the screen |

## Pause Menu

![The pause menu: RainCheck on Resume, on Save under it, and on its own button under Settings](screens/4-pause-menu.svg)

Everything here is RainCheck. Save, Load and RainCheck are only there for the host.

| Number | What it is |
| --- | --- |
| 1 | Resume has a green fill |
| 2 | Save during a run, Load in the lobby |
| 3 | RainCheck's settings |
| Not on the map | In multiplayer, the game's Pause button switches between Pause and Unpause |

## In A Run

![In a run: PartyDamage on the right, SeekerHud under the crosshair, RainCheck and ActiveHexes around the health bar](screens/5-run.svg)

| Number | Mod | What it is |
| --- | --- | --- |
| 1 | PartyDamage | Every player's damage and the live graph, inside LookingGlass's panel. Host only |
| 2 | PartyDamage | The same, in a panel of its own when LookingGlass isn't installed |
| 3 | SeekerHud | Petals |
| 4 | SeekerHud | R cooldown |
| 5 | SeekerHud | The game's meditation arrows, moved up and made smaller |
| 6 | SeekerHud | The meditation timer, moved with them |
| 7 | MimicMarker | A red chest and outline, and MIMIC! in its open prompt |
| 8 | RainCheck | Orange RC: End After Stage is on. Host only |
| 9 | RainCheck | Red SAFE OFF: End Now's safety is off. It moves next to the health bar when RC isn't showing. Host only |
| 10 | ActiveHexes | A row of icons, one for each Hex |

RainCheck, and PartyDamage's Report Key, also write to the chat.

## Scoreboard

![The scoreboard: ActiveHexes' list under the player rows, with global effects on the left and personal ones on the right](screens/6-scoreboard.svg)

Everything here is ActiveHexes. The list is only there while the scoreboard (Tab) is open and someone holds a Hex.

| Number | What it is |
| --- | --- |
| 1 | Global Effects, which reach the whole team |
| 2 | Personal Effects, which only hurt the player named |
