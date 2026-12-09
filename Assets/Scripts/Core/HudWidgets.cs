using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// In-game HUD pieces shared by both board games (Circus Islands and Lucky Strip), built with UiKit.
// GameObject names are kept stable because the automated QA run finds buttons by name.

public static class HudFx
{
    public static IEnumerator Punch(RectTransform rect, float amount)
    {
        float t = 0;
        while (t < 1f && rect != null)
        {
            t += Time.unscaledDeltaTime / .3f;
            rect.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * amount);
            yield return null;
        }
        if (rect != null) rect.localScale = Vector3.one;
    }

    public static void DropShadow(Graphic graphic)
    {
        var shadow = graphic.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .3f);
        shadow.effectDistance = new Vector2(0, -8);
    }

    public static float EaseOutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }

    public static string Possessive(string name) => name.ToUpperInvariant() + (name.EndsWith("s") ? "' TURN" : "'S TURN");
}

/// <summary>Event card that pops up at the bottom centre for a couple of seconds.</summary>
public sealed class ToastCard
{
    readonly MonoBehaviour host;
    readonly RectTransform rect;
    readonly CanvasGroup group;
    readonly Image badge, badgeIcon;
    readonly TextMeshProUGUI title, body;
    Coroutine routine;

    public ToastCard(MonoBehaviour host, Transform root)
    {
        this.host = host;
        var A = CircusAssets.Get;
        var image = UiKit.Image(root, "Event toast", A.panelYellow, Color.white, Vector2.zero, new Vector2(780, 150), true, 2.6f);
        rect = (RectTransform)image.transform;
        UiKit.Anchor(rect, new Vector2(.5f, 0), new Vector2(0, 34));
        HudFx.DropShadow(image);
        group = rect.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
        badge = UiKit.Image(rect, "Toast badge", A.circleGreen, Color.white, new Vector2(-300, 0), new Vector2(116, 116));
        badgeIcon = UiKit.Image(badge.transform, "Toast icon", null, Color.white, new Vector2(0, 2), new Vector2(66, 66));
        title = UiKit.OutlinedText(rect, "", 44, new Color32(255, 236, 120, 255), new Vector2(70, 30), new Vector2(580, 60), TextAlignmentOptions.Left, .26f, "Toast title");
        title.textWrappingMode = TextWrappingModes.NoWrap; title.enableAutoSizing = true; title.fontSizeMin = 22; title.fontSizeMax = 44;
        body = UiKit.Text(rect, "", 26, UiKit.Ink, new Vector2(70, -30), new Vector2(580, 64), TextAlignmentOptions.Left, true, "Toast body");
        body.enableAutoSizing = true; body.fontSizeMin = 16; body.fontSizeMax = 26;
        rect.gameObject.SetActive(false);
    }

    public string Title => title.text;

    public void Show(Sprite icon, UiColor color, string titleText, string bodyText, float duration = 2.6f)
    {
        badge.sprite = CircusAssets.Get.Circle(color);
        badgeIcon.sprite = icon; badgeIcon.enabled = icon != null; badgeIcon.preserveAspect = true;
        title.text = titleText; body.text = bodyText;
        if (routine != null) host.StopCoroutine(routine);
        routine = host.StartCoroutine(Run(duration));
    }

    IEnumerator Run(float duration)
    {
        rect.gameObject.SetActive(true);
        float t = 0;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / .22f;
            float k = Mathf.Clamp01(t);
            rect.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1f, HudFx.EaseOutBack(k));
            group.alpha = k;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(duration);
        t = 0;
        while (t < 1f) { t += Time.unscaledDeltaTime / .3f; group.alpha = 1f - t; yield return null; }
        rect.gameObject.SetActive(false);
    }
}

/// <summary>Hover info card in the bottom-left corner (what does this island / field do?).</summary>
public sealed class TooltipCard
{
    readonly RectTransform rect;
    readonly Image badge, badgeIcon;
    readonly TextMeshProUGUI title, body;

