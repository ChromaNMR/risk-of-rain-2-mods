# FreeMouse

Stops the game locking your mouse.

- **While it loads**, the game hides the mouse and holds it in the middle of the window. With this mod it stays visible and moves freely.
- **In menus**, the game keeps the mouse inside its window. With this mod it can move to your other monitor.
- **In a run**, the game still locks the mouse while you play, because aiming needs it.

**Who needs it:** only you. It works whoever hosts.

The game's window can still jump to the front when it first opens, because that happens before any mod loads.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.freemouse.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Free Mouse While Loading | On | Off lets the game hide the mouse and hold it in the middle of the window while it starts up and loads outside a run |
| Free Mouse In Menus | On | Off keeps the mouse inside the window in menus. On covers menus opened during a run too, so the mouse can slip onto another monitor there |

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

The code was written with the help of Claude, an AI.
