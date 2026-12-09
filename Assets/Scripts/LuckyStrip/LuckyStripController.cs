using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs a game of Lucky Strip for 1–4 players: board, players, dice, bets, the special fields, the slot machine,
/// CPU opponents or hot-seat friends, pause menu, victory and saving the result to the Hall of Fame.
///
/// Every turn the player bets chips on HIGH (4–6) or LOW (1–3), then rolls. A right guess wins the bet, a wrong one
/// loses it, and the player moves the rolled number of fields. Passing START pays +100 chips. The first player to
/// finish two laps ends the game and gets the VIP bonus; whoever has the most chips then wins.
/// </summary>
public sealed class LuckyStripController : MonoBehaviour
{
    public sealed class Player
    {
        public string name;
        public int character, seat;
        public Color color;
        public bool cpu;
        public int progress, chips = LuckyStripLayout.StartChips, paidLaps;
        public int skipTurns, turns, betsWon, betsPlaced, busts;
        public int lastStake = 50;
        public RacerView view;
        public bool Finished => progress >= LuckyStripLayout.FinishStep;
        public int Field => LuckyStripLayout.FieldIndex(progress);
    }

    /// <summary>QA runs can queue dice values and slot prizes, make every player a CPU and speed the game up.</summary>
    public static readonly Queue<int> QaForcedRolls = new Queue<int>();
    public static readonly Queue<LuckyStripLayout.SlotPrize> QaForcedSlots = new Queue<LuckyStripLayout.SlotPrize>();
    public static bool QaAllCpu;
    /// <summary>When above 0, CPU players always roll this number (scripted tests keep them out of the way).</summary>
    public static int QaCpuRoll;
    public static float QaTimeScale = 1f;
    public static LuckyStripController Instance { get; private set; }

    LuckyStripBoard board;
    DiceRoller dice;
    LuckyStripCamera cameraRig;
    LuckyStripHud hud;
    SettingsPanel settingsPanel;
    LeaderboardPanel leaderboardPanel;
    PauseMenu pauseMenu;
    readonly List<Player> players = new List<Player>();
    int active, stakeIndex = 2, lastRank;
    bool betHigh = true, waitingForRoll, busy, paused, finished, rollRequested;
    float gameTime;
    Player hoveredPlayer;
    int hoveredField = -1;
    DemoPanel demo;
    int demoRoll;
    bool demoEnd, finalLapShown, lastCallShown;
    bool? hoveredBet;

