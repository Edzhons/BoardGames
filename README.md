# Board Games

**Board Games** is a colourful 2.5D board-game collection made in Unity 6 with two games:

- **Circus Islands**: up to seven racers (1–7) roll a real physics dice and hop across 40 floating circus islands. Human cannons, whirlpools, lion cages and mystery boxes keep the lead changing.
- **Lucky Strip**: 1–4 high rollers walk a neon-lit Las Vegas strip of 32 casino fields. Before every roll you bet chips on HIGH or LOW. Jackpots, slot machines, busts and police raids keep the fortunes changing. Whoever has the most chips when the first player finishes two laps wins.

You choose the game, your character, your name, the number of players and CPU or hot-seat opponents in the character-select screen. Every finished game is saved to that game's own Hall of Fame.

![Lucky Strip](Docs/screenshots/18-lucky-strip-start.png)

## Features

- **Game select menu**: a card with a preview picture for each game. Each game remembers its own player count.
- **Seven animated characters**: Grim Reaper, Fallen Angel, Dark Angel, Golem, Orc, Knight and Ranger. Each has Idle, Walk, Emote (cheer) and Hurt animations, in the menu and on both boards.
- **Single player against CPU bots, or hot-seat multiplayer** on one computer.
- **Physics dice**: a real 3D dice is thrown in a felt tray and the number you see is the number you move.
- **Animations**: players hop field by field, fly through the air on a jackpot, walk backwards when they go bust, get locked in a cage by the police, and the slot machine spins its reels.
- **Cursor effects**: a custom cursor that changes over fields and players, a glowing ring on the hovered field, tooltips for every field and player, and glowing rings on the fields a bet can reach when you hover **HIGH** or **LOW**.
- **Pause menu** with Continue, Leaderboard, Settings, Guide, Restart and Main menu.
- **Settings** (saved between sessions):
  - resolution and fullscreen/windowed
  - music volume and sound-effects volume
  - soundtrack (5 songs)
  - graphics quality (LOW / MEDIUM / HIGH: texture resolution, shadows, anti-aliasing, bloom and post-processing, particle amount)
  - move speed
  - camera mode (follow player / whole board)
- **Hall of Fame** with a tab for each game, medals for the top three, and a **RESET** button (with a confirmation) that clears only the selected game's results.
- **Latvian letters** (ā, č, ē, ģ, ī, ķ, ļ, ņ, š, ū, ž) work everywhere: the whole UI uses the Baloo 2 font.
- Sound effects for UI clicks, dice, hops, chips, the slot machine, police sirens, jackpots, busts and the victory fanfare.

## Lucky Strip

### Rules

**The player with the most chips wins.** The game ends as soon as someone finishes 2 laps, so the laps are the clock and the bets are how you win.

- Everyone starts on **START** with **500 chips**.
- Every turn you first **bet**: choose 0, 25, 50, 100 or 200 chips and **HIGH (4–6)** or **LOW (1–3)**. Then roll. A right guess wins your bet, a wrong one loses it.
- You then move as many fields as the dice shows, clockwise around the board.
- Passing **START** pays **+100 chips** (payday).
- The first player to finish **2 laps** ends the game and gets the **VIP bonus of +200 chips**. Then the player with the **most chips wins** (on a tie, the one further along).
- The players card is sorted by chips and the current leader has a trophy. A **FINAL LAP** banner appears when the leader starts the last lap, and **LAST CALL** when someone can finish with one roll.
- Players with no chips left can still play, but can't bet.

### Fields

| Field | Effect |
| --- | --- |
| 💎 Jackpot | Jump 3 fields forward |
| 7 Lucky 7 | Roll again |
| 🎰 Slot machine | Spin the reels: move 2 or 4 forward, win 100 chips, the 7-7-7 mega jackpot (+300), or lose: 2 fields back / −50 chips |
| 🪙 Cash prize | +50 chips |
| ✖ Bust *(bad)* | Walk 3 fields back |
| 🚓 Police raid *(bad)* | Skip your next turn |
| ➖ House tax *(bad)* | Pay 50 chips |

Field effects don't chain: a jackpot jump or slot-machine move doesn't trigger the field it lands on.

### Score

The Hall of Fame score is the winner's chips at the end of the game.

## Circus Islands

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

The first racer to reach the **FINISH** gate on island 39 wins.

```
score = 1000 − 2 × seconds − 75 × bad islands − 10 × turns   (minimum 50)
```

## Controls

