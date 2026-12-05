using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>All player-facing settings, persisted in PlayerPrefs and applied on startup.</summary>
public static class GameSettings
{
    const string MusicVolumeKey = "MusicVolume", EffectsVolumeKey = "EffectsVolume", MusicTrackKey = "MusicTrack",
        GraphicsQualityKey = "GraphicsQuality", LegacyTextureQualityKey = "TextureQuality", MoveSpeedKey = "MoveSpeedLevel", CameraModeKey = "CameraFollow",
        ResolutionWidthKey = "ResolutionWidth", ResolutionHeightKey = "ResolutionHeight", FullscreenKey = "Fullscreen";

    public static readonly string[] GraphicsQualityNames = { "LOW", "MEDIUM", "HIGH" };
    public static readonly string[] MoveSpeedNames = { "RELAXED", "NORMAL", "FAST", "TURBO" };
    static readonly float[] HopDurations = { .34f, .24f, .16f, .09f };

    /// <summary>Raised whenever any setting changes so open scenes can react immediately.</summary>
    public static event Action Changed;

    public static float MusicVolume { get => PlayerPrefs.GetFloat(MusicVolumeKey, .45f); set { PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value)); Notify(); } }
    public static float EffectsVolume { get => PlayerPrefs.GetFloat(EffectsVolumeKey, .8f); set { PlayerPrefs.SetFloat(EffectsVolumeKey, Mathf.Clamp01(value)); Notify(); } }
    public static int MusicTrack { get => PlayerPrefs.GetInt(MusicTrackKey, 0); set { PlayerPrefs.SetInt(MusicTrackKey, value); Notify(); } }
    /// <summary>0 = LOW, 1 = MEDIUM, 2 = HIGH. See <see cref="global::GraphicsQuality"/> for what each level changes.</summary>
    public static int GraphicsQuality
    {
        get
        {
            // Older builds stored "TextureQuality" with 0 = HIGH; carry that choice over once.
            if (!PlayerPrefs.HasKey(GraphicsQualityKey) && PlayerPrefs.HasKey(LegacyTextureQualityKey))
                PlayerPrefs.SetInt(GraphicsQualityKey, 2 - Mathf.Clamp(PlayerPrefs.GetInt(LegacyTextureQualityKey), 0, 2));
            return Mathf.Clamp(PlayerPrefs.GetInt(GraphicsQualityKey, 2), 0, 2);
        }
        set { PlayerPrefs.SetInt(GraphicsQualityKey, Mathf.Clamp(value, 0, 2)); Notify(); }
    }
    public static int MoveSpeed { get => Mathf.Clamp(PlayerPrefs.GetInt(MoveSpeedKey, 1), 0, 3); set { PlayerPrefs.SetInt(MoveSpeedKey, Mathf.Clamp(value, 0, 3)); Notify(); } }
    public static bool CameraFollow { get => PlayerPrefs.GetInt(CameraModeKey, 1) == 1; set { PlayerPrefs.SetInt(CameraModeKey, value ? 1 : 0); Notify(); } }
    public static bool Fullscreen { get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1; set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); ApplyDisplay(); Notify(); } }

    /// <summary>Seconds a racer spends on a single island hop.</summary>
    public static float HopDuration => HopDurations[MoveSpeed];

    public static Vector2Int Resolution
    {
        get
        {
            int w = PlayerPrefs.GetInt(ResolutionWidthKey, 0), h = PlayerPrefs.GetInt(ResolutionHeightKey, 0);
            if (w <= 0 || h <= 0) { var native = Screen.currentResolution; return new Vector2Int(native.width, native.height); }
            return new Vector2Int(w, h);
        }
        set { PlayerPrefs.SetInt(ResolutionWidthKey, value.x); PlayerPrefs.SetInt(ResolutionHeightKey, value.y); ApplyDisplay(); Notify(); }
    }

    /// <summary>Distinct screen sizes the monitor supports (smallest first), always containing the current choice.</summary>
    public static List<Vector2Int> AvailableResolutions()
    {
        var list = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height))
            .Where(r => r.x >= 1024 && r.y >= 576).Distinct().ToList();
        foreach (var common in new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) })
            if (list.Count == 0 || (common.x <= list.Max(r => r.x) && common.y <= list.Max(r => r.y) && !list.Contains(common))) list.Add(common);
        var current = Resolution;
        if (!list.Contains(current)) list.Add(current);
        return list.OrderBy(r => r.x * r.y).ThenBy(r => r.x).ToList();
    }

    public static void ResetToDefaults()
    {
        foreach (var key in new[] { MusicVolumeKey, EffectsVolumeKey, MusicTrackKey, GraphicsQualityKey, LegacyTextureQualityKey, MoveSpeedKey, CameraModeKey, ResolutionWidthKey, ResolutionHeightKey, FullscreenKey })
            PlayerPrefs.DeleteKey(key);
        ApplyAll();
        Notify();
    }

    public static void Save() => PlayerPrefs.Save();

    /// <summary>True when the build was launched with -circusQA (automated screenshot test run).</summary>
    public static bool IsQaRun => Environment.GetCommandLineArgs().Contains("-circusQA");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyOnStartup()
    {
        Application.targetFrameRate = 60;
        ApplyAll();
    }

    public static void ApplyAll()
    {
        global::GraphicsQuality.Apply();
        ApplyDisplay();
    }

    static void ApplyDisplay()
    {
        if (Application.isEditor || IsQaRun) return; // the Game view / QA window controls its own size
        var size = Resolution;
        var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (Screen.width != size.x || Screen.height != size.y || Screen.fullScreenMode != mode)
            Screen.SetResolution(size.x, size.y, mode);
    }

    static void Notify()
    {
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
