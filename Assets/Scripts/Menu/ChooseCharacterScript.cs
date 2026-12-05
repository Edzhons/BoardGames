using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Character selection screen: pick one of seven animated racers, type a name, choose how many racers
/// and whether the other racers are CPU bots or friends playing hot-seat on this PC.
/// </summary>
public class ChooseCharacterScript : MonoBehaviour
{
    public GameObject[] characters;
    public GameObject inputField;
    public TMP_Dropdown playerCountDropdown; // legacy field kept for scene compatibility (no longer used)
    public AudioClip[] menuMusicTracks = new AudioClip[5];
    public int playerCount = 3;
    public SceneChangerScript sceneChangerScript;

    const string PlayerCountKey = "PlayerCount", OpponentModeKey = "OpponentMode", CharacterKey = "SelectedCharacter";

    int characterIndex;
    bool hotSeat;
    bool layoutBuilt;
    TextMeshProUGUI playerCountLabel, opponentLabel, opponentHint, characterNameLabel, warningLabel;
    GameObject warning;

    public bool HotSeat => hotSeat;
    public int CharacterIndex => characterIndex;

    void Awake()
    {
        if (GetComponent<MainMenuSettingsController>() == null) gameObject.AddComponent<MainMenuSettingsController>();
        if (GetComponent<MainMenuLeaderboardController>() == null) gameObject.AddComponent<MainMenuLeaderboardController>();
        if (GetComponent<MenuBackdrop>() == null) gameObject.AddComponent<MenuBackdrop>();

        playerCount = Mathf.Clamp(PlayerPrefs.GetInt(PlayerCountKey, playerCount), 1, 7);
        hotSeat = PlayerPrefs.GetInt(OpponentModeKey, 0) == 1;
        characterIndex = Mathf.Clamp(PlayerPrefs.GetInt(CharacterKey, 0), 0, characters.Length - 1);
        for (int i = 0; i < characters.Length; i++) characters[i].SetActive(i == characterIndex);

        var nameInput = inputField != null ? inputField.GetComponent<TMP_InputField>() : null;
        if (nameInput != null)
        {
            nameInput.characterLimit = 14;
            nameInput.onValueChanged.AddListener(_ => HideWarning());
            nameInput.onSubmit.AddListener(_ => Play());
        }
        BuildLayout();
        RefreshLabels();
    }

    public void NextCharacter() => ShowCharacter(characterIndex + 1);
    public void PreviousCharacter() => ShowCharacter(characterIndex - 1);

    void ShowCharacter(int index)
    {
        characters[characterIndex].SetActive(false);
        characterIndex = (index % characters.Length + characters.Length) % characters.Length;
        characters[characterIndex].SetActive(true);
        RefreshLabels();
    }

    public void SetPlayerCount(int count)
    {
        playerCount = Mathf.Clamp(count, 1, 7);
        PlayerPrefs.SetInt(PlayerCountKey, playerCount);
        RefreshLabels();
    }

    public void SetHotSeat(bool value)
    {
        hotSeat = value;
        PlayerPrefs.SetInt(OpponentModeKey, hotSeat ? 1 : 0);
        RefreshLabels();
    }

    public void Play()
    {
        if (inputField == null || sceneChangerScript == null) { Debug.LogError("Character selection needs an input field and a scene changer."); return; }
        var nameInput = inputField.GetComponent<TMP_InputField>();
        string characterName = nameInput != null ? nameInput.text.Trim() : "";
        if (characterName.Length < 2)
        {
            ShowWarning(characterName.Length == 0 ? "TYPE A NAME TO START THE SHOW" : "NAME NEEDS AT LEAST 2 LETTERS");
            if (nameInput != null) nameInput.ActivateInputField();
            GameAudio.Play(CircusAssets.Get?.bad, .6f);
            return;
        }
        HideWarning();
        PlayerPrefs.SetInt(CharacterKey, characterIndex);
        PlayerPrefs.SetString("PlayerName", characterName);
        PlayerPrefs.SetInt(PlayerCountKey, playerCount);
        PlayerPrefs.SetInt(OpponentModeKey, hotSeat ? 1 : 0);
        PlayerPrefs.Save();
        sceneChangerScript.StartGame(characterIndex, characterName, playerCount);
    }

    /// <summary>Called when the selection screen opens (from SetActiveScript).</summary>
    public void BeginSelection()
    {
        HideWarning();
        var nameInput = inputField != null ? inputField.GetComponent<TMP_InputField>() : null;
        if (nameInput != null && string.IsNullOrWhiteSpace(nameInput.text))
            nameInput.SetTextWithoutNotify(PlayerPrefs.GetString("PlayerName", ""));
    }

    void RefreshLabels()
    {
        if (!layoutBuilt) return;
        playerCountLabel.text = playerCount == 1 ? "SOLO RUN" : playerCount + " RACERS";
        opponentLabel.text = hotSeat ? "HOT-SEAT" : "CPU BOTS";
        opponentHint.text = playerCount == 1 ? "Race against the clock for a high score."
            : hotSeat ? "Friends share this PC and take turns rolling." : "The other racers roll the dice by themselves.";
        var character = CircusAssets.Get?.CharacterAt(characterIndex);
        characterNameLabel.text = character != null ? character.displayName.ToUpperInvariant() : "RACER " + (characterIndex + 1);
    }