| Key | Action |
| --- | --- |
| Space / Enter or the **ROLL!** button | Roll the dice |
| ← / → (or A / D) | Lower / raise the bet (Lucky Strip) |
| ↑ / ↓ (or W / S) | Bet HIGH / LOW (Lucky Strip) |
| C | Follow player / whole board camera |
| Tab / H | Field guide / how to play |
| Esc | Pause menu (or close the open page) |

Hover over any field or player to see what it does.

### Demo tools (F10)

To show a game to an audience without playing for several minutes, press **F10** during a game. This hidden panel isn't listed in the in-game hints. The game waits while it's open, and F10 or Esc closes it.

| Tool | What it does |
| --- | --- |
| Next roll 1–6 (or keys 1–6) | The next dice roll shows this number |
| Land on *(Lucky Strip)* | Sets up the next roll so the current player lands on a Jackpot, Lucky 7, slot machine, cash, bust, police or tax field |
| Chips *(Lucky Strip)* | +100, −100 or +1000 chips for the current player |
| Jump to | Final lap / halfway (everyone or the current player), the finish line (2 fields from the end with a 6 ready), or **END NOW** |
| Speed | Play at 1×, 2× or 4× speed |
| Auto play | The CPU bets and rolls for you too |

A quick demo: press F10, choose **FINAL LAP**, close the panel and play a round, then press F10, choose **FINISH LINE** and roll.

## Results

Results are saved per game in `circusResults.json` and `luckyStripResults.json` in Unity's persistent data folder (`%USERPROFILE%\AppData\LocalLow\Edzhons\Board Games`). Results from the older *Circus Islands* version are copied over automatically the first time.

## Screenshots

| | |
| --- | --- |
| ![Main menu](Docs/screenshots/01-main-menu.png) | ![Game select](Docs/screenshots/17-character-select-lucky-strip.png) |
| ![Bet range](Docs/screenshots/19-bet-hover-range.png) | ![Jackpot jump](Docs/screenshots/20-jackpot-jump.png) |
| ![Slot machine](Docs/screenshots/21-slot-machine.png) | ![Police raid](Docs/screenshots/23-police-raid.png) |
| ![Lucky Strip victory](Docs/screenshots/27-lucky-strip-victory.png) | ![Leaderboard tabs](Docs/screenshots/15-leaderboard-lucky-strip.png) |
| ![Reset results](Docs/screenshots/16-leaderboard-reset-confirm.png) | ![How to play](Docs/screenshots/25-how-to-play.png) |
| ![Circus Islands race](Docs/screenshots/05-race-intro-overview.png) | ![Settings](Docs/screenshots/02-settings.png) |
| ![Final lap banner](Docs/screenshots/33-final-lap-banner.png) | ![Demo tools](Docs/screenshots/32-demo-tools.png) |

## Download

Get `BoardGames-Windows.zip` from the [Releases](../../releases) page, unzip it and run `BoardGames.exe`.

## Project setup

- Unity **6000.0.49f1** with URP
- Scenes: `Assets/Scenes/MainMenu.unity` (start) → `Assets/Scenes/Circus.unity` or `Assets/Scenes/LuckyStrip.unity`
- Code:
  - `Assets/Scripts/Core`: UI kit, shared HUD widgets, settings, audio, game list and the leaderboard
  - `Assets/Scripts/Circus`: Circus Islands board, racers, dice, camera, HUD and race rules
  - `Assets/Scripts/LuckyStrip`: Lucky Strip layout, board, camera, HUD and game rules
  - `Assets/Scripts/Menu`: main menu and game/character select
- **Tools → Board Games → Setup Project** regenerates the import settings, fonts, materials, animators, the `Resources/CircusAssets` registry and both game scenes.
- **Tools → Board Games → Build Windows** builds `Build/Windows/BoardGames.exe`.

### Automated play-test

The build has a scripted QA run. It plays through the menu, settings, both leaderboard tabs and the reset, a 7-racer Circus race, a solo race over every special island, Lucky Strip games: a scripted one that tests every bet, rule and field, a hot-seat game, the demo tools in both games, and a full 4-CPU game. It checks the results and saves screenshots:

```
BoardGames.exe -circusQA -qaOut C:\some\folder -screen-fullscreen 0 -screen-width 1600 -screen-height 900
```

It exits with code 0 when every check passes. Your own settings and leaderboards are backed up and restored afterwards.

## Credits

Code and design by Edzhons. Art and audio come from the free asset packs included in `Assets` (2D Casual UI, Free UI Click Sound Effects Pack, Casual & Relaxing Game Music, Stylized Sky, Free Stylized Textures, Dice d6, character sprite packs). The Baloo 2 font is by Ek Type, under the SIL Open Font License (`Assets/Fonts/Baloo 2/OFL.txt`).
