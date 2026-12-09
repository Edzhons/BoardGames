using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Character selection screen: choose which board game to play (Circus Islands or Lucky Strip), pick one of seven
/// animated characters, type a name, choose how many players and whether the others are CPU bots or friends
/// playing hot-seat on this PC. START loads the chosen game's scene.
/// </summary>
public class ChooseCharacterScript : MonoBehaviour
{
    public GameObject[] characters;
    public GameObject inputField;
    public TMP_Dropdown playerCountDropdown; // legacy field kept for scene compatibility (no longer used)
    public AudioClip[] menuMusicTracks = new AudioClip[5];
    public int playerCount = 3;
    public SceneChangerScript sceneChangerScript;

    const string OpponentModeKey = "OpponentMode", CharacterKey = "SelectedCharacter";

    int characterIndex;
    BoardGame game;
    bool hotSeat;
    bool layoutBuilt;
    TextMeshProUGUI playerCountLabel, playersHeading, opponentLabel, opponentHint, characterNameLabel, warningLabel;
    GameObject warning;
    readonly Dictionary<BoardGame, Image> gameCards = new Dictionary<BoardGame, Image>();
    readonly Dictionary<BoardGame, GameObject> gameChecks = new Dictionary<BoardGame, GameObject>();

    public bool HotSeat => hotSeat;
    public int CharacterIndex => characterIndex;
    public BoardGame Game => game;