    void ShowWarning(string message)
    {
        if (warning == null) return;
        warningLabel.text = message;
        warning.SetActive(true);
    }

    void HideWarning() { if (warning != null) warning.SetActive(false); }

    /// <summary>Re-arranges the scene's selection widgets and adds the new controls in the shared cartoon style.</summary>
    void BuildLayout()
    {
        Transform panel = null;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "CharacterSelect") { panel = t; break; }
        if (panel == null || CircusAssets.Get == null) return;
        var A = CircusAssets.Get;

        var decor = UiKit.Rect(panel, "Selection layout", Vector2.zero, Vector2.one);
        decor.SetAsFirstSibling();
        UiKit.Panel(decor, "Selection card", A.panelYellow, new Vector2(0, -20), new Vector2(1240, 840));
        UiKit.Image(decor, "Stage spotlight", A.glowRingSprite, new Color(1, 1, .85f, .55f), new Vector2(270, -10), new Vector2(520, 520));
        UiKit.Ribbon(decor, "CHOOSE YOUR CHAMPION", new Vector2(0, 375), 860, 50).gameObject.AddComponent<UiWobble>().Let(w => { w.bob = 3; w.rotate = 1f; });

        // Left column: name, racers, opponents
        const float leftX = -300;
        UiKit.Text(decor, "YOUR NAME", 30, UiKit.Ink, new Vector2(leftX, 255), new Vector2(380, 40), TextAlignmentOptions.Center, true);
        Move(panel, "NameField", new Vector2(leftX, 195), new Vector2(400, 76));
        UiKit.Text(decor, "RACERS", 30, UiKit.Ink, new Vector2(leftX, 100), new Vector2(380, 40), TextAlignmentOptions.Center, true);
        playerCountLabel = UiKit.Selector(decor, new Vector2(leftX, 45), 430, () => SetPlayerCount(playerCount == 1 ? 7 : playerCount - 1), () => SetPlayerCount(playerCount == 7 ? 1 : playerCount + 1), "Player count");
        UiKit.Text(decor, "OPPONENTS", 30, UiKit.Ink, new Vector2(leftX, -55), new Vector2(380, 40), TextAlignmentOptions.Center, true);
        opponentLabel = UiKit.Selector(decor, new Vector2(leftX, -110), 430, () => SetHotSeat(!hotSeat), () => SetHotSeat(!hotSeat), "Opponent mode");
        opponentHint = UiKit.Text(decor, "", 22, UiKit.SoftInk, new Vector2(leftX, -172), new Vector2(430, 60), TextAlignmentOptions.Center, true, "Opponent hint");

        // Right column: character stage
        const float stageX = 270;
        Shift(panel, "Character", new Vector2(stageX, 30));
        Shift(panel, "Stage", new Vector2(stageX, 30));
        Move(panel, "PreviousButton", new Vector2(stageX - 220, 40), null);
        Move(panel, "NextButton", new Vector2(stageX + 220, 40), null);
        characterNameLabel = UiKit.OutlinedText(decor, "", 44, new Color32(255, 236, 120, 255), new Vector2(stageX, -175), new Vector2(460, 60), TextAlignmentOptions.Center, .28f, "Character name");
        UiKit.Text(decor, "Idle  •  Walk  •  Emote  •  Hurt", 20, UiKit.SoftInk, new Vector2(stageX, -218), new Vector2(460, 30), TextAlignmentOptions.Center, true, "Animation hint");
        Move(panel, "CancelButton", new Vector2(575, 360), null);

        var oldPlay = panel.Find("PlayButton");
        if (oldPlay != null) oldPlay.gameObject.SetActive(false);
        UiKit.Button(panel, "START THE SHOW!", UiColor.Green, new Vector2(0, -330), new Vector2(520, 110), Play, 46, "Start race button");

        warning = UiKit.Image(panel, "Name warning", A.buttonRed, Color.white, new Vector2(leftX, 130), new Vector2(420, 56), true, 2.4f).gameObject;
        warningLabel = UiKit.OutlinedText(warning.transform, "", 22, Color.white, new Vector2(0, 2), new Vector2(390, 44), TextAlignmentOptions.Center, .2f, "Warning text");
        warning.SetActive(false);

        var stage = panel.Find("Stage");
        if (stage != null)
            foreach (Transform tile in stage) tile.gameObject.SetActive(tile.name == "Tile1");

        layoutBuilt = true;
    }

    static void Move(Transform panel, string child, Vector2 position, Vector2? size)
    {
        var t = panel.Find(child) as RectTransform;
        if (t == null) return;
        t.anchorMin = t.anchorMax = new Vector2(.5f, .5f);
        t.anchoredPosition = position;
        if (size.HasValue) t.sizeDelta = size.Value;
        t.SetAsLastSibling();
    }

    static void Shift(Transform panel, string child, Vector2 offset)
    {
        var t = panel.Find(child) as RectTransform;
        if (t != null) t.anchoredPosition += offset;
    }
}
