using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automated play-test. Only active when the game is started with <c>-circusQA</c> (optionally
/// <c>-qaOut &lt;folder&gt;</c>): it clicks through every screen, steers a race across all special islands,
/// checks the results and saves screenshots, then restores the player's saved data and quits.
/// Normal players never see it.
/// </summary>
public sealed class RuntimeScreenshotDriver : MonoBehaviour
{
    string outFolder;
    readonly Dictionary<string, byte[]> savedFiles = new Dictionary<string, byte[]>();
    static readonly string[] PrefKeys = { "PlayerCount", "SelectedCharacter", "PlayerName", "OpponentMode", "MusicTrack", "MusicVolume", "EffectsVolume", "TextureQuality", "GraphicsQuality", "MoveSpeedLevel", "CameraFollow", "ResolutionWidth", "ResolutionHeight", "Fullscreen" };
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
        var steps = Run();
        while (true)
        {
            object current;
            try { if (!steps.MoveNext()) break; current = steps.Current; }
            catch (Exception e) { Debug.LogError("QA FAIL (exception): " + e); failures++; break; }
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
        if (File.Exists(LeaderboardStore.FilePath)) File.Delete(LeaderboardStore.FilePath);
        LeaderboardStore.Add(new LeaderboardStore.Entry { name = "Līga", character = 3, score = 712, seconds = 131, badTiles = 2, turns = 9, racers = 4, cpu = true });
        LeaderboardStore.Add(new LeaderboardStore.Entry { name = "Oskars", character = 4, score = 655, seconds = 160, badTiles = 3, turns = 10, racers = 3, cpu = true });
        LeaderboardStore.Add(new LeaderboardStore.Entry { name = "Zita", character = 1, score = 590, seconds = 175, badTiles = 4, turns = 11, racers = 5, cpu = true });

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
        yield return Capture("03-leaderboard");
        Click("Leaderboard back");
        yield return WaitSeconds(.3f);

        // ── Race 1: four racers with CPU opponents ────────────────────────────
        Click("StartButton");
        yield return WaitSeconds(.6f);
        var selection = FindFirstObjectByType<ChooseCharacterScript>();
        Check(selection != null && selection.characters.Length == 7, "Seven selectable characters");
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
        var entries = LeaderboardStore.Load();
        Check(entries.Any(e => e.name == "Edgars" && e.turns > 0 && e.seconds > 0), "The winner is saved to the leaderboard with time and turns");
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
        foreach (var file in new[] { LeaderboardStore.FilePath, Path.Combine(Application.persistentDataPath, "playerData.json") })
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