    public TooltipCard(Transform root)
    {
        var A = CircusAssets.Get;
        var image = UiKit.Image(root, "Tile tooltip", A.panelCream, Color.white, Vector2.zero, new Vector2(600, 124), true, 2.6f);
        rect = (RectTransform)image.transform;
        UiKit.Anchor(rect, new Vector2(0, 0), new Vector2(22, 22));
        badge = UiKit.Image(rect, "Tooltip badge", A.circleGreen, Color.white, new Vector2(-236, 0), new Vector2(92, 92));
        badgeIcon = UiKit.Image(badge.transform, "Tooltip icon", null, Color.white, new Vector2(0, 2), new Vector2(52, 52));
        title = UiKit.Text(rect, "", 30, UiKit.Ink, new Vector2(54, 26), new Vector2(460, 44), TextAlignmentOptions.Left, true, "Tooltip title");
        title.textWrappingMode = TextWrappingModes.NoWrap; title.enableAutoSizing = true; title.fontSizeMin = 18; title.fontSizeMax = 30;
        body = UiKit.Text(rect, "", 21, UiKit.SoftInk, new Vector2(54, -20), new Vector2(460, 58), TextAlignmentOptions.Left, true, "Tooltip body");
        rect.gameObject.SetActive(false);
    }

    public void Show(Sprite icon, UiColor color, string titleText, string bodyText)
    {
        rect.gameObject.SetActive(true);
        badge.sprite = CircusAssets.Get.Circle(color);
        badgeIcon.sprite = icon; badgeIcon.enabled = icon != null; badgeIcon.preserveAspect = true;
        title.text = titleText;
        body.text = bodyText;
    }

    public void Hide() { if (rect.gameObject.activeSelf) rect.gameObject.SetActive(false); }
}

/// <summary>The physics dice view, the ROLL! button and the result number (bottom right).</summary>
public sealed class DicePanel
{
    readonly MonoBehaviour host;
    readonly TextMeshProUGUI result, status;
    readonly RectTransform resultRect;
    Coroutine resultRoutine;
    public Button RollButton { get; }

    public DicePanel(MonoBehaviour host, Transform root, RenderTexture diceTexture, Action roll)
    {
        this.host = host;
        var A = CircusAssets.Get;
        var frame = UiKit.Image(root, "Dice frame", A.circleYellow, Color.white, Vector2.zero, new Vector2(330, 330));
        UiKit.Anchor((RectTransform)frame.transform, new Vector2(1, 0), new Vector2(-36, 132));
        var maskImage = UiKit.Image(frame.transform, "Dice mask", A.circleYellow, Color.white, new Vector2(0, 2), new Vector2(286, 286));
        maskImage.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var raw = new GameObject("Dice view", typeof(RectTransform), typeof(RawImage));
        raw.transform.SetParent(maskImage.transform, false);
        ((RectTransform)raw.transform).sizeDelta = new Vector2(300, 300);
        var rawImage = raw.GetComponent<RawImage>(); rawImage.texture = diceTexture; rawImage.raycastTarget = false;
        result = UiKit.OutlinedText(frame.transform, "", 120, new Color32(255, 236, 120, 255), new Vector2(-112, 112), new Vector2(160, 150), TextAlignmentOptions.Center, .3f, "Dice result");
        resultRect = result.rectTransform;

        RollButton = UiKit.Button(root, "ROLL!", UiColor.Orange, Vector2.zero, new Vector2(330, 104), roll, 50, "Roll dice");
        UiKit.Anchor((RectTransform)RollButton.transform, new Vector2(1, 0), new Vector2(-36, 22));
        status = UiKit.OutlinedText(root, "", 28, Color.white, Vector2.zero, new Vector2(420, 44), TextAlignmentOptions.Center, .25f, "Roll status");
        UiKit.Anchor(status.rectTransform, new Vector2(1, 0), new Vector2(-2, 470));
    }

