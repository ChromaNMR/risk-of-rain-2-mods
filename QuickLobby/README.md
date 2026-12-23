# QuickLobby

Multiplayer on the main menu opens a lobby straight away. You no longer press Create Multiplayer Game and then Start Game. In the lobby, one button invites the friends you always play with, and the settings you skipped are there to change.

**Who needs it:** only the host.

## Opening A Lobby

- **Hosts as you did last time.** The lobby opens with the game mode and visibility you last hosted with. The first time, that is a normal run in a private lobby.
- **Keeps the multiplayer menu within reach.** Press Back in the lobby to find another game.
- **Stays out of the way of invites.** Accepting a friend's invite joins their lobby, as always.

If the game can't open a lobby, you stay on the main menu. With crossplay on, the multiplayer menu shows for a moment first, while the game checks your Epic login.

## Inviting Friends

**Invite Default** is the button at the left of the **Lobby** title, at the top right. One press sends a Steam invite to each of your default friends who is online and not in the lobby yet. The title then says **Invited**, or that they are all offline or already here.

Until you have picked anyone, the button invites nobody. It opens a list of your Steam friends to pick from. To change them later, press **Lobby**, then **Default Friends**.

- A friend set to Invisible on Steam shows as Offline and isn't invited.
- With crossplay on, both buttons are greyed out, because Steam can't invite anyone to an Epic lobby.

## Lobby Setup

Press **Lobby**, then **Lobby Setup**. Each change applies at once, for everyone already in the lobby. Only the host has this button.

| Setting | What it does |
| --- | --- |
| Game Mode | Classic, Eclipse or Simulacrum. Locked once the run is starting |
| Visibility | Private, Friends Only or Public |
| Multiplayer Pause | On lets any player pause the game for everyone |
| Remote Operation | On lets dead players pay to come back as a drone |
| Password | Players type it to join |
| Open Host Screen | Takes everyone back to the menu and opens Create Multiplayer Game, for the game name, tags and rule voting |

Everything but the password is kept for your next lobby. The game forgets a password when it closes.

## Folding Sections

In a multiplayer lobby, the arrow in the title of Difficulty, Expansions, Artifacts and Karma folds that section away, and is kept for your next lobby. A folded Artifacts shows how many are on.

The lobby menu pushes those sections down when it opens, and folds the lowest ones if they no longer fit. Closing it opens them again.

## With Other Mods

- **HostReady:** its Always Allow Multiplayer Pause turns Multiplayer Pause back on in each new lobby.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change this in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.quicklobby.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Skip To Lobby | On | Off opens the multiplayer menu first, as in the normal game |

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