    void Awake()
    {
        if (GetComponent<MainMenuSettingsController>() == null) gameObject.AddComponent<MainMenuSettingsController>();
        if (GetComponent<MainMenuLeaderboardController>() == null) gameObject.AddComponent<MainMenuLeaderboardController>();
        if (GetComponent<MenuBackdrop>() == null) gameObject.AddComponent<MenuBackdrop>();

        game = BoardGames.Selected;
        playerCount = BoardGames.PlayerCount(game);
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

    /// <summary>Switches between the board games; each one remembers its own player count.</summary>
    public void SetGame(BoardGame value)
    {
        if (game == value && layoutBuilt) { RefreshLabels(); return; }
        game = value;
        BoardGames.Selected = game;
        playerCount = BoardGames.PlayerCount(game);
        GameAudio.Play(CircusAssets.Get?.toggle, .7f);
        RefreshLabels();
    }

    public void SetPlayerCount(int count)
    {
        playerCount = Mathf.Clamp(count, BoardGames.MinPlayers(game), BoardGames.MaxPlayers(game));
        PlayerPrefs.SetInt(BoardGames.PlayerCountKey(game), playerCount);
        RefreshLabels();
    }

    void StepPlayerCount(int direction)
    {
        int min = BoardGames.MinPlayers(game), max = BoardGames.MaxPlayers(game);
        int next = playerCount + direction;
        if (next > max) next = min;
        if (next < min) next = max;
        SetPlayerCount(next);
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
        PlayerPrefs.SetInt(BoardGames.PlayerCountKey(game), playerCount);
        PlayerPrefs.SetInt(OpponentModeKey, hotSeat ? 1 : 0);
        BoardGames.Selected = game;
        PlayerPrefs.Save();
        sceneChangerScript.gameSceneName = BoardGames.Scene(game);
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
        var A = CircusAssets.Get;
        bool strip = game == BoardGame.LuckyStrip;
        foreach (var pair in gameCards)
        {
            bool selected = pair.Key == game;
            pair.Value.sprite = selected ? A.panelPink : A.panelCream;
            pair.Value.color = selected ? Color.white : new Color(1, 1, 1, .82f);
            gameChecks[pair.Key].SetActive(selected);
        }
        playersHeading.text = strip ? "PLAYERS" : "RACERS";
        playerCountLabel.text = playerCount == 1 ? "SOLO RUN" : playerCount + (strip ? " PLAYERS" : " RACERS");
        opponentLabel.text = hotSeat ? "HOT-SEAT" : "CPU BOTS";
        if (playerCount == 1) opponentHint.text = strip ? "Play alone and see how rich you can get." : "Race against the clock for a high score.";
        else if (hotSeat) opponentHint.text = strip ? "Friends share this PC and take turns betting." : "Friends share this PC and take turns rolling.";
        else opponentHint.text = strip ? "The other players bet and roll by themselves." : "The other racers roll the dice by themselves.";
        var character = A?.CharacterAt(characterIndex);
        characterNameLabel.text = character != null ? character.displayName.ToUpperInvariant() : "PLAYER " + (characterIndex + 1);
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
        UiKit.Panel(decor, "Selection card", A.panelYellow, new Vector2(0, -28), new Vector2(1260, 930));
        UiKit.Image(decor, "Stage spotlight", A.glowRingSprite, new Color(1, 1, .85f, .55f), new Vector2(270, -130), new Vector2(480, 480));
        UiKit.Ribbon(decor, "CHOOSE YOUR CHAMPION", new Vector2(0, 398), 820, 48).gameObject.AddComponent<UiWobble>().Let(w => { w.bob = 3; w.rotate = 1f; });

        // Top row: which board game (and so which scene) to play
        float cardX = -292;
        foreach (var g in BoardGames.All) { BuildGameCard(panel, g, new Vector2(cardX, 218)); cardX += 584; }

        // Left column: name, players, opponents
        const float leftX = -300;
        UiKit.Text(decor, "YOUR NAME", 28, UiKit.Ink, new Vector2(leftX, 108), new Vector2(380, 38), TextAlignmentOptions.Center, true);
        Move(panel, "NameField", new Vector2(leftX, 56), new Vector2(400, 72));
        playersHeading = UiKit.Text(decor, "RACERS", 28, UiKit.Ink, new Vector2(leftX, -22), new Vector2(380, 38), TextAlignmentOptions.Center, true, "Players heading");
        playerCountLabel = UiKit.Selector(decor, new Vector2(leftX, -72), 430, () => StepPlayerCount(-1), () => StepPlayerCount(1), "Player count");
        UiKit.Text(decor, "OPPONENTS", 28, UiKit.Ink, new Vector2(leftX, -150), new Vector2(380, 38), TextAlignmentOptions.Center, true);
        opponentLabel = UiKit.Selector(decor, new Vector2(leftX, -200), 430, () => SetHotSeat(!hotSeat), () => SetHotSeat(!hotSeat), "Opponent mode");
        opponentHint = UiKit.Text(decor, "", 21, UiKit.SoftInk, new Vector2(leftX, -262), new Vector2(450, 60), TextAlignmentOptions.Center, true, "Opponent hint");

        // Right column: character stage
        const float stageX = 270;
        Shift(panel, "Character", new Vector2(stageX, -95));
        Shift(panel, "Stage", new Vector2(stageX, -95));
        Move(panel, "PreviousButton", new Vector2(stageX - 215, -85), null);
        Move(panel, "NextButton", new Vector2(stageX + 215, -85), null);
        characterNameLabel = UiKit.OutlinedText(decor, "", 42, new Color32(255, 236, 120, 255), new Vector2(stageX, -290), new Vector2(460, 56), TextAlignmentOptions.Center, .28f, "Character name");
        UiKit.Text(decor, "Idle  •  Walk  •  Emote  •  Hurt", 20, UiKit.SoftInk, new Vector2(stageX, -330), new Vector2(460, 30), TextAlignmentOptions.Center, true, "Animation hint");
        Move(panel, "CancelButton", new Vector2(588, 398), null);

        var oldPlay = panel.Find("PlayButton");
        if (oldPlay != null) oldPlay.gameObject.SetActive(false);
        UiKit.Button(panel, "START THE SHOW!", UiColor.Green, new Vector2(0, -412), new Vector2(520, 100), Play, 44, "Start race button");

        warning = UiKit.Image(panel, "Name warning", A.buttonRed, Color.white, new Vector2(leftX, 4), new Vector2(420, 52), true, 2.4f).gameObject;
        warningLabel = UiKit.OutlinedText(warning.transform, "", 22, Color.white, new Vector2(0, 2), new Vector2(390, 44), TextAlignmentOptions.Center, .2f, "Warning text");
        warning.SetActive(false);

        var stage = panel.Find("Stage");
        if (stage != null)
            foreach (Transform tile in stage) tile.gameObject.SetActive(tile.name == "Tile1");

        layoutBuilt = true;
    }

    /// <summary>A clickable card with a picture of the board, its name and a one-line description.</summary>
    void BuildGameCard(Transform panel, BoardGame g, Vector2 position)
    {
        var A = CircusAssets.Get;
        var card = UiKit.Image(panel, "Game card " + g, A.panelCream, Color.white, position, new Vector2(564, 156), true, 2.4f);
        card.raycastTarget = true;
        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = card;
        var colors = button.colors; colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f); colors.pressedColor = new Color(.85f, .85f, .85f); button.colors = colors;
        button.onClick.AddListener(() => SetGame(g));
        card.gameObject.AddComponent<ButtonFx>();
        gameCards[g] = card;

        var frame = UiKit.Image(card.transform, "Preview frame", A.panelBlue, Color.white, new Vector2(-160, 0), new Vector2(226, 132), true, 4f);
        var preview = A.Preview(g);
        if (preview != null)
        {
            var mask = UiKit.Image(frame.transform, "Preview mask", A.panelBlue, Color.white, Vector2.zero, new Vector2(212, 118), true, 4f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            UiKit.Image(mask.transform, "Preview", preview, Color.white, Vector2.zero, new Vector2(212, 120)).preserveAspect = false;
        }
        else UiKit.Image(frame.transform, "Preview icon", g == BoardGame.LuckyStrip ? A.iconCoin : A.iconFlag, Color.white, Vector2.zero, new Vector2(70, 70));

        var title = UiKit.OutlinedText(card.transform, BoardGames.Title(g), 34, new Color32(255, 236, 120, 255), new Vector2(116, 30), new Vector2(300, 50), TextAlignmentOptions.Left, .26f, "Game title");
        title.textWrappingMode = TextWrappingModes.NoWrap; title.enableAutoSizing = true; title.fontSizeMin = 20; title.fontSizeMax = 34;
        string players = BoardGames.MinPlayers(g) + "–" + BoardGames.MaxPlayers(g) + " players";
        var tagline = UiKit.Text(card.transform, BoardGames.Tagline(g) + "\n<color=#8A6A45>" + players + "</color>", 19, UiKit.Ink, new Vector2(116, -22), new Vector2(300, 68), TextAlignmentOptions.TopLeft, true, "Game tagline");
        tagline.enableAutoSizing = true; tagline.fontSizeMin = 13; tagline.fontSizeMax = 19; // shrink to stay inside the card
        var check = UiKit.Badge(card.transform, A.iconCheck, UiColor.Green, new Vector2(262, 58), 52);
        gameChecks[g] = check.gameObject;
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