    public void SetState(bool humanCanRoll, string statusText)
    {
        RollButton.interactable = humanCanRoll;
        status.text = statusText;
    }

    public void ShowResult(int value)
    {
        if (resultRoutine != null) host.StopCoroutine(resultRoutine);
        resultRoutine = host.StartCoroutine(Pop(value));
    }

    public void ClearResult() { if (resultRoutine != null) host.StopCoroutine(resultRoutine); result.text = ""; }

    IEnumerator Pop(int value)
    {
        result.text = value.ToString();
        float t = 0;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / .35f;
            float s = t < .6f ? Mathf.Lerp(.2f, 1.3f, t / .6f) : Mathf.Lerp(1.3f, 1f, (t - .6f) / .4f);
            resultRect.localScale = Vector3.one * s;
            yield return null;
        }
        resultRect.localScale = Vector3.one;
    }
}

/// <summary>Timer plate, guide / camera / pause buttons and key hints (top right).</summary>
public sealed class TopBar
{
    readonly TextMeshProUGUI timer;
    public Button PauseButton { get; }
    public Button CameraButton { get; }
    public Button GuideButton { get; }

    public TopBar(Transform root, string keyHints, Action openGuide, Action toggleCamera, Action pause)
    {
        var A = CircusAssets.Get;
        var plate = UiKit.Image(root, "Timer plate", A.panelCream, Color.white, Vector2.zero, new Vector2(210, 78), true, 3f);
        UiKit.Anchor((RectTransform)plate.transform, new Vector2(1, 1), new Vector2(-292, -26));
        UiKit.Image(plate.transform, "Clock", A.iconClock, new Color32(120, 84, 48, 255), new Vector2(-64, 0), new Vector2(46, 46));
        timer = UiKit.Text(plate.transform, "00:00", 38, UiKit.Ink, new Vector2(24, 2), new Vector2(130, 60), TextAlignmentOptions.Center, true, "Race timer");
        GuideButton = UiKit.IconButton(root, A.iconQuestion, UiColor.Teal, Vector2.zero, 86, openGuide, "Tile guide button");
        UiKit.Anchor((RectTransform)GuideButton.transform, new Vector2(1, 1), new Vector2(-196, -22));
        CameraButton = UiKit.IconButton(root, A.iconPeople, UiColor.Blue, Vector2.zero, 86, toggleCamera, "Camera button");
        UiKit.Anchor((RectTransform)CameraButton.transform, new Vector2(1, 1), new Vector2(-104, -22));
        PauseButton = UiKit.IconButton(root, A.iconPause, UiColor.Orange, Vector2.zero, 86, pause, "Pause button");
        UiKit.Anchor((RectTransform)PauseButton.transform, new Vector2(1, 1), new Vector2(-12, -22));
        var hintBack = UiKit.Image(root, "Key hints back", A.sliderBack, new Color(0, 0, 0, .45f), Vector2.zero, new Vector2(486, 38), true);
        UiKit.Anchor((RectTransform)hintBack.transform, new Vector2(1, 1), new Vector2(-10, -114));
        var hints = UiKit.Text(hintBack.transform, keyHints, 20, Color.white, Vector2.zero, new Vector2(460, 30), TextAlignmentOptions.Center, true, "Key hints");
        hints.textWrappingMode = TextWrappingModes.NoWrap; hints.enableAutoSizing = true; hints.fontSizeMin = 12; hints.fontSizeMax = 20;
    }

    public void SetTime(float seconds) => timer.text = TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
}

/// <summary>Rules page: an intro line, a grid of cards (icon, title, rule) and a footer.</summary>
public sealed class GuidePage
{
    public struct Card
    {
        public Sprite icon; public UiColor color; public string title, rule; public bool harmful;
        public Card(Sprite icon, UiColor color, string title, string rule, bool harmful = false) { this.icon = icon; this.color = color; this.title = title; this.rule = rule; this.harmful = harmful; }
    }

    readonly GameObject page;
    Action onClosed;

    public bool IsOpen => page.activeSelf;

