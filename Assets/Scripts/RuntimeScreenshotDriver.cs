using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automated play-test. Only active when the game is started with <c>-circusQA</c> (optionally
/// <c>-qaOut &lt;folder&gt;</c>): it clicks through every screen, steers a Circus race across all special islands,
/// plays scripted Lucky Strip scenarios (every rule and special field) plus a full CPU game, checks the leaderboard
/// tabs and reset, saves screenshots, then restores the player's saved data and quits.
/// Normal players never see it.
/// </summary>
public sealed class RuntimeScreenshotDriver : MonoBehaviour
{
    string outFolder;
    readonly Dictionary<string, byte[]> savedFiles = new Dictionary<string, byte[]>();
    static readonly string[] PrefKeys = { "PlayerCount", "LuckyStripPlayerCount", "SelectedGame", "SelectedCharacter", "PlayerName", "OpponentMode", "MusicTrack", "MusicVolume", "EffectsVolume", "TextureQuality", "GraphicsQuality", "MoveSpeedLevel", "CameraFollow", "ResolutionWidth", "ResolutionHeight", "Fullscreen" };
    int failures;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!GameSettings.IsQaRun) return;
        var go = new GameObject("QA Driver");
        DontDestroyOnLoad(go);
        go.AddComponent<RuntimeScreenshotDriver>();
    }

    void Awake()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-qaOut");
        outFolder = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "QA");
        Directory.CreateDirectory(outFolder);
        BackupUserState();
    }

    IEnumerator Start()
    {
        // Nested test steps run on our own stack (not as Unity sub-coroutines) so an exception anywhere is caught,
        // reported as a failure and still ends the run with the player's data restored.
        var stack = new Stack<IEnumerator>();
        stack.Push(Run());
        while (stack.Count > 0)
        {
            object current;
            try
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception e) { Debug.LogError("QA FAIL (exception): " + e); failures++; break; }
            if (current is IEnumerator nested) { stack.Push(nested); continue; }
            yield return current;
        }
        Debug.Log(failures == 0 ? "QA RESULT: ALL CHECKS PASSED" : "QA RESULT: " + failures + " CHECK(S) FAILED");
        RestoreUserState();
        Application.Quit(failures == 0 ? 0 : 1);
    }

    IEnumerator Run()
    {
        // Known starting state
        PlayerPrefs.SetFloat("MusicVolume", .2f); PlayerPrefs.SetFloat("EffectsVolume", .5f); PlayerPrefs.SetInt("MoveSpeedLevel", 1); PlayerPrefs.SetInt("CameraFollow", 1);
        foreach (var g in BoardGames.All) LeaderboardStore.Clear(g);
        LeaderboardStore.Add(BoardGame.Circus, new LeaderboardStore.Entry { name = "Līga", character = 3, score = 712, seconds = 131, badTiles = 2, turns = 9, racers = 4, cpu = true });
        LeaderboardStore.Add(BoardGame.Circus, new LeaderboardStore.Entry { name = "Oskars", character = 4, score = 655, seconds = 160, badTiles = 3, turns = 10, racers = 3, cpu = true });
        LeaderboardStore.Add(BoardGame.Circus, new LeaderboardStore.Entry { name = "Zita", character = 1, score = 590, seconds = 175, badTiles = 4, turns = 11, racers = 5, cpu = true });
        LeaderboardStore.Add(BoardGame.LuckyStrip, new LeaderboardStore.Entry { name = "Anna", character = 5, score = 1240, seconds = 402, turns = 21, betsWon = 12, badTiles = 2, racers = 4, cpu = true });
        LeaderboardStore.Add(BoardGame.LuckyStrip, new LeaderboardStore.Entry { name = "Jānis", character = 2, score = 980, seconds = 455, turns = 24, betsWon = 9, badTiles = 4, racers = 2, cpu = false });
        BoardGames.Selected = BoardGame.Circus;

        yield return WaitSeconds(1.5f);
        yield return Capture("01-main-menu");

        Click("SettingsButton");
        yield return WaitSeconds(.4f);
        Check(Active("Main Menu Settings/Settings page"), "Main menu settings opens");
        Check(GameObject.Find("Resolution") != null && GameObject.Find("Soundtrack") != null && GameObject.Find("Graphics quality") != null && GameObject.Find("Move speed") != null, "Settings has resolution, soundtrack, graphics quality and move speed");
        yield return Capture("02-settings");
        int track = GameSettings.MusicTrack;
        Click("Soundtrack next");
        Check(GameSettings.MusicTrack == (track + 1) % Mathf.Max(1, GameAudio.TrackCount), "Soundtrack selector switches the song");
        var musicSlider = GameObject.Find("Music volume").GetComponent<Slider>();
        musicSlider.value = .3f;
        Check(Mathf.Approximately(GameSettings.MusicVolume, .3f), "Music volume slider saves the volume");
        Click("Settings back");
        yield return WaitSeconds(.3f);

        Click("LeaderboardButton");
        yield return WaitSeconds(.4f);
        Check(Active("Main Menu Leaderboard/Leaderboard page") && GameObject.Find("Result row 1") != null, "Main menu leaderboard lists saved races");
        Check(GameObject.Find("Leaderboard tab Circus") != null && GameObject.Find("Leaderboard tab LuckyStrip") != null, "Leaderboard has a tab for each board game");
        yield return Capture("03-leaderboard");
        Click("Leaderboard back");
        yield return WaitSeconds(.3f);

        // ── Race 1: four racers with CPU opponents ────────────────────────────
        Click("StartButton");
        yield return WaitSeconds(.6f);
        var selection = FindFirstObjectByType<ChooseCharacterScript>();
        Check(selection != null && selection.characters.Length == 7, "Seven selectable characters");
        Check(GameObject.Find("Game card Circus") != null && GameObject.Find("Game card LuckyStrip") != null, "Character select offers both board games");
        Click("Game card Circus");
        Check(selection.Game == BoardGame.Circus, "Clicking the Circus card selects Circus Islands");
        selection.inputField.GetComponent<TMP_InputField>().text = "";
        selection.Play();
        yield return WaitSeconds(.2f);
        Check(Active("Canvas/Panel/CharacterSelect/Name warning"), "Empty name shows a warning instead of starting");
        selection.inputField.GetComponent<TMP_InputField>().text = "Edgars";
        int expectedCharacter = (PlayerPrefs.GetInt("SelectedCharacter", 0) + 2) % selection.characters.Length; // starts on the last saved pick
        selection.NextCharacter(); selection.NextCharacter();
        selection.SetPlayerCount(7);
        selection.SetHotSeat(false);
        yield return WaitSeconds(.3f);
        yield return Capture("04-character-select");
        selection.Play();
        yield return WaitForScene("Circus");
        yield return WaitSeconds(1.2f);
        yield return Capture("05-race-intro-overview");
        var race = RaceController.Instance;
        Check(race != null && race.Racers.Count == 7, "Race spawns 7 racers");
        Check(race.Racers.Skip(1).All(r => r.cpu) && race.Racers.Select(r => r.name).Distinct().Count() == race.Racers.Count, "Opponents are CPU racers with distinct names");
        Check(race.Racers[0].character == expectedCharacter, "The chosen character is used for the player");
        yield return WaitUntil(() => race.WaitingForHuman, 10f);
        yield return Capture("06-race-your-turn");
        Click("Roll dice");
        yield return WaitSeconds(.5f);
        yield return Capture("07-dice-rolling");
        yield return WaitUntil(() => race.ActiveIndex != 0, 15f);
        Check(race.Racers[0].tile > 0, "Rolling moves the player forward");
        yield return Capture("08-cpu-turn");
        yield return WaitUntil(() => race.WaitingForHuman, 120f);
        Check(race.WaitingForHuman, "CPU racers take their turns and play returns to the player");

        Click("Pause button");
        yield return WaitSeconds(.3f);
        Check(Mathf.Approximately(Time.timeScale, 0f) && Active("Race HUD/Pause menu"), "Pause menu opens and freezes the race");
        yield return Capture("09-pause-menu");
        Click("Pause settings");
        yield return WaitSeconds(.3f);
        yield return Capture("10-pause-settings");
        Click("Settings back");
        yield return WaitSeconds(.2f);
        Click("Pause guide");
        yield return WaitSeconds(.3f);
        yield return Capture("11-tile-guide");
        Click("Guide back");
        yield return WaitSeconds(.2f);
        Click("Pause continue");
        yield return WaitSeconds(.3f);
        Check(Mathf.Approximately(Time.timeScale, 1f), "Continue resumes the race");

        // Dice face mapping check: show each face and screenshot the tray
        var dice = FindFirstObjectByType<DiceRoller>();
        for (int v = 1; v <= 6; v++) { dice.ShowFace(v); yield return WaitSeconds(.15f); yield return Capture("dice-face-" + v, true); }

        Click("Camera button");
        yield return WaitSeconds(1.6f);
        yield return Capture("12-whole-board-camera");

        // Graphics quality: LOW must really switch off shadows, anti-aliasing and post-processing, HIGH restores them.
        var sun = FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
        var camData = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main);
        GameSettings.GraphicsQuality = GraphicsQuality.Low;
        yield return WaitSeconds(.4f);
        Check(sun.shadows == LightShadows.None && !camData.renderPostProcessing && camData.antialiasing == UnityEngine.Rendering.Universal.AntialiasingMode.None
            && QualitySettings.globalTextureMipmapLimit == 2, "LOW graphics turns off shadows, post-processing and anti-aliasing");
        yield return Capture("12b-graphics-low");
        GameSettings.GraphicsQuality = GraphicsQuality.Medium;
        yield return WaitSeconds(.4f);
        Check(sun.shadows == LightShadows.Hard && camData.renderPostProcessing && camData.antialiasing == UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing, "MEDIUM graphics uses hard shadows and FXAA");
        yield return Capture("12c-graphics-medium");
        GameSettings.GraphicsQuality = GraphicsQuality.High;
        yield return WaitSeconds(.4f);
        Check(sun.shadows == LightShadows.Soft && camData.renderPostProcessing && QualitySettings.globalTextureMipmapLimit == 0, "HIGH graphics restores soft shadows and full textures");
        Click("Camera button");
        yield return WaitSeconds(.5f);

        Click("Pause button");
        yield return WaitSeconds(.2f);
        Click("Pause main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.8f);

        // ── Race 2: solo tour of every special island, steered by forced rolls ──
        Click("StartButton");
        yield return WaitSeconds(.5f);
        selection = FindFirstObjectByType<ChooseCharacterScript>();
        selection.inputField.GetComponent<TMP_InputField>().text = "Edgars";
        selection.SetGame(BoardGame.Circus);
        selection.SetPlayerCount(1);
        GameSettings.MoveSpeed = 2;
        selection.Play();
        yield return WaitForScene("Circus");
        race = RaceController.Instance;
        var wanted = new List<TileKind> { TileKind.Cannon, TileKind.Shield, TileKind.Trap, TileKind.Cage, TileKind.Mystery, TileKind.Star, TileKind.Encore, TileKind.Whirlpool };
        var seen = new HashSet<TileKind>();
        int guard = 0;
        while (!race.Finished && guard++ < 60)
        {
            yield return WaitUntil(() => race.WaitingForHuman || race.Finished, 30f);
            if (race.Finished) break;
            var me = race.Racers[0];
            int roll = 6;
            for (int step = 1; step <= 6; step++)
            {
                int t = me.tile + step;
                if (t >= race.Layout.Finish) { roll = step; break; }
                var kind = race.Layout.kinds[t];
                if (wanted.Contains(kind) && !seen.Contains(kind)) { roll = step; break; }
            }
            int landing = Mathf.Min(race.Layout.Finish, me.tile + roll);
            var landingKind = race.Layout.kinds[landing];
            RaceController.QaForcedRolls.Enqueue(roll);
            Click("Roll dice");
            if (wanted.Contains(landingKind) && !seen.Contains(landingKind))
            {
                seen.Add(landingKind);
                yield return WaitUntil(() => race.Racers[0].tile == landing, 12f);
                yield return WaitSeconds(landingKind == TileKind.Cannon || landingKind == TileKind.Whirlpool ? .9f : .6f);
                yield return Capture("tile-" + landingKind.ToString().ToLowerInvariant());
            }
            else yield return WaitSeconds(.2f);
        }
        Check(seen.Count == wanted.Count, "The tour visited every special island (" + string.Join(", ", seen) + ")");
        yield return WaitUntil(() => GameObject.Find("Race HUD/Victory page") != null, 12f);
        yield return WaitSeconds(.8f);
        Check(race.Finished, "The race can be won");
        yield return Capture("13-victory");
        var entries = LeaderboardStore.Load(BoardGame.Circus);
        var entries2 = LeaderboardStore.Load(BoardGame.LuckyStrip);
        Check(entries.Any(e => e.name == "Edgars" && e.turns > 0 && e.seconds > 0), "The winner is saved to the leaderboard with time and turns");
        Check(!entries2.Any(e => e.name == "Edgars"), "A Circus result is not saved on the Lucky Strip leaderboard");
        Check(entries.Any(e => e.name == "Edgars" && e.badTiles > 0), "Bad island visits are counted in the saved result");
        Click("Victory leaderboard");
        yield return WaitSeconds(.4f);
        yield return Capture("14-leaderboard-after-win");
        Click("Leaderboard back");
        yield return WaitSeconds(.2f);
        Click("Victory main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.5f);
        Check(SceneManager.GetActiveScene().name == "MainMenu", "Victory screen returns to the main menu");

        yield return LeaderboardTabsAndReset();
        yield return LuckyStripScenario();
        yield return LuckyStripHotSeat();
        yield return LuckyStripDemoTools();
        yield return CircusDemoTools();
        yield return LuckyStripCpuGame();
    }

    // ── Leaderboard: separate tabs per game, reset with confirmation ──────────
    IEnumerator LeaderboardTabsAndReset()
    {
        Click("LeaderboardButton");
        yield return WaitSeconds(.4f);
        Click("Leaderboard tab LuckyStrip");
        yield return WaitSeconds(.3f);
        Check(RowCount() == 2 && GameObject.Find("Main Menu Leaderboard/Leaderboard page/Headers/Header BETS WON") != null, "Lucky Strip tab shows its own results and a bets won column");
        yield return Capture("15-leaderboard-lucky-strip");
        Click("Leaderboard tab Circus");
        yield return WaitSeconds(.3f);
        int circusRows = RowCount();
        Check(circusRows == Mathf.Min(8, LeaderboardStore.Load(BoardGame.Circus).Count) && GameObject.Find("Main Menu Leaderboard/Leaderboard page/Headers/Header BAD") != null, "Circus tab shows the Circus results");
        Click("Leaderboard tab LuckyStrip");
        yield return WaitSeconds(.3f);
        Click("Leaderboard reset");
        yield return WaitSeconds(.3f);
        Check(Active("Main Menu Leaderboard/Leaderboard page/Reset confirm page"), "Reset asks for confirmation");
        yield return Capture("16-leaderboard-reset-confirm");
        Click("Reset confirm no");
        yield return WaitSeconds(.2f);
        Check(LeaderboardStore.Load(BoardGame.LuckyStrip).Count == 2, "Choosing KEEP THEM keeps the results");
        Click("Leaderboard reset");
        yield return WaitSeconds(.2f);
        Click("Reset confirm yes");
        yield return WaitSeconds(.3f);
        Check(LeaderboardStore.Load(BoardGame.LuckyStrip).Count == 0 && RowCount() == 0 && Active("Main Menu Leaderboard/Leaderboard page/Empty leaderboard"), "Reset deletes the Lucky Strip results");
        Check(LeaderboardStore.Load(BoardGame.Circus).Count > 0, "Resetting one game keeps the other game's results");
        yield return Capture("16b-leaderboard-after-reset");
        Click("Leaderboard back");
        yield return WaitSeconds(.3f);
    }

    static int RowCount()
    {
        var rows = GameObject.Find("Main Menu Leaderboard/Leaderboard page/Rows");
        return rows == null ? -1 : rows.transform.Cast<Transform>().Count(t => t.gameObject.activeSelf && t.name.StartsWith("Result row"));
    }

    IEnumerator OpenSelection(BoardGame game, int players, bool hotSeat)
    {
        Click("StartButton");
        yield return WaitSeconds(.5f);
        var selection = FindFirstObjectByType<ChooseCharacterScript>();
        selection.inputField.GetComponent<TMP_InputField>().text = "Edgars";
        Click("Game card " + game);
        selection.SetPlayerCount(players);
        selection.SetHotSeat(hotSeat);
        yield return WaitSeconds(.3f);
    }

    // ── Lucky Strip: every rule and field, steered with forced dice rolls ─────
    IEnumerator LuckyStripScenario()
    {
        yield return OpenSelection(BoardGame.LuckyStrip, 4, false);
        var selection = FindFirstObjectByType<ChooseCharacterScript>();
        Check(selection.Game == BoardGame.LuckyStrip, "Clicking the Lucky Strip card selects Lucky Strip");
        selection.SetPlayerCount(9);
        Check(GameObject.Find("Player count").GetComponentInChildren<TextMeshProUGUI>().text == "4 PLAYERS", "Lucky Strip allows at most 4 players");
        selection.SetPlayerCount(0);
        Check(GameObject.Find("Player count").GetComponentInChildren<TextMeshProUGUI>().text == "SOLO RUN", "Lucky Strip can be played solo");
        selection.SetPlayerCount(4);
        yield return Capture("17-character-select-lucky-strip");
        LuckyStripController.QaTimeScale = 2f;
        LuckyStripController.QaCpuRoll = 1;
        int chosenCharacter = PlayerPrefs.GetInt("SelectedCharacter", 0);
        selection.Play();
        yield return WaitForScene("LuckyStrip");
        yield return WaitSeconds(.4f);
        var game = LuckyStripController.Instance;
        Check(game != null && game.Players.Count == 4 && game.Players.All(p => p.chips == LuckyStripLayout.StartChips && p.progress == 0), "Lucky Strip starts with 4 players on START with 500 chips each");
        Check(game.Players.Skip(1).All(p => p.cpu) && !game.Players[0].cpu, "Opponents are CPU players");
        Check(game.Players[0].character == chosenCharacter, "The chosen character plays for the player");
        var me = game.Players[0];
        yield return WaitUntil(() => MyRoll(game), 15f);
        Check(Active("Lucky Strip HUD/Bet panel") && game.Stake == 50, "The bet panel opens with a 50 chip bet");
        yield return Capture("18-lucky-strip-start");

        // Bet buttons, hover range, a won bet and the jackpot jump
        Click("Stake up");
        Check(game.Stake == 100, "The + button raises the bet");
        Click("Bet low");
        Check(!game.BetHigh, "LOW can be chosen");
        var lowButton = GameObject.Find("Bet low");
        ExecuteEvents.Execute(lowButton, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
        yield return WaitSeconds(.2f);
        Check(Active("Lucky Strip Board/Range marker 1") && Active("Lucky Strip Board/Range marker 3") && !Active("Lucky Strip Board/Range marker 4"), "Hovering LOW lights up the 3 fields it can reach");
        yield return Capture("19-bet-hover-range");
        ExecuteEvents.Execute(lowButton, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
        LuckyStripController.QaForcedRolls.Enqueue(3);
        Click("Roll dice");
        yield return WaitUntil(() => me.progress == 3, 10f);
        Check(me.chips == 600 && me.betsWon == 1 && me.betsPlaced == 1, "A right LOW guess wins the bet (500 + 100)");
        yield return WaitSeconds(.5f);
        yield return Capture("20-jackpot-jump");
        yield return WaitUntil(() => game.ActiveIndex != 0, 12f);
        Check(me.progress == 3 + LuckyStripLayout.JackpotSteps, "The jackpot jumps 3 fields forward");
        Check(LuckyStripLayout.FieldAt(me.progress) == StripField.Lucky7 && game.ActiveIndex != 0, "A field reached by a jump doesn't trigger (no Lucky 7 roll)");
        yield return CpuTurns(game);

        // No bet, then the slot machine moving 2 fields (without triggering the field it lands on)
        SetBet(game, 0, true);
        Check(game.Stake == 0 && !GameObject.Find("Bet high").GetComponent<Button>().interactable, "With no bet the HIGH/LOW buttons are disabled");
        LuckyStripController.QaForcedRolls.Enqueue(2);
        LuckyStripController.QaForcedSlots.Enqueue(LuckyStripLayout.SlotPrize.Forward2);
        int chipsBefore = me.chips;
        Click("Roll dice");
        yield return WaitUntil(() => Active("Lucky Strip HUD/Slot machine page"), 10f);
        Check(Active("Lucky Strip HUD/Slot machine page") && me.progress == 8, "Landing on the slot machine spins the reels");
        yield return WaitSeconds(.75f);
        yield return Capture("21-slot-machine");
        yield return WaitUntil(() => me.progress == 10 && !game.Busy, 12f);
        Check(me.progress == 10 && me.chips == chipsBefore && me.betsPlaced == 1, "The slot prize moves 2 fields; no bet means no chips change, and the tax field isn't triggered");
        yield return CpuTurns(game);

        // Bust: walk 3 fields back
        game.QaPlace(0, 12);
        LuckyStripController.QaForcedRolls.Enqueue(1);
        Click("Roll dice");
        yield return WaitUntil(() => me.progress == 13, 10f);
        yield return WaitSeconds(.9f);
        yield return Capture("22-bust-walk-back");
        yield return WaitUntil(() => me.progress == 10 && !game.Busy, 10f);
        Check(me.progress == 13 - LuckyStripLayout.BustSteps && me.busts == 1, "Bust walks the player 3 fields back");
        yield return CpuTurns(game);

        // Police raid: skip a turn
        LuckyStripController.QaForcedRolls.Enqueue(6);
        Click("Roll dice");
        yield return WaitUntil(() => me.skipTurns == 1, 10f);
        Check(me.skipTurns == 1 && me.Field == 16, "The police raid locks the player up");
        yield return WaitSeconds(.6f);
        yield return Capture("23-police-raid");
        int turnsBefore = me.turns;
        yield return CpuTurns(game);
        Check(me.skipTurns == 0 && me.turns == turnsBefore + 1, "The locked-up player skipped exactly one turn");

        // Pause menu and rules page
        Click("Pause button");
        yield return WaitSeconds(.3f);
        Check(Mathf.Approximately(Time.timeScale, 0f) && Active("Lucky Strip HUD/Pause menu"), "Lucky Strip pause menu opens and freezes the game");
        yield return Capture("24-lucky-strip-pause");
        Click("Pause guide");
        yield return WaitSeconds(.3f);
        yield return Capture("25-how-to-play");
        Click("Guide back");
        yield return WaitSeconds(.2f);
        Click("Pause leaderboard");
        yield return WaitSeconds(.3f);
        Check(Active("Lucky Strip HUD/Leaderboard page") && FindLeaderboard().Game == BoardGame.LuckyStrip, "The pause menu leaderboard opens on the Lucky Strip tab");
        Click("Leaderboard back");
        yield return WaitSeconds(.2f);
        Click("Pause continue");
        yield return WaitSeconds(.3f);
        Check(Mathf.Approximately(Time.timeScale, 2f), "Continue resumes the game");

        // Lucky 7 gives a second roll, which lands on a slot machine paying 100 chips
        game.QaPlace(0, 17);
        LuckyStripController.QaForcedRolls.Enqueue(1);
        Click("Roll dice");
        yield return WaitUntil(() => me.progress == 18 && MyRoll(game), 12f);
        Check(MyRoll(game) && me.progress == 18, "Lucky 7 gives another roll");
        chipsBefore = me.chips;
        LuckyStripController.QaForcedRolls.Enqueue(1);
        LuckyStripController.QaForcedSlots.Enqueue(LuckyStripLayout.SlotPrize.Chips100);
        Click("Roll dice");
        yield return WaitUntil(() => me.chips == chipsBefore + 100 && !game.Busy, 15f);
        Check(me.chips == chipsBefore + 100 && me.progress == 19, "The slot machine can pay 100 chips");
        yield return CpuTurns(game);

        // A lost HIGH bet, then the cash prize
        SetBet(game, 50, true);
        game.QaPlace(0, 24);
        chipsBefore = me.chips;
        LuckyStripController.QaForcedRolls.Enqueue(1);
        Click("Roll dice");
        yield return WaitUntil(() => me.progress == 25 && !game.Busy, 10f);
        Check(me.chips == chipsBefore - 50 + LuckyStripLayout.CashChips, "A wrong HIGH guess loses the bet and the cash field pays 50 (" + chipsBefore + " → " + me.chips + ")");
        yield return CpuTurns(game);

        // Payday when passing START
        SetBet(game, 0, true);
        game.QaPlace(0, 30);
        chipsBefore = me.chips;
        LuckyStripController.QaForcedRolls.Enqueue(3);
        Click("Roll dice");
        yield return WaitUntil(() => me.progress == 33 && !game.Busy, 10f);
        Check(me.chips == chipsBefore + LuckyStripLayout.Payday && LuckyStripLayout.Lap(me.progress) == 2, "Passing START pays 100 chips and starts lap 2");
        yield return Capture("26-payday");
        yield return CpuTurns(game);

        // Broke: no bet possible
        game.QaSetChips(0, 0);
        yield return WaitSeconds(.1f);
        game.ChangeStake(1);
        Check(game.Stake == 0, "A player with no chips can't bet");
        game.QaSetChips(0, 2000);

        // Finish two laps: VIP bonus, the richest player wins and is saved
        SetBet(game, 0, true);
        game.QaPlace(0, LuckyStripLayout.FinishStep - 2);
        LuckyStripController.QaForcedRolls.Enqueue(2);
        Click("Roll dice");
        yield return WaitUntil(() => game.Finished, 15f);
        Check(me.Finished && me.chips == 2000 + LuckyStripLayout.VipBonus, "Finishing two laps first ends the game with the VIP bonus");
        yield return WaitUntil(() => Active("Lucky Strip HUD/Victory page"), 15f);
        yield return WaitSeconds(.8f);
        yield return Capture("27-lucky-strip-victory");
        var saved = LeaderboardStore.Load(BoardGame.LuckyStrip);
        Check(saved.Count == 1 && saved[0].name == "Edgars" && saved[0].score == me.chips && saved[0].betsWon == me.betsWon && saved[0].badTiles == me.busts && saved[0].turns > 0, "The richest player is saved to the Lucky Strip leaderboard with chips, bets won and turns");
        Check(!LeaderboardStore.Load(BoardGame.Circus).Any(e => e.betsWon > 0), "The Lucky Strip result is not added to the Circus leaderboard");
        Click("Victory leaderboard");
        yield return WaitSeconds(.4f);
        Check(FindLeaderboard().Game == BoardGame.LuckyStrip && GameObject.Find("Lucky Strip HUD/Leaderboard page/Rows/Result row 1") != null, "The victory leaderboard shows the new Lucky Strip result");
        yield return Capture("28-leaderboard-after-lucky-strip");
        Click("Leaderboard back");
        yield return WaitSeconds(.2f);
        LuckyStripController.QaTimeScale = 1f;
        LuckyStripController.QaCpuRoll = 0;
        Click("Victory main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.5f);
    }

    static bool MyRoll(LuckyStripController game) => game.ActiveIndex == 0 && game.WaitingForRoll && !game.Busy;

    /// <summary>Lets the CPU players take their turns until the human player can bet again.</summary>
    IEnumerator CpuTurns(LuckyStripController game)
    {
        yield return WaitUntil(() => !MyRoll(game), 10f);
        yield return WaitUntil(() => MyRoll(game), 90f);
        Check(MyRoll(game), "CPU players took their turns and play returned to the player");
    }

    static void SetBet(LuckyStripController game, int stake, bool high)
    {
        for (int i = 0; i < 6 && game.Stake > stake; i++) game.ChangeStake(-1);
        for (int i = 0; i < 6 && game.Stake < stake; i++) game.ChangeStake(1);
        game.ChooseSide(high);
    }

    static LeaderboardPanel FindLeaderboard() => LuckyStripController.Instance.Leaderboard;

    // ── Lucky Strip: two friends on one PC (hot-seat) ─────────────────────────
    IEnumerator LuckyStripHotSeat()
    {
        yield return OpenSelection(BoardGame.LuckyStrip, 2, true);
        FindFirstObjectByType<ChooseCharacterScript>().Play();
        yield return WaitForScene("LuckyStrip");
        var game = LuckyStripController.Instance;
        Check(game.Players.Count == 2 && game.Players.All(p => !p.cpu), "Hot-seat: both players are human");
        yield return WaitUntil(() => MyRoll(game), 15f);
        LuckyStripController.QaForcedRolls.Enqueue(1);
        Click("Roll dice");
        yield return WaitUntil(() => game.ActiveIndex == 1 && game.WaitingForRoll, 15f);
        Check(game.ActiveIndex == 1 && game.WaitingForRoll && game.Players[0].progress == 1 && Active("Lucky Strip HUD/Bet panel"), "After player 1 moves, player 2 places a bet");
        yield return WaitSeconds(.4f);
        yield return Capture("29-lucky-strip-hot-seat");
        Click("Pause button");
        yield return WaitSeconds(.2f);
        Click("Pause main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.5f);
    }

    // ── Demo tools (F10): show a whole game to an audience in a minute ────────
    IEnumerator LuckyStripDemoTools()
    {
        yield return OpenSelection(BoardGame.LuckyStrip, 3, false);
        FindFirstObjectByType<ChooseCharacterScript>().Play();
        yield return WaitForScene("LuckyStrip");
        var game = LuckyStripController.Instance;
        Check(FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Any(t => t.text == "MOST CHIPS WINS"), "The players card says that the most chips wins");
        yield return WaitUntil(() => MyRoll(game), 15f);
        Check(game.Hud.LeaderIndex == -1, "Nobody gets the leader trophy while everyone has the same chips");

        game.ToggleDemo();
        yield return WaitSeconds(.3f);
        Check(game.Demo.IsOpen && Mathf.Approximately(Time.timeScale, 0f), "F10 opens the demo tools and pauses the game");
        yield return Capture("32-demo-tools");
        Click("Demo 5");
        Check(game.DemoRoll == 5, "Demo tools: picking 5 sets the next roll");
        Click("Demo 5");
        Check(game.DemoRoll == 0, "Demo tools: picking the same value again makes the roll random");
        Click("Demo +1000");
        yield return WaitSeconds(.5f);
        Check(game.Players[0].chips == LuckyStripLayout.StartChips + 1000, "Demo tools: +1000 gives the player chips");
        Check(game.Hud.LeaderIndex == 0 && game.Hud.RowOrder[0] == 0, "The richest player gets the trophy and the top row");
        Click("Demo FINAL LAP");
        int lapStart = LuckyStripLayout.FieldCount * (LuckyStripLayout.Laps - 1);
        Check(game.Players.All(p => p.progress >= lapStart && p.progress < LuckyStripLayout.FinishStep), "Demo tools: FINAL LAP moves everyone to the last lap");
        Check(game.Hud.FinalLapText.Contains("FINAL LAP"), "The final lap banner appears when the leader starts the last lap");
        Click("Demo SLOT");
        var me = game.Players[0];
        Check(game.DemoRoll >= 1 && game.DemoRoll <= 6 && LuckyStripLayout.FieldAt(LuckyStripLayout.FieldIndex(me.progress + game.DemoRoll)) == StripField.Slot,
            "Demo tools: LAND ON sets up a roll that reaches the slot machine");
        Click("Demo 2×");
        Click("Demo close");
        yield return WaitSeconds(.4f);
        Check(!game.Demo.IsOpen && !game.Paused && Mathf.Approximately(Time.timeScale, 2f), "Closing the demo tools resumes the game at the chosen speed");
        yield return Capture("33-final-lap-banner");
        Click("Roll dice");
        yield return WaitUntil(() => game.Hud.SlotOpen, 15f);
        Check(game.Hud.SlotOpen, "The demo roll lands the player on the slot machine");

        // Auto play: the CPU takes the player's turns too
        yield return WaitUntil(() => !game.Busy && !game.Hud.SlotOpen, 20f);
        int turns = me.turns;
        game.ToggleDemo();
        Click("Demo ON: CPU PLAYS FOR YOU");
        Click("Demo close");
        yield return WaitUntil(() => me.turns > turns + 1 || game.Finished, 60f);
        Check(me.turns > turns + 1 || game.Finished, "Auto play takes the player's turns without any clicks");

        // FINISH LINE + a forced 6 ends the game in one roll
        if (!game.Finished)
        {
            game.ToggleDemo();
            Click("Demo OFF");
            Click("Demo 1×");
            Click("Demo close");
            yield return WaitUntil(() => MyRoll(game) || game.Finished, 60f);
        }
        if (!game.Finished)
        {
            game.ToggleDemo();
            Click("Demo FINISH LINE");
            Check(me.progress == LuckyStripLayout.FinishStep - 2 && game.DemoRoll == 6, "Demo tools: FINISH LINE puts the player 2 fields from the end with a 6 ready");
            Check(game.Hud.FinalLapText.Contains("LAST CALL"), "The last call banner appears when someone can finish with one roll");
            Click("Demo close");
            int saved = LeaderboardStore.Load(BoardGame.LuckyStrip).Count;
            Click("Roll dice");
            yield return WaitUntil(() => Active("Lucky Strip HUD/Victory page"), 30f);
            Check(game.Finished && me.Finished && LeaderboardStore.Load(BoardGame.LuckyStrip).Count == saved + 1, "The game ends after the FINISH LINE roll and the result is saved");
            yield return WaitSeconds(.8f);
            yield return Capture("34-demo-finish");
        }
        DemoPanel.Speed = 1f; DemoPanel.AutoPlay = false;
        Click("Victory main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.5f);

        // END NOW from the very first turn
        yield return OpenSelection(BoardGame.LuckyStrip, 2, false);
        FindFirstObjectByType<ChooseCharacterScript>().Play();
        yield return WaitForScene("LuckyStrip");
        game = LuckyStripController.Instance;
        yield return WaitUntil(() => MyRoll(game), 15f);
        game.ToggleDemo();
        Click("Demo END NOW");
        yield return WaitUntil(() => Active("Lucky Strip HUD/Victory page"), 30f);
        Check(game.Finished && game.Players.Count(p => p.Finished) == 1, "Demo tools: END NOW ends the game straight away");
        Click("Victory main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.5f);
    }

    IEnumerator CircusDemoTools()
    {
        yield return OpenSelection(BoardGame.Circus, 3, false);
        FindFirstObjectByType<ChooseCharacterScript>().Play();
        yield return WaitForScene("Circus");
        var race = RaceController.Instance;
        yield return WaitUntil(() => race.WaitingForHuman && race.ActiveIndex == 0, 20f);
        race.ToggleDemo();
        yield return WaitSeconds(.3f);
        Check(race.Demo.IsOpen && Mathf.Approximately(Time.timeScale, 0f), "Circus: F10 opens the demo tools and pauses the race");
        Click("Demo NEAR FINISH");
        Check(race.Racers[0].tile == race.Layout.Finish - 2, "Circus demo tools: NEAR FINISH moves the player next to the finish");
        Click("Demo close");
        yield return WaitSeconds(.3f);
        Click("Roll dice");
        yield return WaitUntil(() => race.Finished, 20f);
        Check(race.Finished && race.Racers[0].tile >= race.Layout.Finish, "Circus: the forced 6 after NEAR FINISH wins the race");
        yield return WaitSeconds(3f);
        Click("Victory main menu");
        yield return WaitForScene("MainMenu");
        yield return WaitSeconds(.5f);
    }

    // ── Lucky Strip: four CPU players play a whole game by themselves ─────────
    IEnumerator LuckyStripCpuGame()
    {
        yield return OpenSelection(BoardGame.LuckyStrip, 4, false);
        LuckyStripController.QaAllCpu = true;
        LuckyStripController.QaTimeScale = 3f;
        GameSettings.MoveSpeed = 3;
        float start = Time.realtimeSinceStartup;
        FindFirstObjectByType<ChooseCharacterScript>().Play();
        yield return WaitForScene("LuckyStrip");
        var game = LuckyStripController.Instance;
        Check(game.Players.All(p => p.cpu), "QA: every player is a CPU");
        yield return WaitSeconds(20f);
        yield return Capture("30-lucky-strip-cpu-game");
        bool chipsValid = true;
        yield return WaitUntil(() =>
        {
            if (game.Players.Any(p => p.chips < 0 || p.progress < 0 || p.progress > LuckyStripLayout.FinishStep)) chipsValid = false;
            return game.Finished;
        }, 600f);
        Check(game.Finished, "A full 4-player CPU game reaches the end (" + Mathf.RoundToInt(Time.realtimeSinceStartup - start) + " s)");
        Check(chipsValid, "Chips never went below 0 and everyone stayed on the board");
        Check(game.Players.Count(p => p.Finished) == 1, "Exactly one player finished the two laps");
        yield return WaitUntil(() => Active("Lucky Strip HUD/Victory page"), 20f);
        yield return WaitSeconds(.8f);
        int best = game.Players.Max(p => p.chips);
        var saved = LeaderboardStore.Load(BoardGame.LuckyStrip);
        Check(saved.Any(e => e.cpu && e.score == best), "The richest CPU is saved to the leaderboard");
        Debug.Log("QA INFO: CPU game: " + string.Join(", ", game.Players.Select(p => p.name + " " + p.chips + " chips, " + p.betsWon + "/" + p.betsPlaced + " bets, " + p.turns + " turns")));
        yield return Capture("31-lucky-strip-cpu-victory");
        LuckyStripController.QaAllCpu = false;
        LuckyStripController.QaTimeScale = 1f;
        Click("Victory main menu");
        yield return WaitForScene("MainMenu");
    }

    // ── helpers ─────────────────────────────────────────────────────────────
    void Click(string name)
    {
        var go = GameObject.Find(name);
        var button = go != null ? go.GetComponent<Button>() : null;
        if (button == null) { Debug.LogError("QA FAIL: button not found: " + name); failures++; return; }
        if (!button.interactable) { Debug.LogError("QA FAIL: button not interactable: " + name); failures++; return; }
        button.onClick.Invoke();
    }

    static bool Active(string path) { var go = GameObject.Find(path); return go != null && go.activeInHierarchy; }

    void Check(bool condition, string description)
    {
        if (condition) Debug.Log("QA PASS: " + description);
        else { Debug.LogError("QA FAIL: " + description); failures++; }
    }

    static IEnumerator WaitSeconds(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

    static IEnumerator WaitUntil(Func<bool> condition, float timeout)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
    }

    IEnumerator WaitForScene(string scene)
    {
        yield return WaitUntil(() => SceneManager.GetActiveScene().name == scene, 15f);
        Check(SceneManager.GetActiveScene().name == scene, "Scene '" + scene + "' loads");
        yield return WaitSeconds(.3f);
    }

    IEnumerator Capture(string name, bool diceOnly = false)
    {
        yield return new WaitForEndOfFrame();
        if (diceOnly)
        {
            var dice = FindFirstObjectByType<DiceRoller>();
            if (dice != null && dice.Texture != null)
            {
                var previous = RenderTexture.active; RenderTexture.active = dice.Texture;
                var tex = new Texture2D(dice.Texture.width, dice.Texture.height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outFolder, name + ".png"), tex.EncodeToPNG());
                Destroy(tex);
            }
            yield break;
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(outFolder, name + ".png"));
        yield return new WaitForSecondsRealtime(.35f);
    }

    void BackupUserState()
    {
        foreach (var file in new[] { LeaderboardStore.FilePath(BoardGame.Circus), LeaderboardStore.FilePath(BoardGame.LuckyStrip), Path.Combine(Application.persistentDataPath, "playerData.json") })
            savedFiles[file] = File.Exists(file) ? File.ReadAllBytes(file) : null;
        savedPrefsSnapshot = PrefKeys.ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? new PrefValue { i = PlayerPrefs.GetInt(k), f = PlayerPrefs.GetFloat(k), s = PlayerPrefs.GetString(k) } : null);
    }

    sealed class PrefValue { public int i; public float f; public string s; }
    Dictionary<string, PrefValue> savedPrefsSnapshot;

    void RestoreUserState()
    {
        foreach (var pair in savedPrefsSnapshot)
        {
            if (pair.Value == null) { PlayerPrefs.DeleteKey(pair.Key); continue; }
            if (!string.IsNullOrEmpty(pair.Value.s)) PlayerPrefs.SetString(pair.Key, pair.Value.s);
            else if (pair.Value.f != 0 && pair.Value.i == 0) PlayerPrefs.SetFloat(pair.Key, pair.Value.f);
            else PlayerPrefs.SetInt(pair.Key, pair.Value.i);
        }
        PlayerPrefs.Save();
        foreach (var pair in savedFiles)
        {
            try { if (pair.Value != null) File.WriteAllBytes(pair.Key, pair.Value); else if (File.Exists(pair.Key)) File.Delete(pair.Key); }
            catch (Exception e) { Debug.LogWarning("QA could not restore " + pair.Key + ": " + e.Message); }
        }
    }
}
