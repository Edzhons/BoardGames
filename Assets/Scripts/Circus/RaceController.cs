using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs a Circus Islands race: builds the board, spawns the racers, handles turns, dice, tile effects,
/// pause menu, CPU opponents / hot-seat players, victory and leaderboard saving.
/// </summary>
public sealed class RaceController : MonoBehaviour
{
    public sealed class Racer
    {
        public string name;
        public int character;
        public Color color;
        public bool cpu;
        public int tile;
        public int skipTurns;
        public bool shield;
        public int badTiles;
        public int turns;
        public RacerView view;
    }

    static readonly Color[] RacerColors =
    {
        new Color32(255, 92, 92, 255), new Color32(80, 170, 255, 255), new Color32(255, 206, 60, 255), new Color32(190, 120, 255, 255),
        new Color32(110, 220, 110, 255), new Color32(255, 150, 60, 255), new Color32(70, 220, 210, 255)
    };

    /// <summary>QA runs can queue dice values to steer the race onto specific islands.</summary>
    public static readonly Queue<int> QaForcedRolls = new Queue<int>();
    public static RaceController Instance { get; private set; }

    BoardLayout layout;
    BoardBuilder board;
    DiceRoller dice;
    CameraRig cameraRig;
    RaceHud hud;
    SettingsPanel settingsPanel;
    LeaderboardPanel leaderboardPanel;
    PauseMenu pauseMenu;
    readonly List<Racer> racers = new List<Racer>();
    int active;
    bool waitingForHuman, busy, paused, finished, rollRequested;
    float raceTime;
    int hoveredTile = -1;
    DemoPanel demo;
    int demoRoll;
    bool demoEnd;