    public GuidePage(Transform root, string title, string intro, IList<Card> cards, string footer)
    {
        var A = CircusAssets.Get;
        page = UiKit.Overlay(root, "Tile guide page", new Color(.06f, .03f, .1f, .72f)).gameObject;
        UiKit.Panel(page.transform, "Guide card", A.panelYellow, new Vector2(0, -20), new Vector2(1420, 880));
        UiKit.Ribbon(page.transform, title, new Vector2(0, 405), 760, 60);
        UiKit.Text(page.transform, intro, 25, UiKit.SoftInk, new Vector2(0, 296), new Vector2(1260, 70), TextAlignmentOptions.Center, true, "Guide intro");
        int rows = Mathf.CeilToInt(cards.Count / 3f);
        float cardHeight = rows > 3 ? 124 : 152, step = rows > 3 ? 134 : 170, top = rows > 3 ? 200 : 190;
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            int col = i % 3, row = i / 3;
            var cell = UiKit.Image(page.transform, "Guide " + c.title, c.harmful ? A.panelPink : A.panelCream, Color.white, new Vector2(-440 + col * 440, top - row * step), new Vector2(420, cardHeight), true, 2.6f);
            UiKit.Badge(cell.transform, c.icon, c.color, new Vector2(-140, 0), cardHeight * .68f);
            var t = UiKit.Text(cell.transform, c.title, 27, UiKit.Ink, new Vector2(56, cardHeight * .26f), new Vector2(280, 40), TextAlignmentOptions.Left, true, "Title");
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 27;
            var r = UiKit.Text(cell.transform, c.rule, 20, UiKit.SoftInk, new Vector2(56, -cardHeight * .12f), new Vector2(280, cardHeight * .6f), TextAlignmentOptions.TopLeft, true, "Rule");
            r.enableAutoSizing = true; r.fontSizeMin = 14; r.fontSizeMax = 20;
        }
        UiKit.Text(page.transform, footer, 22, UiKit.SoftInk, new Vector2(0, -305), new Vector2(1260, 60), TextAlignmentOptions.Center, true, "Guide footer");
        UiKit.Button(page.transform, "GOT IT!", UiColor.Green, new Vector2(0, -385), new Vector2(340, 88), Close, 36, "Guide back");
        page.SetActive(false);
    }

    public void Open(Action closed) { onClosed = closed; page.SetActive(true); page.transform.SetAsLastSibling(); }
    public void Close() { if (!page.activeSelf) return; page.SetActive(false); onClosed?.Invoke(); }
}

/// <summary>Winner card: portrait, name, Hall of Fame rank, four stats, final standings and three buttons.</summary>
public sealed class VictoryCard
{
    public struct Stat
    {
        public string label, value; public Sprite icon; public UiColor color;
        public Stat(string label, string value, Sprite icon, UiColor color) { this.label = label; this.value = value; this.icon = icon; this.color = color; }
    }

    readonly MonoBehaviour host;
    readonly GameObject page;
    readonly Image portrait;
    readonly TextMeshProUGUI name, rank, standings;
    readonly TextMeshProUGUI[] statLabels = new TextMeshProUGUI[4], statValues = new TextMeshProUGUI[4];
    readonly Image[] statBadges = new Image[4], statIcons = new Image[4];

    public bool IsOpen => page.activeSelf;

