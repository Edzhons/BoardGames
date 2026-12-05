using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Settings overlay shared by the main menu and the in-race pause menu.
/// Resolution, display mode, music/effects volume, soundtrack, texture quality, move speed and camera mode.
/// Every change is applied and saved immediately.
/// </summary>
public sealed class SettingsPanel
{
    readonly GameObject root;
    readonly Action onClose;
    readonly Slider musicSlider, effectsSlider;
    readonly TextMeshProUGUI resolutionLabel, displayLabel, trackLabel, graphicsLabel, speedLabel, cameraLabel, musicValue, effectsValue;
    List<Vector2Int> resolutions;

    public bool IsOpen => root.activeSelf;

    public SettingsPanel(Transform canvas, Action onClose)
    {
        this.onClose = onClose;
        var A = CircusAssets.Get;
        root = UiKit.Overlay(canvas, "Settings page", new Color(.06f, .03f, .1f, .72f)).gameObject;
        UiKit.Panel(root.transform, "Settings card", A.panelYellow, new Vector2(0, -25), new Vector2(1060, 900));
        UiKit.Ribbon(root.transform, "SETTINGS", new Vector2(0, 410), 720, 60);

        float y = 300, step = 80, labelX = -250, controlX = 205;
        Row("RESOLUTION", A.iconGamepad);
        resolutionLabel = UiKit.Selector(root.transform, new Vector2(controlX, y), 470, () => StepResolution(-1), () => StepResolution(1), "Resolution");
        Next();
        Row("DISPLAY MODE", A.iconInfo);
        displayLabel = UiKit.Selector(root.transform, new Vector2(controlX, y), 470, ToggleDisplay, ToggleDisplay, "Display mode");
        Next();
        Row("MUSIC VOLUME", A.iconMusic);
        musicSlider = UiKit.Slider(root.transform, new Vector2(controlX - 30, y), new Vector2(380, 38), GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; RefreshLabels(); }, "Music volume");
        musicValue = UiKit.Text(root.transform, "", 26, UiKit.Ink, new Vector2(controlX + 205, y), new Vector2(80, 40), TextAlignmentOptions.Center, true, "Music value");
        Next();
        Row("SOUND EFFECTS", A.iconSound);
        effectsSlider = UiKit.Slider(root.transform, new Vector2(controlX - 30, y), new Vector2(380, 38), GameSettings.EffectsVolume, v => { GameSettings.EffectsVolume = v; RefreshLabels(); }, "Effects volume");
        effectsValue = UiKit.Text(root.transform, "", 26, UiKit.Ink, new Vector2(controlX + 205, y), new Vector2(80, 40), TextAlignmentOptions.Center, true, "Effects value");
        Next();
        Row("SOUNDTRACK", A.iconMusic);
        trackLabel = UiKit.Selector(root.transform, new Vector2(controlX, y), 470, () => { GameAudio.SelectTrack(GameSettings.MusicTrack - 1); RefreshLabels(); }, () => { GameAudio.SelectTrack(GameSettings.MusicTrack + 1); RefreshLabels(); }, "Soundtrack");
        Next();
        Row("GRAPHICS QUALITY", A.iconDiamond);
        graphicsLabel = UiKit.Selector(root.transform, new Vector2(controlX, y), 470, () => { GameSettings.GraphicsQuality = Mathf.Max(0, GameSettings.GraphicsQuality - 1); RefreshLabels(); }, () => { GameSettings.GraphicsQuality = Mathf.Min(2, GameSettings.GraphicsQuality + 1); RefreshLabels(); }, "Graphics quality");
        Next();
        Row("MOVE SPEED", A.iconFastForward);
        speedLabel = UiKit.Selector(root.transform, new Vector2(controlX, y), 470, () => { GameSettings.MoveSpeed = Mathf.Max(0, GameSettings.MoveSpeed - 1); RefreshLabels(); }, () => { GameSettings.MoveSpeed = Mathf.Min(3, GameSettings.MoveSpeed + 1); RefreshLabels(); }, "Move speed");
        Next();
        Row("RACE CAMERA", A.iconPeople);
        cameraLabel = UiKit.Selector(root.transform, new Vector2(controlX, y), 470, ToggleCamera, ToggleCamera, "Race camera");

        UiKit.Button(root.transform, "RESET", UiColor.Orange, new Vector2(-190, -385), new Vector2(300, 86), () => { GameSettings.ResetToDefaults(); GameAudio.EnsureMusic(); Sync(); }, 34, "Settings reset");
        UiKit.Button(root.transform, "BACK", UiColor.Green, new Vector2(190, -385), new Vector2(300, 86), Close, 36, "Settings back");
        root.SetActive(false);

        void Row(string label, Sprite icon)
        {
            UiKit.Badge(root.transform, icon, UiColor.Purple, new Vector2(labelX - 190, y), 56);
            UiKit.Text(root.transform, label, 30, UiKit.Ink, new Vector2(labelX + 20, y), new Vector2(340, 50), TextAlignmentOptions.Left, true, label + " label");
        }
        void Next() => y -= step;
    }

    public void Open()
    {
        Sync();
        root.SetActive(true);
        root.transform.SetAsLastSibling();
    }

    public void Close()
    {
        if (!root.activeSelf) return;
        GameSettings.Save();
        root.SetActive(false);
        onClose?.Invoke();
    }

    void Sync()
    {
        resolutions = GameSettings.AvailableResolutions();
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        effectsSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
        RefreshLabels();
    }

    void RefreshLabels()
    {
        var r = GameSettings.Resolution;
        resolutionLabel.text = r.x + " × " + r.y;
        displayLabel.text = GameSettings.Fullscreen ? "FULLSCREEN" : "WINDOWED";
        trackLabel.text = GameAudio.TrackName(GameSettings.MusicTrack);
        graphicsLabel.text = GameSettings.GraphicsQualityNames[GameSettings.GraphicsQuality];
        speedLabel.text = GameSettings.MoveSpeedNames[GameSettings.MoveSpeed];
        cameraLabel.text = GameSettings.CameraFollow ? "FOLLOW RACER" : "WHOLE BOARD";
        musicValue.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100) + "%";
        effectsValue.text = Mathf.RoundToInt(GameSettings.EffectsVolume * 100) + "%";
    }

    void StepResolution(int direction)
    {
        if (resolutions == null || resolutions.Count == 0) resolutions = GameSettings.AvailableResolutions();
        int index = resolutions.IndexOf(GameSettings.Resolution);
        index = Mathf.Clamp(index + direction, 0, resolutions.Count - 1);
        GameSettings.Resolution = resolutions[index];
        RefreshLabels();
    }

    void ToggleDisplay() { GameSettings.Fullscreen = !GameSettings.Fullscreen; RefreshLabels(); }
    void ToggleCamera() { GameSettings.CameraFollow = !GameSettings.CameraFollow; RefreshLabels(); }
}
