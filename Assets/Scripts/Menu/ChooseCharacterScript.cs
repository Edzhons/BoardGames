using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ChooseCharacterScript : MonoBehaviour
{
    public GameObject[] characters;
    int characterIndex;

    public GameObject inputField;
    public TMP_Dropdown playerCountDropdown;
    GameObject nameWarning;
    string characterName;
    public int playerCount = 3;
    public SceneChangerScript sceneChangerScript;
    static Sprite selectionStar;

    const string PlayerCountKey = "PlayerCount";

    void Awake()
    {
        if (GetComponent<MainMenuSettingsController>() == null)
            gameObject.AddComponent<MainMenuSettingsController>();
        if (GetComponent<MainMenuLeaderboardController>() == null)
            gameObject.AddComponent<MainMenuLeaderboardController>();

        characterIndex = 0;
        foreach (GameObject character in characters)
        {
            character.SetActive(false);
        }

        characters[characterIndex].SetActive(true);
        PrepareNameInput();
        SetupPlayerCountDropdown();
        BuildSelectionDecorations();
    }

    public void NextCharacter()
    {
        characters[characterIndex].SetActive(false);
        characterIndex++;
        if (characterIndex == characters.Length)
            characterIndex = 0;
        characters[characterIndex].SetActive(true);
        Debug.Log(characterIndex);
    }

    public void PreviousCharacter()
    {
        characters[characterIndex].SetActive(false);
        characterIndex--;
        if (characterIndex == -1)
            characterIndex = characters.Length - 1;

        characters[characterIndex].SetActive(true);
        Debug.Log(characterIndex);
    }

    public void Play()
    {
        if (inputField == null || sceneChangerScript == null)
        {
            Debug.LogError("Character selection needs an input field and a scene changer.");
            return;
        }

        var nameInput = inputField.GetComponent<TMP_InputField>();
        if (nameInput == null)
        {
            Debug.LogError("The assigned name field does not contain a TextMeshPro input field.");
            return;
        }

        characterName = nameInput.text.Trim();
        if (string.IsNullOrWhiteSpace(characterName))
        {
            nameInput.SetTextWithoutNotify(string.Empty);
            if (nameInput.placeholder is TMP_Text placeholder)
            {
                placeholder.text = "Name is required";
                placeholder.color = new Color32(190, 35, 48, 255);
                placeholder.fontStyle = FontStyles.Bold;
            }

            ShowNameWarning();
            nameInput.ActivateInputField();
            return;
        }

        HideNameWarning();
        nameInput.text = characterName;
        PlayerPrefs.SetInt("SelectedCharacter", characterIndex);
        PlayerPrefs.SetString("PlayerName", characterName);
        PlayerPrefs.SetInt("PlayerCount", playerCount);
        PlayerPrefs.Save();
        sceneChangerScript.StartGame(characterIndex, characterName, playerCount);
    }

    public void BeginSelection()
    {
        if (inputField == null)
            return;

        var nameInput = inputField.GetComponent<TMP_InputField>();
        if (nameInput == null)
            return;

        nameInput.SetTextWithoutNotify(string.Empty);
        HideNameWarning();
        if (nameInput.placeholder is TMP_Text placeholder)
        {
            placeholder.text = "Enter name";
            placeholder.color = new Color32(50, 50, 50, 128);
            placeholder.fontStyle = FontStyles.Italic;
        }
    }

    void PrepareNameInput()
    {
        if (inputField == null)
            return;

        var nameInput = inputField.GetComponent<TMP_InputField>();
        if (nameInput != null)
        {
            nameInput.onValueChanged.RemoveListener(OnNameEdited);
            nameInput.onValueChanged.AddListener(OnNameEdited);
        }
    }

    void ShowNameWarning()
    {
        if (nameWarning == null)
        {
            nameWarning = new GameObject("NameRequiredWarning", typeof(RectTransform), typeof(Image), typeof(Outline));
            nameWarning.transform.SetParent(inputField.transform, false);

            RectTransform warningRect = nameWarning.GetComponent<RectTransform>();
            warningRect.anchorMin = new Vector2(0.5f, 0.5f);
            warningRect.anchorMax = new Vector2(0.5f, 0.5f);
            warningRect.anchoredPosition = new Vector2(0f, -48f);
            warningRect.sizeDelta = new Vector2(310f, 36f);

            Image warningImage = nameWarning.GetComponent<Image>();
            warningImage.color = new Color32(91, 20, 32, 245);
            warningImage.raycastTarget = false;

            Outline warningOutline = nameWarning.GetComponent<Outline>();
            warningOutline.effectColor = new Color32(255, 91, 104, 255);
            warningOutline.effectDistance = new Vector2(2f, 2f);

            var messageObject = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            messageObject.transform.SetParent(nameWarning.transform, false);
            RectTransform messageRect = messageObject.GetComponent<RectTransform>();
            messageRect.anchorMin = Vector2.zero;
            messageRect.anchorMax = Vector2.one;
            messageRect.offsetMin = new Vector2(8f, 2f);
            messageRect.offsetMax = new Vector2(-8f, -2f);

            TextMeshProUGUI message = messageObject.GetComponent<TextMeshProUGUI>();
            message.font = TMP_Settings.defaultFontAsset;
            message.text = "TYPE A NICKNAME TO CONTINUE";
            message.fontSize = 15f;
            message.fontStyle = FontStyles.Bold;
            message.color = Color.white;
            message.alignment = TextAlignmentOptions.Center;
            message.raycastTarget = false;
        }

        nameWarning.SetActive(true);
    }

    void OnNameEdited(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            HideNameWarning();
    }

    void HideNameWarning()
    {
        if (nameWarning != null)
            nameWarning.SetActive(false);
    }

    void SetupPlayerCountDropdown()
    {
        playerCount = Mathf.Clamp(PlayerPrefs.GetInt(PlayerCountKey, playerCount), 1, 7);

        if (playerCountDropdown == null)
        {
            Transform selectionPanel = null;
            foreach (Transform child in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (child.name == "CharacterSelect")
                {
                    selectionPanel = child;
                    break;
                }
            }

            if (selectionPanel == null)
            {
                Debug.LogError("Could not find the CharacterSelect panel for the player-count dropdown.");
                return;
            }

            GameObject dropdownObject = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            dropdownObject.name = "PlayerCountDropdown";
            dropdownObject.transform.SetParent(selectionPanel, false);

            var cardObject = new GameObject("PlayerCountCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            cardObject.transform.SetParent(selectionPanel, false);
            RectTransform cardRect = cardObject.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(-125f, -237f);
            cardRect.sizeDelta = new Vector2(260f, 100f);
            cardObject.transform.SetAsFirstSibling();
            Image cardImage = cardObject.GetComponent<Image>();
            cardImage.color = new Color32(38, 29, 48, 225);
            cardImage.raycastTarget = false;
            Outline cardOutline = cardObject.GetComponent<Outline>();
            cardOutline.effectColor = new Color32(255, 201, 87, 255);
            cardOutline.effectDistance = new Vector2(2f, 2f);

            RectTransform dropdownRect = dropdownObject.GetComponent<RectTransform>();
            dropdownRect.anchorMin = new Vector2(0.5f, 0.5f);
            dropdownRect.anchorMax = new Vector2(0.5f, 0.5f);
            dropdownRect.pivot = new Vector2(0.5f, 0.5f);
            dropdownRect.anchoredPosition = new Vector2(-125f, -251f);
            dropdownRect.sizeDelta = new Vector2(220f, 46f);

            playerCountDropdown = dropdownObject.GetComponent<TMP_Dropdown>();
            playerCountDropdown.captionText.color = new Color32(255, 246, 225, 255);
            playerCountDropdown.captionText.fontSize = 22f;
            playerCountDropdown.captionText.fontStyle = FontStyles.Bold;
            playerCountDropdown.itemText.fontSize = 19f;

            Image dropdownBackground = dropdownObject.GetComponent<Image>();
            dropdownBackground.color = new Color32(62, 45, 70, 255);
            Transform defaultArrow = dropdownObject.transform.Find("Arrow");
            if (defaultArrow != null)
            {
                Image defaultArrowImage = defaultArrow.GetComponent<Image>();
                if (defaultArrowImage != null)
                    defaultArrowImage.color = dropdownBackground.color;
            }
            Outline dropdownOutline = dropdownObject.AddComponent<Outline>();
            dropdownOutline.effectColor = new Color32(255, 201, 87, 255);
            dropdownOutline.effectDistance = new Vector2(1.5f, 1.5f);
            dropdownObject.transform.SetAsLastSibling();
            Transform template = dropdownObject.transform.Find("Template");
            Image templateBackground = template.GetComponent<Image>();
            templateBackground.color = new Color32(38, 29, 48, 255);
            playerCountDropdown.itemText.color = new Color32(255, 246, 225, 255);
            Transform itemBackground = template.Find("Viewport/Content/Item/Item Background");
            if (itemBackground != null)
                itemBackground.GetComponent<Image>().color = new Color32(111, 73, 91, 255);

            var arrowObject = new GameObject("DropdownArrowGlyph", typeof(RectTransform), typeof(TextMeshProUGUI));
            arrowObject.transform.SetParent(dropdownObject.transform, false);
            RectTransform arrowRect = arrowObject.GetComponent<RectTransform>();
            arrowRect.anchorMin = new Vector2(1f, 0f);
            arrowRect.anchorMax = Vector2.one;
            arrowRect.pivot = new Vector2(1f, 0.5f);
            arrowRect.anchoredPosition = new Vector2(-13f, 0f);
            arrowRect.sizeDelta = new Vector2(28f, 44f);
            TextMeshProUGUI arrowText = arrowObject.GetComponent<TextMeshProUGUI>();
            arrowText.text = "v";
            arrowText.fontSize = 19f;
            arrowText.fontStyle = FontStyles.Bold;
            arrowText.color = new Color32(255, 201, 87, 255);
            arrowText.alignment = TextAlignmentOptions.Center;
            arrowText.raycastTarget = false;

            var labelObject = new GameObject("PlayerCountLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(selectionPanel, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = new Vector2(-125f, -218f);
            labelRect.sizeDelta = new Vector2(220f, 28f);

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = "NUMBER OF PLAYERS";
            label.fontSize = 17f;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color32(255, 201, 87, 255);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        // Keep the control inside the dressing screen even if it was assigned in the Inspector.
        Transform characterSelect = playerCountDropdown.transform;
        while (characterSelect != null && characterSelect.name != "CharacterSelect")
            characterSelect = characterSelect.parent;

        if (characterSelect == null)
        {
            foreach (Transform child in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (child.name == "CharacterSelect")
                {
                    characterSelect = child;
                    break;
                }
            }

            if (characterSelect != null)
                playerCountDropdown.transform.SetParent(characterSelect, false);
        }

        playerCountDropdown.ClearOptions();
        for (int count = 1; count <= 7; count++)
            playerCountDropdown.options.Add(new TMP_Dropdown.OptionData(count == 1 ? "1 Player" : count + " Players"));

        playerCountDropdown.SetValueWithoutNotify(playerCount - 1);
        playerCountDropdown.RefreshShownValue();
        playerCountDropdown.onValueChanged.RemoveListener(OnPlayerCountChanged);
        playerCountDropdown.onValueChanged.AddListener(OnPlayerCountChanged);
        UpdateDropdownCaption();
    }

    void OnPlayerCountChanged(int selectedIndex)
    {
        playerCount = Mathf.Clamp(selectedIndex + 1, 1, 7);
        PlayerPrefs.SetInt(PlayerCountKey, playerCount);
        PlayerPrefs.Save();
        UpdateDropdownCaption();
    }

    void UpdateDropdownCaption()
    {
        if (playerCountDropdown != null && playerCountDropdown.captionText != null)
            playerCountDropdown.captionText.text = playerCount == 1 ? "1 Player" : playerCount + " Players";
    }

    void BuildSelectionDecorations()
    {
        Transform panel = playerCountDropdown != null ? playerCountDropdown.transform.parent : null;
        while (panel != null && panel.name != "CharacterSelect") panel = panel.parent;
        if (panel == null || panel.Find("Character selection marquee") != null) return;

        Transform stage = panel.Find("Stage");
        if (stage != null)
            foreach (Transform tile in stage)
                tile.gameObject.SetActive(tile.name == "Tile1");

        var root = new GameObject("Character selection marquee", typeof(RectTransform));
        root.transform.SetParent(panel, false);
        root.transform.SetAsFirstSibling();
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(.5f, .5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = Vector2.one;

        SelectionPanel(root.transform, "Cream frame", Vector2.zero, new Vector2(1110, 810), new Color32(255, 242, 207, 255));
        var card = SelectionPanel(root.transform, "Golden selection backdrop", Vector2.zero, new Vector2(1092, 792), new Color32(244, 198, 49, 250));
        card.AddComponent<Outline>().effectColor = new Color32(255, 255, 220, 180);
        var shadow = card.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, .22f); shadow.effectDistance = new Vector2(0, -6);

        SelectionPanel(root.transform, "Green marquee header", new Vector2(0, 326), new Vector2(620, 86), new Color32(132, 210, 52, 255));
        SelectionLabel(root.transform, "CHOOSE YOUR CHAMPION", new Vector2(0, 333), new Vector2(590, 45), 32, new Color32(155, 43, 31, 255), FontStyles.Bold);
        SelectionLabel(root.transform, "STEP RIGHT UP AND PICK YOUR RACER", new Vector2(0, 287), new Vector2(590, 30), 16, new Color32(76, 63, 31, 255), FontStyles.Bold);

        for (int i = 0; i < 9; i++)
        {
            float x = -220 + i * 55f;
            var bulb = SelectionPanel(root.transform, "Marquee bulb " + i, new Vector2(x, 382), new Vector2(12, 12),
                i % 3 == 0 ? new Color32(255, 233, 142, 255) : i % 3 == 1 ? new Color32(242, 113, 81, 255) : new Color32(255, 255, 225, 255));
            bulb.GetComponent<Image>().sprite = GetSelectionStar();
        }

        SelectionLabel(root.transform, "CHOOSE A CHARACTER  |  ENTER A NAME  |  START THE SHOW", new Vector2(0, -365), new Vector2(850, 30), 16, new Color32(87, 63, 34, 255), FontStyles.Bold);
    }

    GameObject SelectionPanel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return go;
    }

    void SelectionLabel(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color, FontStyles style)
    {
        var go = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        var label = go.GetComponent<TextMeshProUGUI>(); label.font = TMP_Settings.defaultFontAsset; label.text = value; label.fontSize = fontSize; label.color = color; label.fontStyle = style; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
    }

    Sprite GetSelectionStar()
    {
        if (selectionStar != null) return selectionStar;
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = "Marquee star texture", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var points = new Vector2[10];
        for (int i = 0; i < points.Length; i++) { float a = i * Mathf.PI / 5f - Mathf.PI / 2f; float r = i % 2 == 0 ? 29f : 12f; points[i] = new Vector2(32 + Mathf.Cos(a) * r, 32 + Mathf.Sin(a) * r); }
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                if ((points[i].y > y) != (points[j].y > y) && x < (points[j].x - points[i].x) * (y - points[i].y) / (points[j].y - points[i].y) + points[i].x) inside = !inside;
            pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        }
        texture.SetPixels32(pixels); texture.Apply(false, true);
        selectionStar = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size); return selectionStar;
    }
}