    public IReadOnlyList<Player> Players => players;
    public int ActiveIndex => active;
    public bool WaitingForRoll => waitingForRoll;
    public bool Busy => busy;
    public bool Finished => finished;
    public bool Paused => paused;
    public int Stake => LuckyStripLayout.Stakes[stakeIndex];
    public bool BetHigh => betHigh;
    public LeaderboardPanel Leaderboard => leaderboardPanel;
    public LuckyStripHud Hud => hud;
    public DemoPanel Demo => demo;
    public int DemoRoll => demoRoll;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; Time.timeScale = 1f; WorldKit.ClearCache(); }

    float NormalTimeScale => Mathf.Max(.1f, QaTimeScale) * DemoPanel.Speed;

    void Start()
    {
        Time.timeScale = NormalTimeScale;
        GameAudio.EnsureMusic();
        CircusAssets.SetCursor(CircusAssets.Get.cursorDefault);
        CreatePlayers();

        board = new LuckyStripBoard();
        board.Build();
        SetupLighting();
        dice = DiceRoller.Create();

        var cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); cam.tag = "MainCamera"; }
        cam.cullingMask &= ~(1 << DiceRoller.Layer);
        cameraRig = cam.GetComponent<LuckyStripCamera>();
        if (cameraRig == null) cameraRig = cam.gameObject.AddComponent<LuckyStripCamera>();
        cameraRig.Init(cam);

        SpawnPlayers();

        hud = new LuckyStripHud(this);
        hud.Build(players, dice.Texture, RequestRoll, TogglePause, ToggleCamera, OpenGuide, ChangeStake, ChooseSide);
        hud.OnPlayAgain = Restart;
        hud.OnLeaderboard = () => leaderboardPanel.Open(BoardGame.LuckyStrip, lastRank);
        hud.OnMainMenu = ReturnToMenu;
        hud.OnBetHover = side => hoveredBet = side;
        settingsPanel = new SettingsPanel(hud.Canvas.transform, () => { if (paused) pauseMenu.Show(true); });
        leaderboardPanel = new LeaderboardPanel(hud.Canvas.transform, () => { if (paused) pauseMenu.Show(true); });
        pauseMenu = new PauseMenu(hud.Canvas.transform, "HOW TO PLAY", "RESTART GAME", TogglePause,
            () => leaderboardPanel.Open(BoardGame.LuckyStrip), settingsPanel.Open,
            () => hud.OpenGuide(() => { if (paused) pauseMenu.Show(true); }), Restart, ReturnToMenu);
        BuildDemoPanel();
        RefreshHud();
        GraphicsQuality.Apply(); // the sun, camera and sparkles were created in code after the scene loaded
        StartCoroutine(GameLoop());
    }

    void SetupLighting()
    {
        var A = CircusAssets.Get;
        var sky = A.skyboxSunset != null ? A.skyboxSunset : A.skybox;
        if (sky != null) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(120, 96, 170, 255);
        RenderSettings.ambientEquatorColor = new Color32(150, 100, 140, 255);
        RenderSettings.ambientGroundColor = new Color32(50, 36, 60, 255);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color32(70, 40, 90, 255);
        RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 120f;
        var sun = FindFirstObjectByType<Light>();
        if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color32(255, 200, 220, 255);
        sun.intensity = 1.05f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .65f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    // ── Players ────────────────────────────────────────────────────────────────
    void CreatePlayers()
    {
        var A = CircusAssets.Get;
        int characterCount = Mathf.Max(1, A.characters.Length);
        int count = BoardGames.PlayerCount(BoardGame.LuckyStrip);
        int chosen = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter", 0), 0, characterCount - 1);
        bool cpuOpponents = PlayerPrefs.GetInt("OpponentMode", 0) == 0;
        string playerName = PlayerPrefs.GetString("PlayerName", "Player");
        if (string.IsNullOrWhiteSpace(playerName)) playerName = "Player";

        var names = LoadNames().Where(n => !string.Equals(n, playerName, StringComparison.OrdinalIgnoreCase)).OrderBy(_ => UnityEngine.Random.value).ToList();
        var otherCharacters = Enumerable.Range(0, characterCount).Where(c => c != chosen).OrderBy(_ => UnityEngine.Random.value).ToList();
        if (otherCharacters.Count == 0) otherCharacters.Add(chosen);
        for (int i = 0; i < count; i++)
        {
            players.Add(new Player
            {
                name = i == 0 ? playerName : (i - 1 < names.Count ? names[i - 1] : "Player " + (i + 1)),
                character = i == 0 ? chosen : otherCharacters[(i - 1) % otherCharacters.Count],
                seat = i,
                color = LuckyStripLayout.SeatColors[i],
                cpu = QaAllCpu || (i > 0 && cpuOpponents)
            });
        }
    }

    static List<string> LoadNames()
    {
        var asset = Resources.Load<TextAsset>("playerNames");
        if (asset == null) return new List<string>();
        return asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList();
    }

    void SpawnPlayers()
    {
        var parent = new GameObject("Players").transform;
        foreach (var p in players)
        {
            p.view = RacerView.Create(p.name, p.character, p.color, parent, .78f);
            p.view.name = "Player " + (p.seat + 1) + " " + p.name;
            var collider = p.view.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, .6f, 0); collider.size = new Vector3(.8f, 1.3f, .8f);
            p.view.gameObject.AddComponent<StripPlayerTag>().player = p;
        }
        foreach (var p in players) p.view.transform.position = StandPosition(p);
    }

    // ── Positions ──────────────────────────────────────────────────────────────
    static Vector3 Anchor(int progress) => LuckyStripBoard.Top(LuckyStripLayout.FieldIndex(Mathf.Min(progress, LuckyStripLayout.FinishStep)));

    /// <summary>Where a player stands, fanned out when several share a field.</summary>
    Vector3 StandPosition(Player p)
    {
        Vector3 anchor = Anchor(p.progress);
        var sharing = players.Where(o => o.Field == p.Field).ToList();
        if (sharing.Count <= 1) return anchor;
        int slot = sharing.IndexOf(p);
        float angle = slot / (float)sharing.Count * Mathf.PI * 2f + Mathf.PI * .75f;
        float radius = sharing.Count == 2 ? .3f : .42f;
        return anchor + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
    }

    IEnumerator SettleAll(Player mover)
    {
        float t = 0;
        var starts = players.ToDictionary(o => o, o => o.view.transform.position);
        while (t < 1f)
        {
            t += Time.deltaTime / .2f;
            foreach (var o in players)
                if (o != mover) o.view.transform.position = Vector3.Lerp(starts[o], StandPosition(o), Mathf.Clamp01(t));
            yield return null;
        }
        foreach (var o in players) o.view.transform.position = StandPosition(o);
    }

    // ── Frame update: timer, keys, hover ───────────────────────────────────────
    void Update()
    {
        if (!finished && !paused) gameTime += Time.deltaTime / NormalTimeScale;
        hud?.SetTimer(gameTime);
        HandleKeys();
        UpdateHover();
        UpdateBadges();
    }

    void HandleKeys()
    {
        if (Input.GetKeyDown(DemoPanel.Hotkey)) ToggleDemo();
        if (demo.IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) demo.Close();
            for (int n = 1; n <= 6; n++) if (Input.GetKeyDown(KeyCode.Alpha0 + n)) { SetDemoRoll(n); }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel.IsOpen) settingsPanel.Close();
            else if (leaderboardPanel.IsOpen) leaderboardPanel.Close();
            else if (hud.GuideOpen) hud.CloseGuide();
            else if (!finished) TogglePause();
        }
        if (paused || finished) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) RequestRoll();
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) ChangeStake(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) ChangeStake(1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) ChooseSide(true);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) ChooseSide(false);
        if (Input.GetKeyDown(KeyCode.C)) ToggleCamera();
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.H)) OpenGuide();
    }

    void UpdateHover()
    {
        if (paused || finished || hud == null) { ClearHover(); return; }

        // Over HIGH / LOW: light up every field that bet could reach
        if (hoveredBet.HasValue && waitingForRoll)
        {
            var p = players[active];
            int from = hoveredBet.Value ? 4 : 1;
            board.ShowRange(Enumerable.Range(from, 3).Select(r => LuckyStripLayout.FieldIndex(Mathf.Min(p.progress + r, LuckyStripLayout.FinishStep))).ToList());
        }
        else board.ShowRange(null);

        Player player = null; int field = -1;
        var cam = Camera.main;
        bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (cam != null && !overUi && Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out var hit, 300f, ~(1 << DiceRoller.Layer)))
        {
            var tag = hit.collider.GetComponent<StripPlayerTag>();
            if (tag != null) player = tag.player;
            else
            {
                var fieldTag = hit.collider.GetComponentInParent<StripFieldTag>();
                if (fieldTag != null) field = fieldTag.index;
            }
        }
        if (player == hoveredPlayer && field == hoveredField) return;

        if (hoveredPlayer != null) hoveredPlayer.view.SetHovered(false);
        bool had = hoveredPlayer != null || hoveredField >= 0;
        hoveredPlayer = player; hoveredField = field;
        board.ShowHover(field);
        if (player != null)
        {
            player.view.SetHovered(true);
            hud.ShowPlayerTooltip(player);
        }
        else if (field >= 0) hud.ShowFieldTooltip(field);
        else hud.HideTooltip();

        bool has = player != null || field >= 0;
        if (has && !had) { CircusAssets.SetCursor(CircusAssets.Get.cursorHover); GameAudio.Hover(); }
        else if (!has && had) CircusAssets.SetCursor(CircusAssets.Get.cursorDefault);
        else if (has) GameAudio.Hover();
    }

    void ClearHover()
    {
        if (hoveredPlayer != null) { hoveredPlayer.view.SetHovered(false); hoveredPlayer = null; }
        if (hoveredField >= 0) CircusAssets.SetCursor(CircusAssets.Get.cursorDefault);
        hoveredField = -1;
        board?.ShowHover(-1);
        board?.ShowRange(null);
        hud?.HideTooltip();
    }

    /// <summary>Badges shrink away while a player stands on their field.</summary>
    void UpdateBadges()
    {
        if (board == null) return;
        foreach (var pair in board.badges)
        {
            bool occupied = players.Any(p => p.Field == pair.Key);
            float target = occupied ? 0f : 1f;
            pair.Value.localScale = Vector3.one * Mathf.MoveTowards(pair.Value.localScale.x, target, Time.deltaTime * 5f);
        }
    }

    // ── Turn loop ──────────────────────────────────────────────────────────────
    IEnumerator GameLoop()
    {
        var A = CircusAssets.Get;
        cameraRig.ShowBoard();
        hud.SetBanner("PLACE YOUR BETS!");
        hud.Toast(A.iconCoin, UiColor.Yellow, "MOST CHIPS WINS!", "Bet on HIGH or LOW, then roll. The game ends when someone finishes " + LuckyStripLayout.Laps + " laps.", 3.2f);
        hud.SetRollState(false, "");
        yield return new WaitForSeconds(2.4f);

        while (!finished)
        {
            if (demoEnd) { yield return DemoFinish(); yield break; }
            var player = players[active];
            SetActivePlayer(player);
            yield return new WaitForSeconds(.3f);

            if (player.skipTurns > 0)
            {
                player.skipTurns--;
                player.view.SetCaged(false);
                hud.Toast(A.iconLock, UiColor.Blue, player.name.ToUpperInvariant() + " IS IN JAIL!", "The police raid keeps them out of this turn.");
                GameAudio.Play(A.siren != null ? A.siren : A.bad, .6f);
                RefreshHud();
                yield return new WaitForSeconds(1.5f);
                NextPlayer();
                continue;
            }

            player.turns++;
            bool rollAgain = true;
            int bonusRolls = 0;
            while (rollAgain && !finished)
            {
                rollAgain = false;
                yield return BetAndWait(player);
                if (demoEnd) { yield return DemoFinish(); yield break; }
                busy = true;
                hud.ClearDiceResult();
                hud.SetRollState(false, player.cpu ? player.name + " rolls..." : "Rolling...");
                int stake = Stake;
                bool high = betHigh;
                int forced = demoRoll > 0 ? demoRoll : player.cpu ? Mathf.Max(0, QaCpuRoll) : QaForcedRolls.Count > 0 ? QaForcedRolls.Dequeue() : 0;
                demoRoll = 0;
                int roll = 0;
                yield return dice.Roll(v => roll = v, forced);
                hud.ShowDiceResult(roll);
                hud.ShowBet(false);
                yield return SettleBet(player, stake, high, roll);
                yield return MovePlayer(player, roll, r => rollAgain = r);
                RefreshHud();
                if (player.Finished) { yield return Finish(player); yield break; }
                busy = false;
                if (rollAgain && ++bonusRolls <= 3)
                {
                    hud.Toast(LuckyStripLayout.Icon(StripField.Lucky7), UiColor.Teal, "LUCKY 7!", player.name + " rolls again.", 1.4f);
                    yield return new WaitForSeconds(.6f);
                }
                else rollAgain = false;
            }
            busy = false;
            yield return new WaitForSeconds(.4f);
            NextPlayer();
        }
    }

    void SetActivePlayer(Player player)
    {
        foreach (var p in players) p.view.SetActive(p == player);
        cameraRig.ShowBoard();
        hud.SetTurn(player);
        RefreshHud();
    }

    void NextPlayer() => active = (active + 1) % players.Count;

    /// <summary>Highest stake index the player can afford.</summary>
    static int MaxStakeIndex(Player p)
    {
        int best = 0;
        for (int i = 0; i < LuckyStripLayout.Stakes.Length; i++) if (LuckyStripLayout.Stakes[i] <= p.chips) best = i;
        return best;
    }

    IEnumerator BetAndWait(Player player)
    {
        rollRequested = false;
        int remembered = Array.IndexOf(LuckyStripLayout.Stakes, player.lastStake);
        stakeIndex = Mathf.Clamp(remembered < 0 ? 2 : remembered, 0, MaxStakeIndex(player));
        if (!player.cpu && !DemoPanel.AutoPlay)
        {
            hud.ShowBet(true);
            hud.SetBet(Stake, betHigh, player.chips, true);
            waitingForRoll = true;
            bool hotSeat = players.Count(p => !p.cpu) > 1;
            hud.SetRollState(true, hotSeat ? player.name + ", your bet!" : "Your bet!");
            // Auto play can be switched on from the demo tools while a human is deciding
            while (!rollRequested && !demoEnd && !DemoPanel.AutoPlay) yield return null;
            waitingForRoll = false;
            hoveredBet = null;
            hud.SetRollState(false, "");
            if (rollRequested || demoEnd) { player.lastStake = Stake; yield break; }
        }
        if (demoEnd) yield break;
        CpuBet(player);
        hud.ShowBet(true);
        hud.SetBet(Stake, betHigh, player.chips, false);
        hud.SetRollState(false, player.name + (player.cpu ? "" : " (auto)") + " places a bet...");
        yield return new WaitForSeconds(GameSettings.MoveSpeed >= 3 ? .35f : .9f);
        while (paused) yield return null;
    }

    /// <summary>The CPU bets more when it is rich or behind in the race, and sometimes skips betting.</summary>
    void CpuBet(Player p)
    {
        int max = MaxStakeIndex(p);
        float r = UnityEngine.Random.value;
        int index = r < .12f ? 0 : r < .45f ? 1 : r < .8f ? 2 : r < .95f ? 3 : 4;
        if (p.chips > 900 && index < 3) index++;
        stakeIndex = Mathf.Min(index, max);
        betHigh = UnityEngine.Random.value < .5f;
    }

    public void RequestRoll()
    {
        if (waitingForRoll && !busy && !paused && !finished) rollRequested = true;
    }

    public void ChangeStake(int delta)
    {
        if (!waitingForRoll || paused || finished) return;
        var p = players[active];
        int next = Mathf.Clamp(stakeIndex + delta, 0, MaxStakeIndex(p));
        if (next == stakeIndex) { GameAudio.Play(CircusAssets.Get.back, .5f); return; }
        stakeIndex = next;
        GameAudio.Play(CircusAssets.Get.chips != null ? CircusAssets.Get.chips : CircusAssets.Get.coin, .6f);
        hud.SetBet(Stake, betHigh, p.chips, true);
        hud.PunchStake();
    }

    public void ChooseSide(bool high)
    {
        if (!waitingForRoll || paused || finished || Stake == 0) return;
        betHigh = high;
        GameAudio.Click();
        hud.SetBet(Stake, betHigh, players[active].chips, true);
    }

    IEnumerator SettleBet(Player player, int stake, bool high, int roll)
    {
        if (stake <= 0) yield break;
        var A = CircusAssets.Get;
        player.betsPlaced++;
        bool won = (roll >= 4) == high;
        Vector3 head = player.view.transform.position + Vector3.up * 1.6f;
        if (won)
        {
            player.betsWon++;
            AddChips(player, stake);
            GameAudio.Play(A.coin, 1f);
            RaceFx.Burst(head, new Color32(255, 220, 80, 255), Color.white, 30, 3.5f, .18f);
            hud.Toast(A.iconCoin, UiColor.Green, "BET WON!", player.name + " guessed " + (high ? "HIGH" : "LOW") + " and wins " + stake + " chips.", 1.6f);
        }
        else
        {
            AddChips(player, -stake);
            GameAudio.Play(A.bad, .7f);
            hud.Toast(A.iconCross, UiColor.Red, "BET LOST", "A " + roll + " is " + (roll >= 4 ? "HIGH" : "LOW") + ". " + player.name + " loses " + stake + " chips.", 1.6f);
        }
        yield return new WaitForSeconds(.7f);
    }

    void AddChips(Player p, int amount)
    {
        int before = p.chips;
        p.chips = Mathf.Max(0, p.chips + amount);
        int change = p.chips - before;
        if (change == 0) return;
        RaceFx.Popup(this, p.view.transform.position + Vector3.up * 1.9f, (change > 0 ? "+" : "−") + Mathf.Abs(change), change > 0 ? new Color32(255, 230, 90, 255) : new Color32(255, 110, 110, 255));
        RefreshHud();
        hud.PunchChips(players.IndexOf(p));
    }

    // ── Moving ─────────────────────────────────────────────────────────────────
    IEnumerator StepForward(Player p, int steps, float hopHeight = .55f)
    {
        for (int s = 0; s < steps && !p.Finished; s++)
        {
            p.progress++;
            GameAudio.Play(CircusAssets.Get.hop, .5f, .12f);
            yield return p.view.Hop(Anchor(p.progress), GameSettings.HopDuration, hopHeight);
            yield return CheckPayday(p);
        }
    }

    IEnumerator StepBack(Player p, int steps)
    {
        for (int s = 0; s < steps && p.progress > 0; s++)
        {
            p.progress--;
            yield return p.view.Hop(Anchor(p.progress), GameSettings.HopDuration * 1.15f, .18f, true);
        }
        p.view.StopWalking();
    }

    /// <summary>Passing START pays the payday (the finish pays the VIP bonus instead).</summary>
    IEnumerator CheckPayday(Player p)
    {
        int laps = p.progress / LuckyStripLayout.FieldCount;
        if (laps <= p.paidLaps || p.Finished) yield break;
        p.paidLaps = laps;
        var A = CircusAssets.Get;
        AddChips(p, LuckyStripLayout.Payday);
        GameAudio.Play(A.good, .9f);
        RaceFx.Burst(p.view.transform.position + Vector3.up, new Color32(255, 220, 80, 255), new Color32(255, 140, 60, 255), 36, 4f);
        hud.Toast(A.iconFlag, UiColor.Orange, "PAYDAY!", p.name + " passes START: +" + LuckyStripLayout.Payday + " chips and starts the final lap.", 1.6f);
        yield return new WaitForSeconds(.3f);
    }

    IEnumerator MovePlayer(Player p, int roll, Action<bool> setRollAgain)
    {
        foreach (var o in players) o.view.SetActive(o == p);
        cameraRig.Follow(p.view.transform);
        yield return StepForward(p, roll);
        p.view.StopWalking();
        bool again = false;
        if (!p.Finished) yield return ApplyField(p, r => again = r);
        yield return SettleAll(p);
        p.view.transform.position = StandPosition(p);
        cameraRig.ShowBoard();
        setRollAgain(again);
    }

    /// <summary>The field under a player who just landed. Moves caused by a field don't trigger another field.</summary>
    IEnumerator ApplyField(Player p, Action<bool> setRollAgain)
    {
        var A = CircusAssets.Get;
        var kind = LuckyStripLayout.FieldAt(p.Field);
        Vector3 here = p.view.transform.position;
        switch (kind)
        {
            case StripField.Jackpot:
                hud.Toast(LuckyStripLayout.Icon(kind), UiColor.Green, "JACKPOT!", p.name + " hits it big and jumps " + LuckyStripLayout.JackpotSteps + " fields ahead!");
                GameAudio.Play(A.boing != null ? A.boing : A.good, 1f);
                RaceFx.Burst(here + Vector3.up * .4f, new Color32(255, 220, 80, 255), new Color32(140, 255, 150, 255), 40, 4.5f);
                yield return new WaitForSeconds(.3f);
                {
                    int target = Mathf.Min(LuckyStripLayout.FinishStep, p.progress + LuckyStripLayout.JackpotSteps);
                    int before = p.progress;
                    p.progress = target;
                    cameraRig.SetSnappy(true);
                    yield return p.view.Fly(Anchor(p.progress), .9f, 3f);
                    cameraRig.SetSnappy(false);
                    if (p.progress / LuckyStripLayout.FieldCount > before / LuckyStripLayout.FieldCount) yield return CheckPayday(p);
                }
                p.view.Cheer();
                break;
            case StripField.Lucky7:
                GameAudio.Play(A.good, 1f);
                RaceFx.Burst(here + Vector3.up * .6f, new Color32(90, 230, 230, 255), Color.white, 30, 3.5f);
                p.view.Cheer();
                setRollAgain(true);
                yield return new WaitForSeconds(.5f);
                break;
            case StripField.Bust:
                p.busts++;
                hud.Toast(LuckyStripLayout.Icon(kind), UiColor.Red, "BUST!", p.name + " went bust and walks " + LuckyStripLayout.BustSteps + " fields back.");
                GameAudio.Play(A.slip != null ? A.slip : A.bad, 1f);
                p.view.Hurt();
                yield return new WaitForSeconds(.4f);
                yield return StepBack(p, LuckyStripLayout.BustSteps);
                break;
            case StripField.Police:
                p.busts++;
                p.skipTurns = 1;
                p.view.SetCaged(true);
                hud.Toast(LuckyStripLayout.Icon(kind), UiColor.Blue, "POLICE RAID!", p.name + " is taken in for questioning and skips the next turn.");
                GameAudio.Play(A.siren != null ? A.siren : A.bad, .9f);
                p.view.Hurt();
                yield return new WaitForSeconds(1f);
                break;
            case StripField.Cash:
                hud.Toast(LuckyStripLayout.Icon(kind), UiColor.Yellow, "CASH PRIZE!", p.name + " finds a winning ticket: +" + LuckyStripLayout.CashChips + " chips.");
                GameAudio.Play(A.coin, 1f);
                AddChips(p, LuckyStripLayout.CashChips);
                p.view.Cheer();
                yield return new WaitForSeconds(.6f);
                break;
            case StripField.Tax:
                p.busts++;
                hud.Toast(LuckyStripLayout.Icon(kind), UiColor.Orange, "HOUSE TAX!", "The house always wins. " + p.name + " pays " + LuckyStripLayout.TaxChips + " chips.");
                GameAudio.Play(A.bad, .8f);
                AddChips(p, -LuckyStripLayout.TaxChips);
                p.view.Hurt();
                yield return new WaitForSeconds(.6f);
                break;
            case StripField.Slot:
                yield return PlaySlot(p);
                break;
        }
    }

    IEnumerator PlaySlot(Player p)
    {
        var A = CircusAssets.Get;
        var prize = !p.cpu && QaForcedSlots.Count > 0 ? QaForcedSlots.Dequeue() : LuckyStripLayout.SpinSlot(UnityEngine.Random.value);
        ClearHover();
        yield return hud.SpinSlot(prize, A.slotSpin != null ? A.slotSpin : A.diceShake);
        switch (prize)
        {
            case LuckyStripLayout.SlotPrize.Forward4:
            case LuckyStripLayout.SlotPrize.Forward2:
                GameAudio.Play(A.good, .9f);
                p.view.Cheer();
                yield return new WaitForSeconds(.3f);
                yield return StepForward(p, prize == LuckyStripLayout.SlotPrize.Forward4 ? 4 : 2, .8f);
                p.view.StopWalking();
                break;
            case LuckyStripLayout.SlotPrize.Chips100:
                GameAudio.Play(A.coin, 1f);
                AddChips(p, 100);
                p.view.Cheer();
                break;
            case LuckyStripLayout.SlotPrize.MegaJackpot:
                GameAudio.Play(A.win, .8f);
                RaceFx.Confetti(p.view.transform.position + Vector3.up * 2f);
                AddChips(p, 300);
                p.view.Cheer();
                break;
            case LuckyStripLayout.SlotPrize.Back2:
                GameAudio.Play(A.slip != null ? A.slip : A.bad, .9f);
                p.view.Hurt();
                yield return StepBack(p, 2);
                break;
            default:
                GameAudio.Play(A.bad, .8f);
                AddChips(p, -50);
                p.view.Hurt();
                break;
        }
        yield return new WaitForSeconds(.4f);
    }

    // ── End of the game ────────────────────────────────────────────────────────
    IEnumerator Finish(Player finisher)
    {
        var A = CircusAssets.Get;
        finished = true;
        busy = false;
        waitingForRoll = false;
        hud.ShowBet(false);
        hud.SetRollState(false, "");
        ClearHover();
        finisher.progress = LuckyStripLayout.FinishStep;
        hud.Toast(A.iconTrophy, UiColor.Yellow, "VIP FINISH!", finisher.name + " finishes " + LuckyStripLayout.Laps + " laps first: +" + LuckyStripLayout.VipBonus + " chips!", 2f);
        AddChips(finisher, LuckyStripLayout.VipBonus);
        RaceFx.Confetti(finisher.view.transform.position + Vector3.up * 2f);
        GameAudio.Play(A.good, 1f);
        yield return new WaitForSeconds(1.8f);

        // The richest player wins; on a tie the one further along the Strip
        var standings = players.OrderByDescending(p => p.chips).ThenByDescending(p => p.progress).ToList();
        var winner = standings[0];
        GameAudio.Play(A.win, 1f);
        RaceFx.Confetti(Vector3.up * 2.5f);
        RaceFx.Confetti(new Vector3(2f, 3.5f, 0));
        RaceFx.Confetti(new Vector3(-2f, 3.5f, 0));
        winner.view.Cheer();
        cameraRig.ShowBoard();
        hud.Toast(A.iconTrophy, UiColor.Yellow, winner.name.ToUpperInvariant() + " WINS!", "The richest player on the Strip with " + winner.chips + " chips!", 2f);
        RefreshHud();
        yield return new WaitForSeconds(2.2f);

        int seconds = Mathf.CeilToInt(gameTime);
        lastRank = LeaderboardStore.Add(BoardGame.LuckyStrip, new LeaderboardStore.Entry
        {
            name = winner.name, character = winner.character, score = winner.chips, seconds = seconds, turns = winner.turns,
            betsWon = winner.betsWon, badTiles = winner.busts, racers = players.Count, cpu = winner.cpu
        });
        hud.ShowVictory(winner, seconds, lastRank, standings);
    }

    void RefreshHud()
    {
        if (hud == null) return;
        hud.UpdateRoster(players, active);
        UpdateFinalLap();
    }

    /// <summary>Warns everyone once the leader starts the last lap, and again when they could finish with one roll.</summary>
    void UpdateFinalLap()
    {
        if (finished || players.Count == 0) return;
        var leader = players.OrderByDescending(p => p.progress).First();
        if (!lastCallShown && leader.progress >= LuckyStripLayout.FinishStep - 6)
        {
            lastCallShown = finalLapShown = true;
            hud.ShowFinalLap("LAST CALL!", leader.name + " can finish with the next roll. Then the richest player wins!");
        }
        else if (!finalLapShown && leader.progress >= LuckyStripLayout.FieldCount * (LuckyStripLayout.Laps - 1))
        {
            finalLapShown = true;
            hud.ShowFinalLap("FINAL LAP!", leader.name + " is on the last lap. When someone finishes, the richest player wins!");
        }
    }

    // ── Demo tools (F10) ───────────────────────────────────────────────────────
    void BuildDemoPanel()
    {
        var rollItems = new DemoPanel.Item[6];
        for (int n = 1; n <= 6; n++)
        {
            int value = n;
            rollItems[n - 1] = DemoPanel.Button(value.ToString(), () => SetDemoRoll(value), UiColor.Orange, () => demoRoll == value);
        }
        DemoPanel.Item Land(StripField kind, string caption) => DemoPanel.Button(caption, () => DemoLandOn(kind), LuckyStripLayout.BadgeColor(kind), null, true);
        demo = new DemoPanel(hud.Canvas.transform, CloseDemo)
            .Row("NEXT ROLL", rollItems)
            .Row("LAND ON", Land(StripField.Jackpot, "JACKPOT"), Land(StripField.Lucky7, "LUCKY 7"), Land(StripField.Slot, "SLOT"), Land(StripField.Cash, "CASH"))
            .Row("", Land(StripField.Bust, "BUST"), Land(StripField.Police, "POLICE"), Land(StripField.Tax, "TAX"))
            .Row("CHIPS", DemoPanel.Button("+100", () => DemoChips(100), UiColor.Green, null, true), DemoPanel.Button("−100", () => DemoChips(-100), UiColor.Red, null, true),
                DemoPanel.Button("+1000", () => DemoChips(1000), UiColor.Yellow, null, true))
            .Row("JUMP TO", DemoPanel.Button("FINAL LAP", DemoFinalLap, UiColor.Purple, null, true),
                DemoPanel.Button("FINISH LINE", DemoFinishLine, UiColor.Purple, null, true),
                DemoPanel.Button("END NOW", DemoEndNow, UiColor.Red, null, true))
            .Row("SPEED", DemoPanel.SpeedItems(() => demo.SetStatus("Game speed " + DemoPanel.Speed + "× (kept until you close the game).")))
            .Row("AUTO PLAY", DemoPanel.AutoPlayItems(() => demo.SetStatus(DemoPanel.AutoPlay ? "The CPU bets and rolls for every player." : "You play your own turns again.")));
    }

    public void ToggleDemo()
    {
        if (demo.IsOpen) { demo.Close(); return; }
        if (paused || finished || hud.GuideOpen) return;
        paused = true;
        Time.timeScale = 0f;
        ClearHover();
        demo.Open(!busy, "Player: " + players[active].name + ". Keys 1–6 pick the next roll, F10 closes.");
    }

    void CloseDemo()
    {
        paused = false;
        Time.timeScale = NormalTimeScale;
    }

    void SetDemoRoll(int value)
    {
        demoRoll = demoRoll == value ? 0 : value;
        demo.SetStatus(demoRoll == 0 ? "The next roll is random again." : "The next roll will be a " + demoRoll + ".");
    }

    void DemoChips(int amount)
    {
        var p = players[active];
        AddChips(p, Mathf.Max(-p.chips, amount));
        demo.SetStatus(p.name + " now has " + p.chips + " chips.");
    }

    /// <summary>Sets up the next roll so the active player lands on the next field of a kind (moving them closer first if it is far away).</summary>
    void DemoLandOn(StripField kind)
    {
        var p = players[active];
        for (int step = 1; p.progress + step < LuckyStripLayout.FinishStep; step++)
        {
            if (LuckyStripLayout.FieldAt(LuckyStripLayout.FieldIndex(p.progress + step)) != kind) continue;
            int target = p.progress + step;
            if (step > 6) { QaPlace(active, target - 3); step = 3; }
            demoRoll = step;
            demo.SetStatus("Roll a " + step + " to land on " + LuckyStripLayout.Title(kind) + " (field " + LuckyStripLayout.FieldIndex(target) + "). Close and roll!");
            return;
        }
        demo.SetStatus("There is no " + LuckyStripLayout.Title(kind) + " field left before the finish.");
    }

    void DemoFinalLap()
    {
        // Everyone moves to the start of the last lap, keeping their order
        int lapStart = LuckyStripLayout.FieldCount * (LuckyStripLayout.Laps - 1);
        for (int i = 0; i < players.Count; i++)
            if (players[i].progress < lapStart) QaPlace(i, lapStart + Mathf.Min(players[i].progress, 4));
        demo.SetStatus("Everyone is on the final lap.");
    }

    void DemoFinishLine()
    {
        QaPlace(active, LuckyStripLayout.FinishStep - 2);
        demoRoll = 6;
        demo.SetStatus(players[active].name + " is 2 fields from the finish and will roll a 6. Close and roll to end the game!");
    }

    void DemoEndNow()
    {
        demoEnd = true;
        demo.SetStatus("Closing the casino: the player furthest along finishes and the richest player wins.");
        demo.Close();
    }

    /// <summary>END NOW: the player furthest along flies to the finish and the game ends as usual.</summary>
    IEnumerator DemoFinish()
    {
        busy = true;
        waitingForRoll = false;
        hud.ShowBet(false);
        hud.SetRollState(false, "");
        var leader = players.OrderByDescending(p => p.progress).First();
        foreach (var p in players) p.view.SetActive(p == leader);
        cameraRig.Follow(leader.view.transform);
        leader.progress = LuckyStripLayout.FinishStep;
        yield return leader.view.Fly(Anchor(LuckyStripLayout.FinishStep), 1f, 3f);
        yield return Finish(leader);
    }

    // ── Pause, camera, scenes ──────────────────────────────────────────────────
    public void TogglePause()
    {
        if (finished) return;
        paused = !paused;
        Time.timeScale = paused ? 0f : NormalTimeScale;
        if (paused) { pauseMenu.Show(true); GameAudio.Play(CircusAssets.Get.toggle, .8f); }
        else { pauseMenu.Show(false); settingsPanel.Close(); leaderboardPanel.Close(); hud.CloseGuide(); }
        ClearHover();
    }

    void OpenGuide()
    {
        if (paused || finished) return;
        paused = true;
        Time.timeScale = 0f;
        ClearHover();
        hud.OpenGuide(() => { paused = false; Time.timeScale = NormalTimeScale; });
    }

    void ToggleCamera()
    {
        GameSettings.CameraFollow = !GameSettings.CameraFollow;
        hud.Toast(CircusAssets.Get.iconPeople, UiColor.Blue, GameSettings.CameraFollow ? "CAMERA: FOLLOW PLAYER" : "CAMERA: WHOLE BOARD", "Press C to switch views.", 1.2f);
    }

    void Restart() { Time.timeScale = 1f; StartCoroutine(LoadScene(SceneManager.GetActiveScene().name)); }
    void ReturnToMenu() { Time.timeScale = 1f; StartCoroutine(LoadScene("MainMenu")); }

    IEnumerator LoadScene(string sceneName)
    {
        GameSettings.Save();
        yield return hud.FadeOut();
        SceneManager.LoadScene(sceneName);
    }

    // ── QA helpers ─────────────────────────────────────────────────────────────
    /// <summary>Puts a player straight onto a progress value (automated tests set up fields and the finish with it).</summary>
    public void QaPlace(int playerIndex, int progress)
    {
        var p = players[playerIndex];
        p.progress = Mathf.Clamp(progress, 0, LuckyStripLayout.FinishStep - 1);
        p.paidLaps = p.progress / LuckyStripLayout.FieldCount;
        foreach (var o in players) o.view.transform.position = StandPosition(o);
        RefreshHud();
    }

    public void QaSetChips(int playerIndex, int chips) { players[playerIndex].chips = chips; RefreshHud(); }
}

/// <summary>Links a player figure's collider back to the player, for mouse hover.</summary>
public sealed class StripPlayerTag : MonoBehaviour { public LuckyStripController.Player player; }
