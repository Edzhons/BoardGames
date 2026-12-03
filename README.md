# Circus Islands

Circus Islands is a local multiplayer 2.5D board race made in Unity 6. Players take turns rolling a die and hopping between separated platforms over the water. Land on a star to move forward two islands; land on a trap to move back two. The first racer to the finish wins.

## Play

- Open `Assets/Scenes/MainMenu.unity` and press Play.
- Choose one of seven characters, enter a name, and choose 1–7 players.
- Roll the die when it is your turn. The race camera follows the active character.
- Press **Pause** or **Esc** to continue, open the leaderboard, or adjust settings.
- Settings include screen resolution, music and effects volume, soundtrack selection, texture quality, and character move speed.
- The leaderboard stores the racer name, score, and race time locally. Scores reward faster finishes and fewer total island moves.

## Project

- Unity Editor: `6000.0.49f1`
- Start scene: `Assets/Scenes/MainMenu.unity`
- Race scene: `Assets/Scenes/Circus.unity`
- Main-menu Settings opens a working settings page; the selected character and player count carry into the race.
- Character idle, walk, and emote clips are generated for all seven racers from the included sprite frames. Use **Tools → Circus → Build 2.5D Island Race** to regenerate the race scene and animation controllers.

The assignment PDF is intentionally kept local and is excluded by `.gitignore`.
