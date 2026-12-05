# Circus Islands

**Circus Islands** is a colourful 2.5D board-game race made in Unity 6 for the *Unity 2.5D projekta izstrāde* assignment.
Up to seven racers (1–7) roll a real physics dice and hop across 40 floating circus islands. Human cannons, whirlpools, lion cages
and mystery boxes keep the lead changing. The first racer to reach the **FINISH** gate on island 39 wins, and the result
is saved to the Hall of Fame.

![Race overview](Docs/screenshots/05-race-intro-overview.png)

## Features

- **Seven animated characters**: Grim Reaper, Fallen Angel, Dark Angel, Golem, Orc, Knight and Ranger. Each has Idle, Walk, Emote (cheer) and Hurt animations, both in the menu and on the board.
- **Single player against CPU bots, or hot-seat multiplayer** for 1–7 racers on one computer (or a solo run against the clock). You choose this in the character-select screen.
- **Physics dice**: a real 3D dice is thrown in a felt tray and the number you see is the number you move.
- **40-island serpentine board** with rope bridges, a big-top tent, Ferris wheels, balloons, animated water and sparkles.
- **Follow camera** that tracks the active racer. Press **C** to switch to a whole-board view.
- **Pause menu** with Continue, Leaderboard, Settings, Tile guide, Restart race and Main menu.
- **Settings** (saved between sessions):
  - resolution and fullscreen/windowed
  - music volume and sound-effects volume
  - soundtrack (5 songs)
  - graphics quality (LOW / MEDIUM / HIGH: texture resolution, shadows, anti-aliasing, bloom and post-processing, particle amount)
  - racer move speed
  - race camera mode
- **Hall of Fame leaderboard** showing a portrait, name, score, time, bad-island visits and turns, with medals for the top three.
- Sound effects for UI clicks, dice, hops, cannons, splashes and the victory fanfare.

## Islands

| Island | Effect |
| --- | --- |
| ⭐ Lucky Star | Zoom 3 islands forward |
| ⚡ Human Cannon | Blast far ahead along the dotted arc |
| 🔁 Encore | Roll again right away |
| ❤ Heart Shield | Blocks the next trap, whirlpool or cage |
| ❓ Mystery Box | Random: tailwind +2, banana −2, bonus roll, free shield or **swap places with the leader** |
| ✖ Spike Trap *(bad)* | Stumble 3 islands back |
| 🌀 Whirlpool *(bad)* | Sucked under and washed back along the purple arc |
| 🔒 Lion Cage *(bad)* | Skip your next turn |

Hover over any island during the race to see what it does, or open the tile guide with **Tab**/**H**.

## Score

```
score = 1000 − 2 × seconds − 75 × bad islands − 10 × turns   (minimum 50)
```

Results are stored in `circusResults.json` in Unity's persistent data folder (`%USERPROFILE%\AppData\LocalLow\Edzhons\Circus Islands`).

## Controls

| Key | Action |
| --- | --- |
| Space / Enter or the **ROLL!** button | Roll the dice |
| C | Follow racer / whole board camera |
| Tab / H | Tile guide |
| Esc | Pause menu (or close the open page) |

## Screenshots

| | |
| --- | --- |
| ![Main menu](Docs/screenshots/01-main-menu.png) | ![Character select](Docs/screenshots/04-character-select.png) |
| ![Your turn](Docs/screenshots/06-race-your-turn.png) | ![Cannon](Docs/screenshots/tile-cannon.png) |
| ![Whirlpool](Docs/screenshots/tile-whirlpool.png) | ![Pause](Docs/screenshots/09-pause-menu.png) |
| ![Settings](Docs/screenshots/02-settings.png) | ![Tile guide](Docs/screenshots/11-tile-guide.png) |
| ![Victory](Docs/screenshots/13-victory.png) | ![Leaderboard](Docs/screenshots/03-leaderboard.png) |

## Download

Get `CircusIslands-Windows.zip` from the [Releases](../../releases) page, unzip it and run `CircusIslands.exe`.

## Project setup

- Unity **6000.0.49f1** with URP
- Scenes: `Assets/Scenes/MainMenu.unity` (start) → `Assets/Scenes/Circus.unity` (race)
- Code: `Assets/Scripts/Core` (UI kit, settings, audio, leaderboard), `Assets/Scripts/Circus` (board, racers, dice, camera, HUD, race rules) and `Assets/Scripts/Menu`
- **Tools → Circus → Setup Project** regenerates the import settings, fonts, materials, animators, the `Resources/CircusAssets` registry and the race scene.
- **Tools → Circus → Build Windows** builds `Build/Windows/CircusIslands.exe`.

### Automated play-test

The build has a scripted QA run that plays through the menu, settings, leaderboard, a 7-racer CPU race, the pause menu and a solo race that lands on every special island. It checks the results and saves screenshots:

```
CircusIslands.exe -circusQA -qaOut C:\some\folder -screen-fullscreen 0 -screen-width 1600 -screen-height 900
```

It exits with code 0 when every check passes. Your own settings and leaderboard are backed up and restored afterwards.

## Credits

Code and design by Edzhons. Art and audio come from the free asset packs included in `Assets` (2D Casual UI, Free UI Click Sound Effects Pack, Casual & Relaxing Game Music, Stylized Sky, Free Stylized Textures, Dice d6, character sprite packs).