    public IReadOnlyList<Racer> Racers => racers;
    public int ActiveIndex => active;
    public bool WaitingForHuman => waitingForHuman;
    public bool Finished => finished;
    public bool Paused => paused;
    public BoardLayout Layout => layout;
    public DemoPanel Demo => demo;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; Time.timeScale = 1f; WorldKit.ClearCache(); }

    void Start()
    {
        Time.timeScale = DemoPanel.Speed;
        GameAudio.EnsureMusic();
        CircusAssets.SetCursor(CircusAssets.Get.cursorDefault);
        layout = new BoardLayout();
        board = new BoardBuilder(layout);
        board.Build();
        SetupLighting();
        dice = DiceRoller.Create();

        var cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); cam.tag = "MainCamera"; }
        cam.cullingMask &= ~(1 << DiceRoller.Layer);
        cameraRig = cam.GetComponent<CameraRig>();
        if (cameraRig == null) cameraRig = cam.gameObject.AddComponent<CameraRig>();
        cameraRig.Init(cam, new Bounds(Vector3.zero, layout.Size + Vector3.up));

        SpawnRacers();

        hud = new RaceHud(this);
        hud.Build(racers, dice.Texture, layout.Finish, RequestRoll, TogglePause, ToggleCamera, OpenGuide);
        hud.OnRaceAgain = RestartRace;
        hud.OnLeaderboard = () => leaderboardPanel.Open(BoardGame.Circus, lastRank);
        hud.OnMainMenu = ReturnToMenu;
        settingsPanel = new SettingsPanel(hud.Canvas.transform, () => { if (paused) pauseMenu.Show(true); });
        leaderboardPanel = new LeaderboardPanel(hud.Canvas.transform, () => { if (paused) pauseMenu.Show(true); });
        pauseMenu = new PauseMenu(hud.Canvas.transform, "TILE GUIDE", "RESTART RACE", TogglePause,
            () => leaderboardPanel.Open(BoardGame.Circus), settingsPanel.Open,
            () => hud.OpenGuide(() => { if (paused) pauseMenu.Show(true); }), RestartRace, ReturnToMenu);
        BuildDemoPanel();
        RefreshHud();
        GraphicsQuality.Apply(); // the sun, camera and sparkles were created in code after the scene loaded
        StartCoroutine(RaceLoop());
    }

    void SetupLighting()
    {
        var A = CircusAssets.Get;
        if (A.skybox != null) RenderSettings.skybox = A.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(170, 196, 235, 255);
        RenderSettings.ambientEquatorColor = new Color32(196, 176, 190, 255);
        RenderSettings.ambientGroundColor = new Color32(90, 110, 130, 255);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color32(196, 222, 240, 255);
        RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 140f;
        var sun = FindFirstObjectByType<Light>();
        if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color32(255, 241, 220, 255);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .55f;
        sun.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
    }

    void SpawnRacers()
    {
        var A = CircusAssets.Get;
        int characterCount = Mathf.Max(1, A.characters.Length);
        int count = Mathf.Clamp(PlayerPrefs.GetInt("PlayerCount", 3), 1, 7);
        int chosen = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter", 0), 0, characterCount - 1);
        bool cpuOpponents = PlayerPrefs.GetInt("OpponentMode", 0) == 0;
        string playerName = PlayerPrefs.GetString("PlayerName", "Player");
        if (string.IsNullOrWhiteSpace(playerName)) playerName = "Player";

        var names = LoadNames().Where(n => !string.Equals(n, playerName, StringComparison.OrdinalIgnoreCase)).OrderBy(_ => UnityEngine.Random.value).ToList();
        var otherCharacters = Enumerable.Range(0, characterCount).Where(c => c != chosen).OrderBy(_ => UnityEngine.Random.value).ToList();
        var parent = new GameObject("Racers").transform;
        for (int i = 0; i < count; i++)
        {
            var racer = new Racer
            {
                name = i == 0 ? playerName : (i - 1 < names.Count ? names[i - 1] : "Racer " + (i + 1)),
                character = i == 0 ? chosen : otherCharacters[(i - 1) % otherCharacters.Count],
                color = RacerColors[i % RacerColors.Length],
                cpu = i > 0 && cpuOpponents
            };
            racer.view = RacerView.Create(racer.name, racer.character, racer.color, parent);
            racers.Add(racer);
        }
        PlaceAllRacers();
    }

    static List<string> LoadNames()
    {
        var asset = Resources.Load<TextAsset>("playerNames");
        if (asset == null) return new List<string>();
        return asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList();
    }

    /// <summary>Where a racer stands on its island, fanned out when several share one.</summary>
    Vector3 StandPosition(Racer racer, int tile)
    {
        var sharing = racers.Where(r => r.tile == tile).ToList();
        int slot = sharing.IndexOf(racer); if (slot < 0) { slot = sharing.Count; }
        int total = Mathf.Max(sharing.Count + (sharing.Contains(racer) ? 0 : 1), 1);
        Vector3 top = board.TopOf(tile);
        if (total == 1) return top;
        float angle = (slot / (float)total) * Mathf.PI * 2f + Mathf.PI * .5f;
        float radius = total <= 3 ? .42f : total <= 5 ? .55f : .68f;
        return top + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius * .7f);
    }

    void PlaceAllRacers()
    {
        foreach (var r in racers) r.view.transform.position = StandPosition(r, r.tile);
    }

    IEnumerator SettleOthers(Racer mover)
    {
        // Slide racers that share islands into neat spots after someone arrives or leaves.
        float t = 0;
        var starts = racers.ToDictionary(r => r, r => r.view.transform.position);
        while (t < 1f)
        {
            t += Time.deltaTime / .2f;
            foreach (var r in racers)
                if (r != mover) r.view.transform.position = Vector3.Lerp(starts[r], StandPosition(r, r.tile), Mathf.Clamp01(t));
            yield return null;
        }
    }

    void Update()
    {
        if (!finished && !paused) raceTime += Time.deltaTime / DemoPanel.Speed;
        hud?.SetTimer(raceTime);
        HandleKeys();
        UpdateHover();
        UpdateLabels();
    }

    /// <summary>Keeps world labels readable: badges shrink away while a racer stands on their island, and name tags stack.</summary>
    void UpdateLabels()
    {
        if (board == null || racers == null) return;
        foreach (var pair in board.badges)
        {
            Vector3 island = board.islands[pair.Key].position;
            bool occupied = false;
            foreach (var r in racers)
            {
                if (r.view == null) continue;
                Vector3 d = r.view.transform.position - island; d.y = 0;
                if (d.sqrMagnitude < 1.6f * 1.6f) { occupied = true; break; }
            }
            float target = occupied ? 0f : 1f;
            pair.Value.localScale = Vector3.one * Mathf.MoveTowards(pair.Value.localScale.x, target, Time.deltaTime * 5f);
        }
        foreach (var r in racers)
        {
            if (r.view == null) continue;
            int slot = 0, sharing = 0;
            foreach (var other in racers)
            {
                if (other.tile != r.tile) continue;
                if (racers.IndexOf(other) < racers.IndexOf(r)) slot++;
                sharing++;
            }
            // Up to three tags stack neatly; in a bigger crowd only the active racer keeps its tag.
            bool crowded = sharing > 3;
            r.view.SetTagVisible(!crowded || racers.IndexOf(r) == active);
            r.view.SetTagLift(crowded ? 0f : slot * .42f);
        }
    }

    void HandleKeys()
    {
        if (Input.GetKeyDown(DemoPanel.Hotkey)) ToggleDemo();
        if (demo.IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) demo.Close();
            for (int n = 1; n <= 6; n++) if (Input.GetKeyDown(KeyCode.Alpha0 + n)) SetDemoRoll(n);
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
        if (Input.GetKeyDown(KeyCode.C)) ToggleCamera();
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.H)) OpenGuide();
    }

    void UpdateHover()
    {
        if (paused || finished || hud == null) { hud?.HideTooltip(); return; }
        int tile = -1;
        var cam = Camera.main;
        bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (cam != null && !overUi && Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out var hit, 300f, ~(1 << DiceRoller.Layer)))
        {
            var tag = hit.collider.GetComponentInParent<IslandTag>();
            if (tag != null) tile = tag.index;
        }
        if (tile == hoveredTile) return;
        hoveredTile = tile;
        if (tile < 0) hud.HideTooltip();
        else hud.ShowTooltip(tile, layout.kinds[tile], layout.targets[tile]);
    }

    // ── Turn loop ──────────────────────────────────────────────────────────────
    IEnumerator RaceLoop()
    {
        cameraRig.ShowOverview(true);
        hud.SetBanner("GET READY!");
        hud.Toast(CircusAssets.Get.iconFlag, UiColor.Orange, "WELCOME TO CIRCUS ISLANDS!", "First racer to reach island " + layout.Finish + " wins. Hover any island to learn what it does.", 3.2f);
        hud.SetRollState(false, "");
        yield return new WaitForSeconds(2.4f);
        cameraRig.ShowOverview(false);

        while (!finished)
        {
            if (demoEnd) { yield return DemoFinish(); yield break; }
            var racer = racers[active];
            SetActiveRacer(racer);
            yield return new WaitForSeconds(.35f);

            if (racer.skipTurns > 0)
            {
                racer.skipTurns--;
                racer.view.SetCaged(racer.skipTurns > 0);
                hud.Toast(CircusAssets.Get.iconLock, UiColor.Orange, racer.name + " IS LOCKED UP!", "The lion cage keeps them in for this turn.");
                GameAudio.Play(CircusAssets.Get.bad, .7f);
                RefreshHud();
                yield return new WaitForSeconds(1.6f);
                NextRacer();
                continue;
            }

            bool extraTurn;
            do
            {
                yield return WaitForRollTrigger(racer);
                if (demoEnd) { yield return DemoFinish(); yield break; }
                int value = 0;
                busy = true;
                hud.ClearDiceResult();
                hud.SetRollState(false, racer.cpu ? racer.name + " rolls..." : "Rolling...");
                int forced = demoRoll > 0 ? demoRoll : QaForcedRolls.Count > 0 ? QaForcedRolls.Dequeue() : 0;
                demoRoll = 0;
                yield return dice.Roll(v => value = v, forced);
                hud.ShowDiceResult(value);
                racer.turns++;
                RaceFx.Popup(this, racer.view.transform.position + Vector3.up * 2.6f, value.ToString(), new Color32(255, 236, 120, 255));
                yield return new WaitForSeconds(.35f);

                int target = Mathf.Min(layout.Finish, racer.tile + value);
                yield return WalkTo(racer, target);
                extraTurn = false;
                if (racer.tile >= layout.Finish) { yield return Win(racer); yield break; }
                yield return ApplyTile(racer, result => extraTurn = result);
                RefreshHud();
                if (racer.tile >= layout.Finish) { yield return Win(racer); yield break; }
                busy = false;
                if (extraTurn) yield return new WaitForSeconds(.6f);
            } while (extraTurn && !finished);

            yield return new WaitForSeconds(.5f);
            NextRacer();
        }
    }

    void SetActiveRacer(Racer racer)
    {
        for (int i = 0; i < racers.Count; i++) racers[i].view.SetActive(i == active);
        cameraRig.Follow(racer.view.transform);
        hud.SetTurn(racer);
        RefreshHud();
    }

    void NextRacer()
    {
        active = (active + 1) % racers.Count;
    }

    IEnumerator WaitForRollTrigger(Racer racer)
    {
        rollRequested = false;
        if (!racer.cpu && !DemoPanel.AutoPlay)
        {
            waitingForHuman = true;
            bool hotSeat = racers.Count(r => !r.cpu) > 1;
            hud.SetRollState(true, hotSeat ? racer.name + ", your turn!" : "Your turn!");
            // Auto play can be switched on from the demo tools while a human is deciding
            while (!rollRequested && !demoEnd && !DemoPanel.AutoPlay) yield return null;
            waitingForHuman = false;
            hud.SetRollState(false, "");
            if (rollRequested || demoEnd) yield break;
        }
        if (demoEnd) yield break;
        hud.SetRollState(false, racer.name + (racer.cpu ? "" : " (auto)") + " is thinking...");
        yield return new WaitForSeconds(GameSettings.MoveSpeed >= 3 ? .3f : .8f);
        while (paused) yield return null;
    }

    void RequestRoll()
    {
        if (waitingForHuman && !busy && !paused && !finished) rollRequested = true;
    }

    IEnumerator WalkTo(Racer racer, int target)
    {
        int direction = target >= racer.tile ? 1 : -1;
        while (racer.tile != target)
        {
            racer.tile += direction;
            GameAudio.Play(CircusAssets.Get.hop, .55f, .12f);
            yield return racer.view.Hop(StandPosition(racer, racer.tile), GameSettings.HopDuration, .75f);
            RefreshHud();
        }
        racer.view.StopWalking();
        yield return SettleOthers(racer);
        racer.view.transform.position = StandPosition(racer, racer.tile);
    }

    IEnumerator ApplyTile(Racer racer, Action<bool> setExtraTurn)
    {
        var A = CircusAssets.Get;
        TileKind kind = layout.kinds[racer.tile];
        Vector3 here = board.TopOf(racer.tile);
        bool extra = false;

        if (TileCatalog.IsHarmful(kind) && racer.shield)
        {
            racer.shield = false;
            racer.view.SetShield(false);
            hud.Toast(A.iconHeart, UiColor.Teal, "SHIELD SAVES " + racer.name.ToUpperInvariant() + "!", "The heart shield blocks the " + TileCatalog.Title(kind).ToLowerInvariant() + ".");
            RaceFx.Burst(here + Vector3.up, new Color32(120, 255, 250, 255), Color.white, 40, 4f);
            GameAudio.Play(A.good, .8f);
            yield return new WaitForSeconds(1.2f);
            setExtraTurn(false);
            yield break;
        }

        switch (kind)
        {
            case TileKind.Star:
                hud.Toast(TileCatalog.Icon(kind), UiColor.Yellow, "LUCKY STAR!", racer.name + " zooms " + TileCatalog.StarSteps + " islands ahead.");
                GameAudio.Play(A.good, .9f);
                RaceFx.Burst(here + Vector3.up, new Color32(255, 230, 90, 255), Color.white, 50, 5f);
                racer.view.Cheer();
                yield return new WaitForSeconds(.6f);
                yield return WalkTo(racer, Mathf.Min(layout.Finish, racer.tile + TileCatalog.StarSteps));
                break;

            case TileKind.Trap:
                racer.badTiles++;
                hud.Toast(TileCatalog.Icon(kind), UiColor.Red, "SPIKE TRAP!", "Ouch! " + racer.name + " stumbles " + TileCatalog.TrapSteps + " islands back.");
                GameAudio.Play(A.bad, .9f);
                racer.view.Hurt();
                RaceFx.Burst(here + Vector3.up * .6f, new Color32(255, 80, 80, 255), new Color32(255, 200, 120, 255), 30, 4f);
                yield return new WaitForSeconds(.8f);
                yield return WalkTo(racer, Mathf.Max(0, racer.tile - TileCatalog.TrapSteps));
                break;

            case TileKind.Cannon:
            {
                int target = layout.targets[racer.tile];
                hud.Toast(TileCatalog.Icon(kind), UiColor.Blue, "HUMAN CANNON!", racer.name + " gets blasted to island " + target + "!");
                yield return new WaitForSeconds(.5f);
                GameAudio.Play(A.cannon, 1f);
                RaceFx.Smoke(here + Vector3.up * .8f);
                cameraRig.SetSnappy(true);
                float height = Mathf.Max(3f, Vector3.Distance(here, board.TopOf(target)) * .32f);
                racer.tile = target;
                yield return racer.view.Fly(StandPosition(racer, target), 1.25f, height);
                cameraRig.SetSnappy(false);
                RaceFx.Burst(board.TopOf(target) + Vector3.up * .3f, new Color32(255, 220, 120, 255), new Color32(120, 200, 255, 255), 40, 5f);
                GameAudio.Play(A.hop, 1f);
                racer.view.Cheer();
                yield return SettleOthers(racer);
                break;
            }

            case TileKind.Whirlpool:
            {
                int target = layout.targets[racer.tile];
                racer.badTiles++;
                hud.Toast(TileCatalog.Icon(kind), UiColor.Purple, "WHIRLPOOL!", racer.name + " is sucked under and washes up on island " + target + ".");
                GameAudio.Play(A.whoosh, 1f);
                yield return racer.view.Sink(.9f);
                RaceFx.Splash(here);
                racer.tile = target;
                yield return new WaitForSeconds(.25f);
                GameAudio.Play(A.splash, .9f);
                RaceFx.Splash(board.TopOf(target));
                yield return racer.view.Rise(StandPosition(racer, target), .6f);
                racer.view.Hurt();
                yield return SettleOthers(racer);
                break;
            }

            case TileKind.Encore:
                hud.Toast(TileCatalog.Icon(kind), UiColor.Green, "ENCORE!", "The crowd goes wild — " + racer.name + " rolls again!");
                GameAudio.Play(A.good, .9f);
                RaceFx.Confetti(here + Vector3.up * 1.2f);
                racer.view.Cheer();
                extra = true;
                yield return new WaitForSeconds(.8f);
                break;

            case TileKind.Cage:
                racer.badTiles++;
                racer.skipTurns = 1;
                racer.view.SetCaged(true);
                hud.Toast(TileCatalog.Icon(kind), UiColor.Orange, "LION CAGE!", racer.name + " is locked up and skips the next turn.");
                GameAudio.Play(A.bad, .9f);
                racer.view.Hurt();
                yield return new WaitForSeconds(1f);
                break;

            case TileKind.Shield:
                if (racer.shield)
                {
                    hud.Toast(TileCatalog.Icon(kind), UiColor.Teal, "ALREADY PROTECTED", racer.name + " is still wearing a heart shield.");
                    yield return new WaitForSeconds(.6f);
                }
                else
                {
                    racer.shield = true;
                    racer.view.SetShield(true);
                    hud.Toast(TileCatalog.Icon(kind), UiColor.Teal, "HEART SHIELD!", racer.name + " is protected from the next bad island.");
                    GameAudio.Play(A.coin, .9f);
                    RaceFx.Burst(here + Vector3.up, new Color32(120, 255, 250, 255), new Color32(255, 140, 180, 255), 40, 4f);
                    racer.view.Cheer();
                    yield return new WaitForSeconds(.9f);
                }
                break;

            case TileKind.Mystery:
                yield return Mystery(racer, result => extra = result);
                break;
        }
        RefreshHud();
        setExtraTurn(extra);
    }

    IEnumerator Mystery(Racer racer, Action<bool> setExtraTurn)
    {
        var A = CircusAssets.Get;
        Vector3 here = board.TopOf(racer.tile);
        GameAudio.Play(A.coin, .9f);
        RaceFx.Burst(here + Vector3.up * 1.1f, new Color32(236, 104, 190, 255), new Color32(170, 120, 255, 255), 50, 5f);
        var leader = racers.Where(r => r != racer).OrderByDescending(r => r.tile).FirstOrDefault();
        var options = new List<int> { 0, 1, 2, 3 };
        if (leader != null && leader.tile > racer.tile + 1) options.Add(4);
        int pick = options[UnityEngine.Random.Range(0, options.Count)];
        bool extra = false;
        switch (pick)
        {
            case 0:
                hud.Toast(A.iconQuestion, UiColor.Purple, "MYSTERY: TAILWIND!", "A gust of wind pushes " + racer.name + " 2 islands forward.");
                yield return new WaitForSeconds(.8f);
                yield return WalkTo(racer, Mathf.Min(layout.Finish, racer.tile + 2));
                break;
            case 1:
                if (racer.shield)
                {
                    racer.shield = false; racer.view.SetShield(false);
                    hud.Toast(A.iconQuestion, UiColor.Purple, "MYSTERY: BANANA PEEL!", "The heart shield catches " + racer.name + " — no harm done.");
                    yield return new WaitForSeconds(1f);
                }
                else
                {
                    racer.badTiles++;
                    hud.Toast(A.iconQuestion, UiColor.Purple, "MYSTERY: BANANA PEEL!", racer.name + " slips 2 islands back.");
                    GameAudio.Play(A.bad, .8f);
                    racer.view.Hurt();
                    yield return new WaitForSeconds(.8f);
                    yield return WalkTo(racer, Mathf.Max(0, racer.tile - 2));
                }
                break;
            case 2:
                hud.Toast(A.iconQuestion, UiColor.Purple, "MYSTERY: BONUS ROLL!", racer.name + " gets to roll again.");
                racer.view.Cheer();
                extra = true;
                yield return new WaitForSeconds(.9f);
                break;
            case 3:
                if (racer.shield) goto case 0;
                racer.shield = true; racer.view.SetShield(true);
                hud.Toast(A.iconQuestion, UiColor.Purple, "MYSTERY: FREE SHIELD!", racer.name + " pulls a heart shield out of the box.");
                racer.view.Cheer();
                yield return new WaitForSeconds(.9f);
                break;
            case 4:
                hud.Toast(A.iconQuestion, UiColor.Purple, "MYSTERY: MAGIC SWAP!", racer.name + " swaps places with the leader, " + leader.name + "!");
                GameAudio.Play(A.whoosh, .9f);
                yield return new WaitForSeconds(.6f);
                int mine = racer.tile, theirs = leader.tile;
                Vector3 myTop = board.TopOf(mine), theirTop = board.TopOf(theirs);
                RaceFx.Burst(myTop + Vector3.up, new Color32(200, 140, 255, 255), Color.white, 40, 4f);
                RaceFx.Burst(theirTop + Vector3.up, new Color32(200, 140, 255, 255), Color.white, 40, 4f);
                racer.tile = theirs; leader.tile = mine;
                cameraRig.SetSnappy(true);
                var otherFlight = StartCoroutine(leader.view.Fly(StandPosition(leader, mine), 1.1f, 3.5f));
                yield return racer.view.Fly(StandPosition(racer, theirs), 1.1f, 3.5f);
                yield return otherFlight;
                cameraRig.SetSnappy(false);
                leader.view.Hurt(); racer.view.Cheer();
                yield return SettleOthers(null);
                break;
        }
        setExtraTurn(extra);
    }

    IEnumerator Win(Racer winner)
    {
        finished = true;
        busy = false;
        waitingForHuman = false;
        hud.SetRollState(false, "");
        RefreshHud();
        var A = CircusAssets.Get;
        Vector3 finishTop = board.TopOf(layout.Finish);
        GameAudio.Play(A.win, 1f);
        RaceFx.Confetti(finishTop + Vector3.up * 2.5f);
        RaceFx.Confetti(finishTop + new Vector3(1.5f, 3.5f, 0));
        RaceFx.Confetti(finishTop + new Vector3(-1.5f, 3.5f, 0));
        winner.view.Cheer();
        hud.Toast(A.iconTrophy, UiColor.Yellow, winner.name.ToUpperInvariant() + " WINS!", "What a show!", 2f);
        yield return new WaitForSeconds(2.2f);

        int seconds = Mathf.CeilToInt(raceTime);
        int score = LeaderboardStore.CalculateScore(seconds, winner.badTiles, winner.turns);
        lastRank = LeaderboardStore.Add(BoardGame.Circus, new LeaderboardStore.Entry
        {
            name = winner.name, character = winner.character, score = score, seconds = seconds,
            badTiles = winner.badTiles, turns = winner.turns, racers = racers.Count, cpu = winner.cpu
        });
        var standings = racers.OrderByDescending(r => r.tile).ThenBy(r => r.badTiles).ToList();
        hud.ShowVictory(winner, score, seconds, lastRank, standings);
    }

    int lastRank;

    void RefreshHud()
    {
        if (hud == null) return;
        hud.UpdateRoster(racers, active, layout.Finish);
        foreach (var r in racers) { r.view.SetShield(r.shield); r.view.SetCaged(r.skipTurns > 0); }
    }

    // ── Pause menu ─────────────────────────────────────────────────────────────
    public void TogglePause()
    {
        if (finished) return;
        paused = !paused;
        Time.timeScale = paused ? 0f : DemoPanel.Speed;
        if (paused) { pauseMenu.Show(true); GameAudio.Play(CircusAssets.Get.toggle, .8f); }
        else { pauseMenu.Show(false); settingsPanel.Close(); leaderboardPanel.Close(); hud.CloseGuide(); }
        hud.HideTooltip();
    }

    void OpenGuide()
    {
        if (paused || finished) return;
        paused = true;
        Time.timeScale = 0f;
        hud.OpenGuide(() => { paused = false; Time.timeScale = DemoPanel.Speed; });
    }

    void ToggleCamera()
    {
        GameSettings.CameraFollow = !GameSettings.CameraFollow;
        hud.Toast(CircusAssets.Get.iconPeople, UiColor.Blue, GameSettings.CameraFollow ? "CAMERA: FOLLOW RACER" : "CAMERA: WHOLE BOARD", "Press C to switch views.", 1.2f);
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
        demo = new DemoPanel(hud.Canvas.transform, CloseDemo)
            .Row("NEXT ROLL", rollItems)
            .Row("JUMP TO", DemoPanel.Button("HALFWAY", () => DemoPlace(layout.Finish / 2), UiColor.Purple, null, true),
                DemoPanel.Button("NEAR FINISH", DemoNearFinish, UiColor.Purple, null, true),
                DemoPanel.Button("END NOW", DemoEndNow, UiColor.Red, null, true))
            .Row("SPEED", DemoPanel.SpeedItems(() => demo.SetStatus("Game speed " + DemoPanel.Speed + "× (kept until you close the game).")))
            .Row("AUTO PLAY", DemoPanel.AutoPlayItems(() => demo.SetStatus(DemoPanel.AutoPlay ? "The CPU rolls for every racer." : "You roll your own turns again.")));
    }

    public void ToggleDemo()
    {
        if (demo.IsOpen) { demo.Close(); return; }
        if (paused || finished || hud.GuideOpen) return;
        paused = true;
        Time.timeScale = 0f;
        hud.HideTooltip();
        demo.Open(!busy, "Racer: " + racers[active].name + ". Keys 1–6 pick the next roll, F10 closes.");
    }

    void CloseDemo()
    {
        paused = false;
        Time.timeScale = DemoPanel.Speed;
    }

    void SetDemoRoll(int value)
    {
        demoRoll = demoRoll == value ? 0 : value;
        demo.SetStatus(demoRoll == 0 ? "The next roll is random again." : "The next roll will be a " + demoRoll + ".");
    }

    void DemoPlace(int tile)
    {
        var racer = racers[active];
        racer.tile = Mathf.Clamp(tile, 0, layout.Finish - 1);
        PlaceAllRacers();
        RefreshHud();
        demo.SetStatus(racer.name + " moved to island " + racer.tile + ".");
    }

    void DemoNearFinish()
    {
        DemoPlace(layout.Finish - 2);
        demoRoll = 6;
        demo.SetStatus(racers[active].name + " is 2 islands from the finish and will roll a 6. Close and roll to win!");
    }

    void DemoEndNow()
    {
        demoEnd = true;
        demo.Close();
    }

    /// <summary>END NOW: the racer furthest ahead flies to the finish and wins.</summary>
    IEnumerator DemoFinish()
    {
        busy = true;
        waitingForHuman = false;
        hud.SetRollState(false, "");
        var leader = racers.OrderByDescending(r => r.tile).First();
        for (int i = 0; i < racers.Count; i++) racers[i].view.SetActive(racers[i] == leader);
        cameraRig.Follow(leader.view.transform);
        leader.tile = layout.Finish;
        yield return leader.view.Fly(StandPosition(leader, layout.Finish), 1.2f, 3.5f);
        yield return Win(leader);
    }

    void RestartRace()
    {
        Time.timeScale = 1f;
        StartCoroutine(LoadScene(SceneManager.GetActiveScene().name));
    }

    void ReturnToMenu()
    {
        Time.timeScale = 1f;
        StartCoroutine(LoadScene("MainMenu"));
    }

    IEnumerator LoadScene(string sceneName)
    {
        GameSettings.Save();
        yield return hud.FadeOut();
        SceneManager.LoadScene(sceneName);
    }
}
