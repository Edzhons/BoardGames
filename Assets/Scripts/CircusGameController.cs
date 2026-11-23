using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CircusGameController : MonoBehaviour
{
    const int FinishSpace = 20;

    public int PlayerCount => players.Count;
    public int TotalSpacesMoved { get; private set; }

    static readonly Color32[] PlayerColors =
    {
        new Color32(239, 93, 95, 255),
        new Color32(74, 177, 219, 255),
        new Color32(255, 194, 82, 255),
        new Color32(147, 112, 219, 255),
        new Color32(76, 197, 139, 255),
        new Color32(244, 132, 65, 255),
        new Color32(226, 112, 173, 255)
    };

    sealed class PlayerState
    {
        public string name;
        public int characterIndex;
        public int position;
        public Color color;
    }

    readonly List<PlayerState> players = new List<PlayerState>();
    readonly List<RectTransform> trackSpaces = new List<RectTransform>();
    readonly List<TextMeshProUGUI> tokens = new List<TextMeshProUGUI>();
    readonly List<TextMeshProUGUI> rosterRows = new List<TextMeshProUGUI>();

    SaveLoadScript saveLoad;
    SceneChangerScript sceneChanger;
    TextMeshProUGUI currentPlayerText;
    TextMeshProUGUI messageText;
    TextMeshProUGUI diceText;
    Button rollButton;
    int currentPlayerIndex;
    bool isRolling;
    bool hasWinner;

    void Start()
    {
        saveLoad = GetComponent<SaveLoadScript>();
        sceneChanger = GetComponent<SceneChangerScript>();
        if (saveLoad != null)
            saveLoad.LoadPlayerData();

        CreatePlayers();
        BuildInterface();
        RefreshInterface();
    }

    void CreatePlayers()
    {
        SaveLoadScript.GameData saved = saveLoad != null ? saveLoad.Data : null;
        int savedCount = saved != null && saved.playerCount > 0
            ? saved.playerCount
            : PlayerPrefs.GetInt("PlayerCount", 3);
        int count = Mathf.Clamp(savedCount, 1, 7);
        int selectedCharacter = saved != null
            ? saved.characterIndex
            : PlayerPrefs.GetInt("SelectedCharacter", 0);
        string firstName = saved != null && !string.IsNullOrWhiteSpace(saved.characterName)
            ? saved.characterName
            : PlayerPrefs.GetString("PlayerName", "Player 1");

        for (int i = 0; i < count; i++)
        {
            players.Add(new PlayerState
            {
                name = i == 0 ? firstName : "Player " + (i + 1),
                characterIndex = (selectedCharacter + i) % 7,
                position = 0,
                color = PlayerColors[i]
            });
        }
    }

    void BuildInterface()
    {
        var canvasObject = new GameObject("Circus Race Interface",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();
        CreatePanel("Soft night overlay", root, Vector2.zero, new Vector2(1920f, 1080f),
            new Color(0.035f, 0.055f, 0.09f, 0.47f), true);

        CreatePanel("Header", root, new Vector2(0f, 486f), new Vector2(1920f, 108f),
            new Color32(22, 25, 42, 240), true);
        CreateText("Game title", root, "THE GRAND CIRCUS RACE", 35f,
            new Color32(255, 218, 151, 255), FontStyles.Bold,
            new Vector2(0f, 501f), new Vector2(800f, 54f), TextAlignmentOptions.Center);
        CreateText("Game subtitle", root, "Roll, ride the lucky spots, and reach the big top first!", 18f,
            new Color32(222, 224, 232, 255), FontStyles.Normal,
            new Vector2(0f, 462f), new Vector2(780f, 32f), TextAlignmentOptions.Center);

        CreatePanel("Player roster panel", root, new Vector2(-815f, 8f), new Vector2(270f, 465f),
            new Color32(24, 31, 47, 236), false);
        CreateText("Roster title", root, "RACERS", 23f, new Color32(255, 218, 151, 255),
            FontStyles.Bold, new Vector2(-815f, 195f), new Vector2(220f, 38f), TextAlignmentOptions.Center);

        for (int i = 0; i < players.Count; i++)
        {
            TextMeshProUGUI row = CreateText("Racer " + (i + 1), root, string.Empty, 16f,
                Color.white, FontStyles.Normal,
                new Vector2(-815f, 145f - i * 43f), new Vector2(230f, 36f), TextAlignmentOptions.Left);
            rosterRows.Add(row);
        }

        CreatePanel("Turn panel", root, new Vector2(815f, 28f), new Vector2(290f, 415f),
            new Color32(24, 31, 47, 236), false);
        CreateText("Turn label", root, "ON THE TRACK", 20f, new Color32(255, 218, 151, 255),
            FontStyles.Bold, new Vector2(815f, 185f), new Vector2(255f, 36f), TextAlignmentOptions.Center);
        currentPlayerText = CreateText("Current racer", root, string.Empty, 24f,
            Color.white, FontStyles.Bold, new Vector2(815f, 135f), new Vector2(255f, 70f), TextAlignmentOptions.Center);
        diceText = CreateText("Dice result", root, "?", 86f, new Color32(255, 218, 151, 255),
            FontStyles.Bold, new Vector2(815f, 42f), new Vector2(150f, 110f), TextAlignmentOptions.Center);
        messageText = CreateText("Race message", root, string.Empty, 18f,
            new Color32(223, 228, 237, 255), FontStyles.Normal,
            new Vector2(815f, -48f), new Vector2(250f, 80f), TextAlignmentOptions.Center);

        CreatePanel("Center board panel", root, new Vector2(0f, -8f), new Vector2(430f, 270f),
            new Color32(18, 24, 39, 225), false);
        CreateText("Board prompt", root, "CIRCUS TRACK", 20f, new Color32(255, 218, 151, 255),
            FontStyles.Bold, new Vector2(0f, 70f), new Vector2(360f, 36f), TextAlignmentOptions.Center);
        CreateText("Board instructions", root, "Stars boost you ahead.\nTraps send you back.", 17f,
            new Color32(227, 230, 237, 255), FontStyles.Normal,
            new Vector2(0f, 15f), new Vector2(350f, 80f), TextAlignmentOptions.Center);
        CreateText("Finish rule", root, "First racer to space 20 wins", 15f,
            new Color32(190, 199, 214, 255), FontStyles.Normal,
            new Vector2(0f, -76f), new Vector2(350f, 32f), TextAlignmentOptions.Center);

        BuildTrack(root);
        BuildTokens(root);

        rollButton = CreateButton(root, "Roll dice", "ROLL DICE", new Vector2(815f, -250f),
            new Vector2(220f, 62f), new Color32(224, 111, 54, 255), RollDice);
        CreateButton(root, "Back to menu", "MAIN MENU", new Vector2(-815f, -455f),
            new Vector2(230f, 58f), new Color32(70, 82, 105, 255), ReturnToMenu);
        CreateButton(root, "New race", "NEW RACE", new Vector2(815f, -455f),
            new Vector2(230f, 58f), new Color32(72, 137, 121, 255), RestartRace);

        GameObject oldLoadButton = GameObject.Find("LoadData");
        if (oldLoadButton != null)
            oldLoadButton.SetActive(false);
        GameObject oldMenuButton = GameObject.Find("ToMenuButton");
        if (oldMenuButton != null)
            oldMenuButton.SetActive(false);
    }

    void BuildTrack(RectTransform root)
    {
        for (int i = 0; i <= FinishSpace; i++)
        {
            float angle = -Mathf.PI * 0.5f + (Mathf.PI * 2f * i / FinishSpace);
            Vector2 position = new Vector2(Mathf.Cos(angle) * 625f, Mathf.Sin(angle) * 325f);
            Color32 color = i == 0 || i == FinishSpace
                ? new Color32(242, 179, 64, 255)
                : IsLuckySpace(i) ? new Color32(71, 157, 117, 255)
                : IsTrapSpace(i) ? new Color32(183, 75, 75, 255)
                : (i % 2 == 0 ? new Color32(241, 225, 197, 255) : new Color32(224, 208, 180, 255));

            RectTransform space = CreatePanel("Track space " + i, root, position,
                new Vector2(66f, 66f), color, false);
            trackSpaces.Add(space);

            string label = i == 0 ? "GO" : i == FinishSpace ? "END"
                : IsLuckySpace(i) ? "+2" : IsTrapSpace(i) ? "-2" : i.ToString();
            CreateText("Space label " + i, space, label, i == 0 || i == FinishSpace ? 15f : 19f,
                i == 0 || i == FinishSpace || IsLuckySpace(i) || IsTrapSpace(i)
                    ? Color.white : new Color32(46, 50, 63, 255),
                FontStyles.Bold, Vector2.zero, new Vector2(62f, 62f), TextAlignmentOptions.Center);
        }
    }

    void BuildTokens(RectTransform root)
    {
        for (int i = 0; i < players.Count; i++)
        {
            TextMeshProUGUI token = CreateText("Racer token " + (i + 1), root, "●", 32f,
                players[i].color, FontStyles.Bold, Vector2.zero, new Vector2(34f, 34f), TextAlignmentOptions.Center);
            token.outlineWidth = 0.18f;
            token.outlineColor = new Color32(18, 24, 39, 255);
            tokens.Add(token);
        }
    }

    void RefreshInterface()
    {
        if (players.Count == 0)
            return;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerState player = players[i];
            string selected = i == 0 ? "  •  selected character" : "  •  character " + (player.characterIndex + 1);
            rosterRows[i].text = "<color=#" + ColorUtility.ToHtmlStringRGB(player.color) + ">●</color>  "
                + player.name + selected + "\n<size=12>Space " + player.position + " / " + FinishSpace + "</size>";
            rosterRows[i].fontSize = 15f;

            int sameSpaceIndex = 0;
            for (int j = 0; j < i; j++)
                if (players[j].position == player.position)
                    sameSpaceIndex++;

            RectTransform tokenRect = tokens[i].rectTransform;
            tokenRect.SetParent(trackSpaces[player.position], false);
            tokenRect.anchorMin = new Vector2(0.5f, 0.5f);
            tokenRect.anchorMax = new Vector2(0.5f, 0.5f);
            tokenRect.anchoredPosition = new Vector2((sameSpaceIndex % 3 - 1) * 17f,
                (sameSpaceIndex / 3) * 15f - 8f);
        }

        if (!hasWinner)
        {
            PlayerState active = players[currentPlayerIndex];
            currentPlayerText.text = active.name;
            currentPlayerText.color = active.color;
            if (messageText.text == string.Empty)
                messageText.text = "Choose your move.";
        }

        if (rollButton != null)
            rollButton.interactable = !isRolling && !hasWinner;
    }

    void RollDice()
    {
        if (!isRolling && !hasWinner)
            StartCoroutine(RollDiceRoutine());
    }

    IEnumerator RollDiceRoutine()
    {
        isRolling = true;
        RefreshInterface();

        int result = 1;
        for (int i = 0; i < 12; i++)
        {
            result = Random.Range(1, 7);
            diceText.text = result.ToString();
            yield return new WaitForSecondsRealtime(0.055f + i * 0.006f);
        }

        PlayerState player = players[currentPlayerIndex];
        int next = player.position + result;
        int previousPosition = player.position;
        string eventMessage = player.name + " rolled " + result + ".";

        if (next >= FinishSpace)
        {
            player.position = FinishSpace;
            hasWinner = true;
            currentPlayerText.text = "CIRCUS CHAMPION!";
            currentPlayerText.color = player.color;
            messageText.text = player.name + " wins the race!";
        }
        else
        {
            player.position = next;
            if (IsLuckySpace(next))
            {
                player.position = Mathf.Min(FinishSpace, next + 2);
                eventMessage += " Lucky star! Move ahead 2 spaces.";
            }
            else if (IsTrapSpace(next))
            {
                player.position = Mathf.Max(0, next - 2);
                eventMessage += " Big top trap! Move back 2 spaces.";
            }

            currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
            messageText.text = eventMessage;
            currentPlayerText.text = players[currentPlayerIndex].name;
            currentPlayerText.color = players[currentPlayerIndex].color;
        }

        TotalSpacesMoved += Mathf.Abs(player.position - previousPosition);
        diceText.text = result.ToString();
        isRolling = false;
        RefreshInterface();
    }

    void RestartRace()
    {
        for (int i = 0; i < players.Count; i++)
            players[i].position = 0;

        currentPlayerIndex = 0;
        hasWinner = false;
        isRolling = false;
        diceText.text = "?";
        messageText.text = "New race! " + players[0].name + " rolls first.";
        RefreshInterface();
    }

    void ReturnToMenu()
    {
        if (sceneChanger != null)
            sceneChanger.ToMainMenu();
        else
            SceneManager.LoadScene("MainMenu");
    }

    static bool IsLuckySpace(int space)
    {
        return space == 4 || space == 9 || space == 14;
    }

    static bool IsTrapSpace(int space)
    {
        return space == 7 || space == 12 || space == 17;
    }

    static RectTransform CreatePanel(string name, RectTransform parent, Vector2 position,
        Vector2 size, Color color, bool stretchWidth)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.pivot = new Vector2(0.5f, 0.5f);
        if (name == "Soft night overlay")
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else if (stretchWidth)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, position.y);
            rect.sizeDelta = new Vector2(0f, size.y);
        }
        else
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static TextMeshProUGUI CreateText(string name, Transform parent, string value, float fontSize,
        Color color, FontStyles style, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    static Button CreateButton(RectTransform parent, string name, string caption, Vector2 position,
        Vector2 size, Color color, UnityEngine.Events.UnityAction action)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        Button button = gameObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.17f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.15f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(action);

        TextMeshProUGUI label = CreateText("Label", rect, caption, 18f, Color.white,
            FontStyles.Bold, Vector2.zero, size - new Vector2(20f, 8f), TextAlignmentOptions.Center);
        label.raycastTarget = false;
        return button;
    }
}
