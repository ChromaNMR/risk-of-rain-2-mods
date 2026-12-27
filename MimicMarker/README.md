# MimicMarker

Shows which chests are Mimics before you open them.

**Who needs it:** only you. Only you see the marks, and it works in anyone's lobby. Mimics come with the Hallowed Concepts DLC.

![Before, three chests that look the same. After, one of them is bright red with a red outline](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/MimicMarker/screenshots/1-marked.jpg)

## What You See

While a Mimic poses as a chest:

- The chest is coloured red.
- It has a red outline, which shows through walls.
- The open prompt starts with **MIMIC!** when you stand at it.

![Standing at a red chest, with the prompt reading E, MIMIC! Open chest ($25)](https://raw.githubusercontent.com/ChromaNMR/risk-of-rain-2-mods/main/MimicMarker/screenshots/2-prompt.jpg)

The marks go when the Mimic reveals itself, and come back if it burrows and poses as a chest somewhere else. Real chests are never changed.

## Settings

Install [Risk Of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) to change these in the game, under Settings > Mod Options. It is optional. Without it, use your mod manager's config editor, or `BepInEx/config/chroma.mimicmarker.cfg`.

| Setting | Default | What it does |
| --- | --- | --- |
| Red Chest | On | Colours the chest red |
| Red Outline | On | Draws the outline |
| Prompt Warning | On | Puts MIMIC! in the open prompt |
| Range | 150 | How far away the outline shows, in metres |

## Known Bugs

### Split-Screen: Outline Range Follows One Player

In split-screen, the red outline shows or hides for everyone by how far one player is from the Mimic. The red chest and the MIMIC! prompt are not affected.

- **Cause:** `Marker.Step` measures Range from `CameraRigController.readOnlyInstancesList[0]`, the first camera, and then draws the outline on every camera.
- **Won't fix:** with one player per screen there is only one camera, so the first is always the right one. Fixing it means deciding the range for each camera as the outline is drawn, and I can't confirm that works without a split-screen setup. An uploaded version can't be replaced, so I won't ship that untested for a case nobody has reported, when the other two marks still work.

## Bugs And Ideas

Post them on [GitHub](https://github.com/ChromaNMR/risk-of-rain-2-mods/issues). For a bug, add your `BepInEx/LogOutput.log`.

## Disclaimer

I made this mod for myself and my friends, and I'm happy to share it. The source code is [publicly available](https://github.com/ChromaNMR/risk-of-rain-2-mods), and it's provided as is. Updates aren't guaranteed, a game update may break it, and showcase media may not match the latest version.

The code was written with the help of Claude, an AI.