    public VictoryCard(MonoBehaviour host, Transform root, string again, Action onAgain, Action onLeaderboard, Action onMenu)
    {
        this.host = host;
        var A = CircusAssets.Get;
        page = UiKit.Overlay(root, "Victory page", new Color(.06f, .03f, .1f, .6f)).gameObject;
        UiKit.Panel(page.transform, "Victory card", A.panelYellow, new Vector2(0, -30), new Vector2(1240, 860));
        var ribbon = UiKit.Ribbon(page.transform, "WE HAVE A CHAMPION!", new Vector2(0, 395), 900, 54);
        ribbon.gameObject.AddComponent<UiWobble>().Let(w => { w.bob = 4; w.rotate = 1.5f; });

        var portraitBack = UiKit.Image(page.transform, "Winner portrait back", A.circleYellow, Color.white, new Vector2(-370, 120), new Vector2(300, 300));
        portraitBack.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        portrait = UiKit.Image(portraitBack.transform, "Winner portrait", null, Color.white, new Vector2(0, -30), new Vector2(380, 380));
        portrait.preserveAspect = true;
        var trophy = UiKit.Image(page.transform, "Trophy", A.medalGold, Color.white, new Vector2(-230, 0), new Vector2(110, 150));
        trophy.preserveAspect = true; trophy.gameObject.AddComponent<UiWobble>().rotate = 8;
        name = UiKit.OutlinedText(page.transform, "", 64, new Color32(255, 236, 120, 255), new Vector2(-370, -100), new Vector2(520, 80), TextAlignmentOptions.Center, .3f, "Winner name");
        name.enableAutoSizing = true; name.fontSizeMin = 28; name.fontSizeMax = 64; name.textWrappingMode = TextWrappingModes.NoWrap;
        rank = UiKit.Text(page.transform, "", 26, UiKit.SoftInk, new Vector2(-370, -160), new Vector2(520, 40), TextAlignmentOptions.Center, true, "Winner rank");

        var positions = new[] { new Vector2(110, 210), new Vector2(400, 210), new Vector2(110, 70), new Vector2(400, 70) };
        for (int i = 0; i < 4; i++)
        {
            var plate = UiKit.Image(page.transform, "Stat card " + (i + 1), A.panelCream, Color.white, positions[i], new Vector2(270, 124), true, 2.6f);
            statBadges[i] = UiKit.Badge(plate.transform, null, UiColor.Yellow, new Vector2(-92, 0), 74);
            statIcons[i] = UiKit.Image(statBadges[i].transform, "Stat icon", null, Color.white, new Vector2(0, 1), new Vector2(41, 41));
            statLabels[i] = UiKit.Text(plate.transform, "", 20, UiKit.SoftInk, new Vector2(36, 30), new Vector2(180, 30), TextAlignmentOptions.Center, true, "Label");
            statLabels[i].textWrappingMode = TextWrappingModes.NoWrap; statLabels[i].enableAutoSizing = true; statLabels[i].fontSizeMin = 12; statLabels[i].fontSizeMax = 20;
            statValues[i] = UiKit.Text(plate.transform, "", 44, UiKit.Ink, new Vector2(36, -14), new Vector2(180, 60), TextAlignmentOptions.Center, true, "Value");
        }
        UiKit.Text(page.transform, "FINAL STANDINGS", 28, UiKit.Ink, new Vector2(255, -30), new Vector2(560, 40), TextAlignmentOptions.Center, true, "Standings title");
        standings = UiKit.Text(page.transform, "", 25, UiKit.Ink, new Vector2(255, -150), new Vector2(560, 200), TextAlignmentOptions.Top, true, "Standings");
        standings.enableAutoSizing = true; standings.fontSizeMin = 14; standings.fontSizeMax = 25;

        UiKit.Button(page.transform, again, UiColor.Green, new Vector2(-380, -370), new Vector2(340, 92), onAgain, 36, "Victory race again");
        UiKit.Button(page.transform, "LEADERBOARD", UiColor.Blue, new Vector2(0, -370), new Vector2(340, 92), onLeaderboard, 34, "Victory leaderboard");
        UiKit.Button(page.transform, "MAIN MENU", UiColor.Red, new Vector2(380, -370), new Vector2(340, 92), onMenu, 36, "Victory main menu");
        page.SetActive(false);
    }

