using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens the shared settings panel from the main menu and starts the menu music.</summary>
public sealed class MainMenuSettingsController : MonoBehaviour
{
    SettingsPanel panel;

    void Awake()
    {
        // The persistent GameAudio player owns the music so it can continue into the race.
        var sceneMusic = GameObject.Find("BackgroundMusic");
        if (sceneMusic != null && sceneMusic.TryGetComponent(out AudioSource source)) { source.Stop(); source.enabled = false; }
        GameAudio.EnsureMusic();

        var canvas = UiKit.CreateCanvas("Main Menu Settings", 80);
        panel = new SettingsPanel(canvas.transform, null);
        var buttonObject = GameObject.Find("SettingsButton");
        if (buttonObject != null && buttonObject.TryGetComponent(out Button button)) button.onClick.AddListener(panel.Open);
        else Debug.LogWarning("Main menu Settings button was not found.");
    }

    void Update()
    {
        if (panel != null && panel.IsOpen && Input.GetKeyDown(KeyCode.Escape)) panel.Close();
    }

    public void Open() => panel?.Open();
}
