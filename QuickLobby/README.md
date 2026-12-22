# QuickLobby

Multiplayer on the main menu opens a lobby straight away. You no longer press Create Multiplayer Game and then Start Game. In the lobby, one button invites the friends you always play with, and the settings you skipped are there to change.

**Who needs it:** only the host.

## Opening A Lobby

- **Hosts as you did last time.** The lobby opens with the game mode and visibility you last hosted with. The first time, that is a normal run in a private lobby.
- **Keeps the multiplayer menu within reach.** Press Back in the lobby to find another game.
- **Stays out of the way of invites.** Accepting a friend's invite joins their lobby, as always.

If the game can't open a lobby, you stay on the main menu. With crossplay on, the multiplayer menu shows for a moment first, while the game checks your Epic login.

## Inviting Friends

**Invite Default** is in the **Lobby** bar at the top right. It sends a Steam invite to each of your default friends who is online and not in the lobby yet. The button then shows a tick and **Invited**, or says that they are all offline or already here.

The first press opens a list of your Steam friends to pick from. To change it later, open the **Lobby** panel and press **Default Friends**.

- A friend set to Invisible on Steam shows as Offline and isn't invited.
- With crossplay on, both buttons are greyed out, because Steam can't invite anyone to an Epic lobby.

## Lobby Setup

Open the **Lobby** panel and press **Lobby Setup**. Each change applies at once, for everyone already in the lobby. Only the host has this button.

| Setting | What it does |
| --- | --- |
| Game Mode | Classic, Eclipse or Simulacrum. Locked once the run is starting |
| Visibility | Private, Friends Only or Public |
| Multiplayer Pause | On lets any player pause the game for everyone |
| Remote Operation | On lets dead players pay to come back as a drone |
| Password | Players type it to join |
| Open Host Screen | Takes everyone back to the menu and opens Create Multiplayer Game, for the game name, tags and rule voting |

Everything but the password is kept for your next lobby. The game forgets a password when it closes.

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