    public void Show(int character, string winnerName, Color winnerColor, int hallOfFameRank, IList<Stat> stats, string standingsText)
    {
        var c = CircusAssets.Get.CharacterAt(character);
        portrait.sprite = c?.portrait;
        name.text = winnerName;
        name.color = Color.Lerp(winnerColor, Color.white, .25f);
        rank.text = hallOfFameRank > 0 ? "Hall of Fame rank #" + hallOfFameRank : "Not quite a Hall of Fame score";
        for (int i = 0; i < 4; i++)
        {
            var s = i < stats.Count ? stats[i] : new Stat("", "", null, UiColor.Yellow);
            statLabels[i].text = s.label; statValues[i].text = s.value;
            statBadges[i].sprite = CircusAssets.Get.Circle(s.color);
            statIcons[i].sprite = s.icon; statIcons[i].enabled = s.icon != null;
        }
        standings.text = standingsText;
        page.SetActive(true);
        page.transform.SetAsLastSibling();
        host.StartCoroutine(HudFx.Punch((RectTransform)page.transform, .12f));
    }

    public void Hide() => page.SetActive(false);
}

/// <summary>Pause overlay: continue, leaderboard, settings, rules, restart and main menu.</summary>
public sealed class PauseMenu
{
    readonly GameObject page;
    public bool IsOpen => page.activeSelf;

    public PauseMenu(Transform root, string guideCaption, string restartCaption, Action resume, Action leaderboard, Action settings, Action guide, Action restart, Action menu)
    {
        var A = CircusAssets.Get;
        page = UiKit.Overlay(root, "Pause menu", new Color(.06f, .03f, .1f, .66f)).gameObject;
        UiKit.Panel(page.transform, "Pause card", A.panelYellow, new Vector2(0, -30), new Vector2(640, 820));
        UiKit.Ribbon(page.transform, "PAUSED", new Vector2(0, 360), 620, 60);
        float y = 230;
        UiKit.Button(page.transform, "CONTINUE", UiColor.Green, new Vector2(0, y), new Vector2(440, 92), resume, 38, "Pause continue"); y -= 104;
        UiKit.Button(page.transform, "LEADERBOARD", UiColor.Blue, new Vector2(0, y), new Vector2(440, 92), () => { page.SetActive(false); leaderboard(); }, 36, "Pause leaderboard"); y -= 104;
        UiKit.Button(page.transform, "SETTINGS", UiColor.Purple, new Vector2(0, y), new Vector2(440, 92), () => { page.SetActive(false); settings(); }, 38, "Pause settings"); y -= 104;
        UiKit.Button(page.transform, guideCaption, UiColor.Teal, new Vector2(0, y), new Vector2(440, 92), () => { page.SetActive(false); guide(); }, 38, "Pause guide"); y -= 104;
        UiKit.Button(page.transform, restartCaption, UiColor.Orange, new Vector2(0, y), new Vector2(440, 92), restart, 36, "Pause restart"); y -= 104;
        UiKit.Button(page.transform, "MAIN MENU", UiColor.Red, new Vector2(0, y), new Vector2(440, 92), menu, 38, "Pause main menu");
        page.SetActive(false);
    }

    public void Show(bool visible)
    {
        page.SetActive(visible);
        if (visible) page.transform.SetAsLastSibling();
    }
}

/// <summary>Full-screen fade used when a scene starts and before loading the next one.</summary>
public sealed class ScreenFade
{
    readonly Image image;

    public ScreenFade(MonoBehaviour host, Transform root)
    {
        image = UiKit.Overlay(root, "Fade", new Color(.08f, .04f, .12f, 1f));
        image.raycastTarget = false;
        host.StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float t = 0;
        while (t < 1f) { t += Time.unscaledDeltaTime / .6f; image.color = new Color(image.color.r, image.color.g, image.color.b, 1f - t); yield return null; }
        image.gameObject.SetActive(false);
    }

    public IEnumerator FadeOut()
    {
        image.gameObject.SetActive(true); image.raycastTarget = true; image.transform.SetAsLastSibling();
        float t = 0;
        while (t < 1f) { t += Time.unscaledDeltaTime / .4f; image.color = new Color(image.color.r, image.color.g, image.color.b, t); yield return null; }
    }
}
