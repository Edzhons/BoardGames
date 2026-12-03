using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows race results from the main menu using the same saved data as the circus.</summary>
public sealed class MainMenuLeaderboardController : MonoBehaviour
{
    [Serializable] sealed class Result { public string name; public int score; public int seconds; public string date; }
    [Serializable] sealed class Results { public List<Result> entries = new List<Result>(); }

    GameObject page;

    void Awake()
    {
        var target = GameObject.Find("LeaderboardButton");
        var button = target != null ? target.GetComponent<Button>() : null;
        if (button == null) { Debug.LogWarning("Main menu Leaderboard button was not found."); return; }
        BuildPage();
        button.onClick.AddListener(Open);
    }

    void Update() { if (page != null && page.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close(); }

    void BuildPage()
    {
        var root = new GameObject("Main Menu Leaderboard", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
        page = new GameObject("Leaderboard page", typeof(RectTransform), typeof(Image)); page.transform.SetParent(root.transform, false);
        var pageRect = page.GetComponent<RectTransform>(); pageRect.anchorMin = Vector2.zero; pageRect.anchorMax = Vector2.one; pageRect.offsetMin = pageRect.offsetMax = Vector2.zero;
        var backdrop = page.GetComponent<Image>(); backdrop.color = new Color(.035f, .06f, .1f, .96f);

        var card = Panel(page.transform, "Leaderboard card", Vector2.zero, new Vector2(1060, 820), new Color32(239, 217, 143, 255));
        Panel(card.transform, "Card interior", Vector2.zero, new Vector2(1044, 804), new Color32(248, 241, 218, 255));
        Label(card.transform, "RACE HALL OF FAME", new Vector2(0, 335), new Vector2(900, 70), 42, new Color32(55, 46, 34, 255), FontStyles.Bold);
        Label(card.transform, "THE FASTEST RACERS IN THE CIRCUS", new Vector2(0, 285), new Vector2(850, 38), 19, new Color32(124, 92, 48, 255), FontStyles.Bold);

        var entries = ReadResults();
        string[] headings = { "RANK", "RACER", "SCORE", "TIME" };
        float[] x = { -415, -105, 220, 405 };
        float[] widths = { 110, 450, 160, 140 };
        for (int i = 0; i < headings.Length; i++) Label(card.transform, headings[i], new Vector2(x[i], 220), new Vector2(widths[i], 42), 18, new Color32(106, 77, 42, 255), FontStyles.Bold);
        Panel(card.transform, "Header divider", new Vector2(0, 188), new Vector2(880, 3), new Color32(214, 174, 97, 255));

        if (entries.Count == 0)
        {
            Label(card.transform, "NO FINISHERS YET", new Vector2(0, 25), new Vector2(800, 58), 28, new Color32(73, 64, 51, 255), FontStyles.Bold);
            Label(card.transform, "Complete a circus race to claim your place here.", new Vector2(0, -25), new Vector2(850, 42), 20, new Color32(117, 103, 80, 255));
        }
        else
        {
            int count = Mathf.Min(8, entries.Count);
            for (int i = 0; i < count; i++)
            {
                float y = 145 - i * 60;
                Color rowColor = i % 2 == 0 ? new Color32(255, 250, 237, 255) : new Color32(243, 234, 211, 255);
                Panel(card.transform, "Result row " + (i + 1), new Vector2(0, y), new Vector2(900, 62), rowColor);
                var result = entries[i];
                Color ink = i == 0 ? new Color32(143, 94, 24, 255) : new Color32(55, 46, 34, 255);
                var rank = Label(card.transform, (i + 1).ToString("00"), new Vector2(x[0], y), new Vector2(widths[0], 50), 23, ink, FontStyles.Bold);
                var name = Label(card.transform, string.IsNullOrWhiteSpace(result.name) ? "Unknown racer" : result.name, new Vector2(x[1], y), new Vector2(widths[1], 50), 22, ink, i == 0 ? FontStyles.Bold : FontStyles.Normal);
                name.alignment = TextAlignmentOptions.Left; name.enableAutoSizing = true; name.fontSizeMin = 16; name.fontSizeMax = 22; name.textWrappingMode = TextWrappingModes.NoWrap; name.overflowMode = TextOverflowModes.Ellipsis;
                Label(card.transform, result.score + " pts", new Vector2(x[2], y), new Vector2(widths[2], 50), 21, ink, FontStyles.Bold);
                Label(card.transform, TimeSpan.FromSeconds(Math.Max(0, result.seconds)).ToString(@"mm\:ss"), new Vector2(x[3], y), new Vector2(widths[3], 50), 21, ink);
            }
        }
        AddButton(card.transform, "RETURN TO MENU", new Vector2(0, -340), new Vector2(390, 64), new Color32(214, 139, 61, 255), Close);
        page.SetActive(false);
    }

    List<Result> ReadResults()
    {
        try
        {
            string path = Path.Combine(Application.persistentDataPath, "circusResults.json");
            if (!File.Exists(path)) return new List<Result>();
            var data = JsonUtility.FromJson<Results>(File.ReadAllText(path));
            return data?.entries == null ? new List<Result>() : data.entries.Where(r => r != null).OrderByDescending(r => r.score).Take(20).ToList();
        }
        catch (Exception e) { Debug.LogWarning("Could not load race results: " + e.Message); return new List<Result>(); }
    }

    void Open() { if (page != null) page.SetActive(true); }
    void Close() { if (page != null) page.SetActive(false); }

    GameObject Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        go.GetComponent<Image>().color = color; return go;
    }

    TextMeshProUGUI Label(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color, FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        var text = go.GetComponent<TextMeshProUGUI>(); text.font = TMP_Settings.defaultFontAsset; text.text = value; text.fontSize = fontSize; text.color = color; text.fontStyle = style; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; return text;
    }

    void AddButton(Transform parent, string caption, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction click)
    {
        var go = new GameObject(caption + " button", typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = color; var button = go.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(click);
        var label = Label(rect, caption, Vector2.zero, size - Vector2.one * 12, 18, Color.white, FontStyles.Bold); label.raycastTarget = false;
    }
}
