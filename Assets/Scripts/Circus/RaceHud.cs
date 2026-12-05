using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>In-race HUD built from the shared cartoon UI kit.</summary>
public sealed class RaceHud
{
    sealed class RosterRow
    {
        public Image background, progressFill, shield, cage;
        public TextMeshProUGUI name, progress;
        public RectTransform rect;
    }

    readonly MonoBehaviour host;
    readonly CircusAssets A;
    public Canvas Canvas { get; }
    readonly List<RosterRow> rows = new List<RosterRow>();
    TextMeshProUGUI turnLabel, timerLabel, rollStatus, diceResult, toastTitle, toastBody, tooltipTitle, tooltipBody;
    RectTransform turnRibbon, toast, tooltip, diceResultRect;
    Image toastBadge, toastBadgeIcon, tooltipBadge, tooltipBadgeIcon, fade;
    CanvasGroup toastGroup;
    public Button RollButton { get; private set; }
    public Button PauseButton { get; private set; }
    public Button CameraButton { get; private set; }
    public Button GuideButton { get; private set; }
    GameObject guidePage, victoryPage;
    Coroutine toastRoutine, resultRoutine;
    Action onGuideClosed;

    // Victory widgets
    Image victoryPortrait;
    TextMeshProUGUI victoryName, victoryScore, victoryTime, victoryBad, victoryTurns, victoryRank, victoryStandings;

    public RaceHud(MonoBehaviour host)
    {
        this.host = host;
        A = CircusAssets.Get;
        Canvas = UiKit.CreateCanvas("Race HUD", 10);
    }

    public void Build(IReadOnlyList<RaceController.Racer> racers, RenderTexture diceTexture, int finish, Action roll, Action pause, Action toggleCamera, Action openGuide)
    {
        var root = Canvas.transform;

        // ── Racers card (top left) ─────────────────────────────────────────────
        float cardHeight = 96 + racers.Count * 74;
        var card = UiKit.Image(root, "Racers card", A.panelYellow, Color.white, Vector2.zero, new Vector2(450, cardHeight), true, 2.2f);
        UiKit.Anchor((RectTransform)card.transform, new Vector2(0, 1), new Vector2(22, -22));
        DropShadow(card);
        UiKit.OutlinedText(card.transform, "RACERS", 34, new Color32(255, 236, 120, 255), new Vector2(0, cardHeight * .5f - 46), new Vector2(380, 50));
        for (int i = 0; i < racers.Count; i++) rows.Add(BuildRow(card.transform, racers[i], i, cardHeight, finish));

        // ── Turn ribbon (top centre) ───────────────────────────────────────────
        turnRibbon = UiKit.Ribbon(root, "", Vector2.zero, 700, 46);
        UiKit.Anchor(turnRibbon, new Vector2(.5f, 1), new Vector2(0, -14));
        turnRibbon.pivot = new Vector2(.5f, 1);
        turnLabel = turnRibbon.Find("Ribbon title").GetComponent<TextMeshProUGUI>();

        // ── Timer + buttons (top right) ────────────────────────────────────────
        var timerPlate = UiKit.Image(root, "Timer plate", A.panelCream, Color.white, Vector2.zero, new Vector2(210, 78), true, 3f);
        UiKit.Anchor((RectTransform)timerPlate.transform, new Vector2(1, 1), new Vector2(-292, -26));
        UiKit.Image(timerPlate.transform, "Clock", A.iconClock, new Color32(120, 84, 48, 255), new Vector2(-64, 0), new Vector2(46, 46));
        timerLabel = UiKit.Text(timerPlate.transform, "00:00", 38, UiKit.Ink, new Vector2(24, 2), new Vector2(130, 60), TextAlignmentOptions.Center, true, "Race timer");
        GuideButton = UiKit.IconButton(root, A.iconQuestion, UiColor.Teal, Vector2.zero, 86, openGuide, "Tile guide button");
        UiKit.Anchor((RectTransform)GuideButton.transform, new Vector2(1, 1), new Vector2(-196, -22));
        CameraButton = UiKit.IconButton(root, A.iconPeople, UiColor.Blue, Vector2.zero, 86, toggleCamera, "Camera button");
        UiKit.Anchor((RectTransform)CameraButton.transform, new Vector2(1, 1), new Vector2(-104, -22));
        PauseButton = UiKit.IconButton(root, A.iconPause, UiColor.Orange, Vector2.zero, 86, pause, "Pause button");
        UiKit.Anchor((RectTransform)PauseButton.transform, new Vector2(1, 1), new Vector2(-12, -22));
        var hintBack = UiKit.Image(root, "Key hints back", A.sliderBack, new Color(0, 0, 0, .45f), Vector2.zero, new Vector2(486, 38), true);
        UiKit.Anchor((RectTransform)hintBack.transform, new Vector2(1, 1), new Vector2(-10, -114));
        UiKit.Text(hintBack.transform, "ESC  pause    SPACE  roll    C  camera", 20, Color.white, Vector2.zero, new Vector2(450, 30), TextAlignmentOptions.Center, true, "Key hints");

        // ── Dice tray + roll button (bottom right) ─────────────────────────────
        var diceFrame = UiKit.Image(root, "Dice frame", A.circleYellow, Color.white, Vector2.zero, new Vector2(330, 330));
        UiKit.Anchor((RectTransform)diceFrame.transform, new Vector2(1, 0), new Vector2(-36, 132));
        var maskImage = UiKit.Image(diceFrame.transform, "Dice mask", A.circleYellow, Color.white, new Vector2(0, 2), new Vector2(286, 286));
        maskImage.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var raw = new GameObject("Dice view", typeof(RectTransform), typeof(RawImage));
        raw.transform.SetParent(maskImage.transform, false);
        var rawRect = (RectTransform)raw.transform; rawRect.sizeDelta = new Vector2(300, 300);
        var rawImage = raw.GetComponent<RawImage>(); rawImage.texture = diceTexture; rawImage.raycastTarget = false;
        diceResult = UiKit.OutlinedText(diceFrame.transform, "", 120, new Color32(255, 236, 120, 255), new Vector2(-112, 112), new Vector2(160, 150), TextAlignmentOptions.Center, .3f, "Dice result");
        diceResultRect = diceResult.rectTransform;

        RollButton = UiKit.Button(root, "ROLL!", UiColor.Orange, Vector2.zero, new Vector2(330, 104), roll, 50, "Roll dice");
        UiKit.Anchor((RectTransform)RollButton.transform, new Vector2(1, 0), new Vector2(-36, 22));
        rollStatus = UiKit.OutlinedText(root, "", 28, Color.white, Vector2.zero, new Vector2(420, 44), TextAlignmentOptions.Center, .25f, "Roll status");
        UiKit.Anchor(rollStatus.rectTransform, new Vector2(1, 0), new Vector2(-2, 470));

        // ── Event toast (bottom centre) ────────────────────────────────────────
        var toastImage = UiKit.Image(root, "Event toast", A.panelYellow, Color.white, Vector2.zero, new Vector2(780, 150), true, 2.6f);
        toast = (RectTransform)toastImage.transform;
        UiKit.Anchor(toast, new Vector2(.5f, 0), new Vector2(0, 34));
        DropShadow(toastImage);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.blocksRaycasts = false; toastGroup.interactable = false;
        toastImage.raycastTarget = false;
        toastBadge = UiKit.Image(toast, "Toast badge", A.circleGreen, Color.white, new Vector2(-300, 0), new Vector2(116, 116));
        toastBadgeIcon = UiKit.Image(toastBadge.transform, "Toast icon", null, Color.white, new Vector2(0, 2), new Vector2(66, 66));
        toastTitle = UiKit.OutlinedText(toast, "", 44, new Color32(255, 236, 120, 255), new Vector2(70, 30), new Vector2(580, 60), TextAlignmentOptions.Left, .26f, "Toast title");
        toastTitle.textWrappingMode = TextWrappingModes.NoWrap; toastTitle.enableAutoSizing = true; toastTitle.fontSizeMin = 22; toastTitle.fontSizeMax = 44;
        toastBody = UiKit.Text(toast, "", 26, UiKit.Ink, new Vector2(70, -30), new Vector2(580, 64), TextAlignmentOptions.Left, true, "Toast body");
        toastBody.enableAutoSizing = true; toastBody.fontSizeMin = 16; toastBody.fontSizeMax = 26;
        toast.gameObject.SetActive(false);

        // ── Tile tooltip (bottom left) ─────────────────────────────────────────
        var tooltipImage = UiKit.Image(root, "Tile tooltip", A.panelCream, Color.white, Vector2.zero, new Vector2(600, 124), true, 2.6f);
        tooltip = (RectTransform)tooltipImage.transform;
        UiKit.Anchor(tooltip, new Vector2(0, 0), new Vector2(22, 22));
        tooltipBadge = UiKit.Image(tooltip, "Tooltip badge", A.circleGreen, Color.white, new Vector2(-236, 0), new Vector2(92, 92));
        tooltipBadgeIcon = UiKit.Image(tooltipBadge.transform, "Tooltip icon", null, Color.white, new Vector2(0, 2), new Vector2(52, 52));
        tooltipTitle = UiKit.Text(tooltip, "", 30, UiKit.Ink, new Vector2(54, 26), new Vector2(460, 44), TextAlignmentOptions.Left, true, "Tooltip title");
        tooltipTitle.textWrappingMode = TextWrappingModes.NoWrap; tooltipTitle.enableAutoSizing = true; tooltipTitle.fontSizeMin = 18; tooltipTitle.fontSizeMax = 30;
        tooltipBody = UiKit.Text(tooltip, "", 21, UiKit.SoftInk, new Vector2(54, -20), new Vector2(460, 58), TextAlignmentOptions.Left, true, "Tooltip body");
        tooltip.gameObject.SetActive(false);

        BuildGuide(root);
        BuildVictory(root);

        fade = UiKit.Overlay(root, "Fade", new Color(.08f, .04f, .12f, 1f));
        fade.raycastTarget = false;
        host.StartCoroutine(FadeIn());
    }

    RosterRow BuildRow(Transform card, RaceController.Racer racer, int index, float cardHeight, int finish)
    {
        var row = new RosterRow();
        float y = cardHeight * .5f - 118 - index * 74;
        row.background = UiKit.Image(card, "Roster row " + index, A.panelCream, Color.white, new Vector2(0, y), new Vector2(410, 66), true, 3.4f);
        row.rect = (RectTransform)row.background.transform;
        var portraitBack = UiKit.Image(row.rect, "Portrait back", A.Circle(UiColorFor(index)), Color.white, new Vector2(-165, 0), new Vector2(58, 58));
        portraitBack.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var character = A.CharacterAt(racer.character);
        if (character != null && character.portrait != null)
            UiKit.Image(portraitBack.transform, "Portrait", character.portrait, Color.white, new Vector2(0, -8), new Vector2(80, 80)).preserveAspect = true;
        row.name = UiKit.Text(row.rect, "", 25, UiKit.Ink, new Vector2(-10, 12), new Vector2(240, 34), TextAlignmentOptions.Left, true, "Name");
        row.name.textWrappingMode = TextWrappingModes.NoWrap; row.name.overflowMode = TextOverflowModes.Ellipsis;
        UiKit.Image(row.rect, "Progress track", null, new Color32(120, 84, 48, 90), new Vector2(-10, -16), new Vector2(240, 10));
        row.progressFill = UiKit.Image(row.rect, "Progress fill", null, racer.color, new Vector2(-130, -16), new Vector2(0, 10));
        row.progressFill.rectTransform.pivot = new Vector2(0, .5f);
        row.progress = UiKit.Text(row.rect, "", 22, UiKit.Ink, new Vector2(160, 0), new Vector2(80, 40), TextAlignmentOptions.Center, true, "Island");
        row.shield = UiKit.Image(row.rect, "Shield", A.iconHeart, Color.white, new Vector2(102, 14), new Vector2(28, 26));
        row.cage = UiKit.Image(row.rect, "Caged", A.iconLock, Color.white, new Vector2(102, -14), new Vector2(22, 26));
        return row;
    }

    public static UiColor UiColorFor(int racerIndex) => new[] { UiColor.Red, UiColor.Blue, UiColor.Yellow, UiColor.Purple, UiColor.Green, UiColor.Orange, UiColor.Teal }[racerIndex % 7];

    public void UpdateRoster(IReadOnlyList<RaceController.Racer> racers, int active, int finish)
    {
        for (int i = 0; i < racers.Count && i < rows.Count; i++)
        {
            var r = racers[i]; var row = rows[i];
            row.name.text = r.name + (r.cpu ? " <size=70%><color=#9A7A55>CPU</color></size>" : "");
            row.progress.text = r.tile + "<size=60%>/" + finish + "</size>";
            row.progressFill.rectTransform.sizeDelta = new Vector2(240f * r.tile / finish, 10);
            row.shield.enabled = r.shield;
            row.cage.enabled = r.skipTurns > 0;
            bool isActive = i == active;
            row.background.sprite = isActive ? A.panelPink : A.panelCream;
            row.rect.localScale = Vector3.one * (isActive ? 1.04f : 1f);
        }
    }

    public void SetBanner(string text) { turnLabel.text = text; host.StartCoroutine(Punch(turnRibbon, .08f)); }

    public void SetTurn(RaceController.Racer racer)
    {
        turnLabel.text = racer.name.ToUpperInvariant() + (racer.name.EndsWith("s") ? "' TURN" : "'S TURN");
        host.StartCoroutine(Punch(turnRibbon, .08f));
    }

    public void SetTimer(float seconds) => timerLabel.text = TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");

    public void SetRollState(bool humanCanRoll, string status)
    {
        RollButton.interactable = humanCanRoll;
        rollStatus.text = status;
    }

    public void ShowDiceResult(int value)
    {
        if (resultRoutine != null) host.StopCoroutine(resultRoutine);
        resultRoutine = host.StartCoroutine(ResultPop(value));
    }

    public void ClearDiceResult() { if (resultRoutine != null) host.StopCoroutine(resultRoutine); diceResult.text = ""; }

    IEnumerator ResultPop(int value)
    {
        diceResult.text = value.ToString();
        float t = 0;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / .35f;
            float s = t < .6f ? Mathf.Lerp(.2f, 1.3f, t / .6f) : Mathf.Lerp(1.3f, 1f, (t - .6f) / .4f);
            diceResultRect.localScale = Vector3.one * s;
            yield return null;
        }
        diceResultRect.localScale = Vector3.one;
    }

    /// <summary>Pops up an event card for a couple of seconds.</summary>
    public void Toast(Sprite icon, UiColor badgeColor, string title, string body, float duration = 2.6f)
    {
        toastBadge.sprite = A.Circle(badgeColor);
        toastBadgeIcon.sprite = icon; toastBadgeIcon.enabled = icon != null; toastBadgeIcon.preserveAspect = true;
        toastTitle.text = title; toastBody.text = body;
        if (toastRoutine != null) host.StopCoroutine(toastRoutine);
        toastRoutine = host.StartCoroutine(ToastRoutine(duration));
    }

    IEnumerator ToastRoutine(float duration)
    {
        toast.gameObject.SetActive(true);
        float t = 0;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / .22f;
            float k = Mathf.Clamp01(t);
            toast.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1f, EaseOutBack(k));
            toastGroup.alpha = k;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(duration);
        t = 0;
        while (t < 1f) { t += Time.unscaledDeltaTime / .3f; toastGroup.alpha = 1f - t; yield return null; }
        toast.gameObject.SetActive(false);
    }

    public void ShowTooltip(int tile, TileKind kind, int target)
    {
        tooltip.gameObject.SetActive(true);
        tooltipBadge.sprite = A.Circle(TileCatalog.BadgeColor(kind));
        var icon = TileCatalog.Icon(kind);
        tooltipBadgeIcon.sprite = icon; tooltipBadgeIcon.enabled = icon != null; tooltipBadgeIcon.preserveAspect = true;
        tooltipTitle.text = (tile == 0 ? "" : "ISLAND " + tile + " · ") + TileCatalog.Title(kind);
        string rule = TileCatalog.Rule(kind);
        if (target >= 0) rule = kind == TileKind.Cannon ? "BOOM! Blasted ahead to island " + target + "." : "Sucked back to island " + target + ".";
        tooltipBody.text = rule;
    }

    public void HideTooltip() { if (tooltip.gameObject.activeSelf) tooltip.gameObject.SetActive(false); }

    // ── Tile guide ─────────────────────────────────────────────────────────────
    void BuildGuide(Transform root)
    {
        guidePage = UiKit.Overlay(root, "Tile guide page", new Color(.06f, .03f, .1f, .72f)).gameObject;
        UiKit.Panel(guidePage.transform, "Guide card", A.panelYellow, new Vector2(0, -20), new Vector2(1420, 880));
        UiKit.Ribbon(guidePage.transform, "TILE GUIDE", new Vector2(0, 405), 760, 60);
        UiKit.Text(guidePage.transform, "Roll the dice, hop across the islands and be the first to reach island " + (BoardLayout.TileCount - 1) + "!", 26, UiKit.SoftInk, new Vector2(0, 302), new Vector2(1200, 40), TextAlignmentOptions.Center, true, "Guide intro");
        for (int i = 0; i < TileCatalog.GuideOrder.Length; i++)
        {
            var kind = TileCatalog.GuideOrder[i];
            int col = i % 3, rowIndex = i / 3;
            var cell = UiKit.Image(guidePage.transform, "Guide " + kind, TileCatalog.IsHarmful(kind) ? A.panelPink : A.panelCream, Color.white, new Vector2(-440 + col * 440, 190 - rowIndex * 170), new Vector2(420, 152), true, 2.6f);
            UiKit.Badge(cell.transform, TileCatalog.Icon(kind), TileCatalog.BadgeColor(kind), new Vector2(-140, 0), 104);
            UiKit.Text(cell.transform, TileCatalog.Title(kind), 27, UiKit.Ink, new Vector2(56, 40), new Vector2(280, 40), TextAlignmentOptions.Left, true, "Title").textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Text(cell.transform, TileCatalog.Rule(kind), 20, UiKit.SoftInk, new Vector2(56, -18), new Vector2(280, 90), TextAlignmentOptions.TopLeft, true, "Rule");
        }
        UiKit.Text(guidePage.transform, "Good islands are bright, bad islands sit on pink cards. Shields block one bad island. Bad island visits lower your score.", 22, UiKit.SoftInk, new Vector2(0, -300), new Vector2(1260, 60), TextAlignmentOptions.Center, true, "Guide footer");
        UiKit.Button(guidePage.transform, "GOT IT!", UiColor.Green, new Vector2(0, -385), new Vector2(340, 88), CloseGuide, 36, "Guide back");
        guidePage.SetActive(false);
    }

    public bool GuideOpen => guidePage.activeSelf;
    public void OpenGuide(Action onClosed) { onGuideClosed = onClosed; guidePage.SetActive(true); guidePage.transform.SetAsLastSibling(); }
    public void CloseGuide() { if (!guidePage.activeSelf) return; guidePage.SetActive(false); onGuideClosed?.Invoke(); }

    // ── Victory ────────────────────────────────────────────────────────────────
    public Action OnRaceAgain, OnLeaderboard, OnMainMenu;

    void BuildVictory(Transform root)
    {
        victoryPage = UiKit.Overlay(root, "Victory page", new Color(.06f, .03f, .1f, .6f)).gameObject;
        UiKit.Panel(victoryPage.transform, "Victory card", A.panelYellow, new Vector2(0, -30), new Vector2(1240, 860));
        var ribbon = UiKit.Ribbon(victoryPage.transform, "WE HAVE A CHAMPION!", new Vector2(0, 395), 900, 54);
        ribbon.gameObject.AddComponent<UiWobble>().Let(w => { w.bob = 4; w.rotate = 1.5f; });

        var portraitBack = UiKit.Image(victoryPage.transform, "Winner portrait back", A.circleYellow, Color.white, new Vector2(-370, 120), new Vector2(300, 300));
        portraitBack.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        victoryPortrait = UiKit.Image(portraitBack.transform, "Winner portrait", null, Color.white, new Vector2(0, -30), new Vector2(380, 380));
        victoryPortrait.preserveAspect = true;
        var trophy = UiKit.Image(victoryPage.transform, "Trophy", A.medalGold, Color.white, new Vector2(-230, 0), new Vector2(110, 150));
        trophy.preserveAspect = true; trophy.gameObject.AddComponent<UiWobble>().rotate = 8;
        victoryName = UiKit.OutlinedText(victoryPage.transform, "", 64, new Color32(255, 236, 120, 255), new Vector2(-370, -100), new Vector2(520, 80), TextAlignmentOptions.Center, .3f, "Winner name");
        victoryName.enableAutoSizing = true; victoryName.fontSizeMin = 28; victoryName.fontSizeMax = 64; victoryName.textWrappingMode = TextWrappingModes.NoWrap;
        victoryRank = UiKit.Text(victoryPage.transform, "", 26, UiKit.SoftInk, new Vector2(-370, -160), new Vector2(520, 40), TextAlignmentOptions.Center, true, "Winner rank");

        StatCard(new Vector2(110, 210), "SCORE", out victoryScore, A.iconStar, UiColor.Yellow);
        StatCard(new Vector2(400, 210), "TIME", out victoryTime, A.iconClock, UiColor.Blue);
        StatCard(new Vector2(110, 70), "BAD ISLANDS", out victoryBad, A.iconCross, UiColor.Red);
        StatCard(new Vector2(400, 70), "TURNS", out victoryTurns, A.iconRestart, UiColor.Green);
        UiKit.Text(victoryPage.transform, "FINAL STANDINGS", 28, UiKit.Ink, new Vector2(255, -30), new Vector2(560, 40), TextAlignmentOptions.Center, true, "Standings title");
        victoryStandings = UiKit.Text(victoryPage.transform, "", 25, UiKit.Ink, new Vector2(255, -150), new Vector2(560, 200), TextAlignmentOptions.Top, true, "Standings");

        UiKit.Button(victoryPage.transform, "RACE AGAIN", UiColor.Green, new Vector2(-380, -370), new Vector2(340, 92), () => OnRaceAgain?.Invoke(), 36, "Victory race again");
        UiKit.Button(victoryPage.transform, "LEADERBOARD", UiColor.Blue, new Vector2(0, -370), new Vector2(340, 92), () => OnLeaderboard?.Invoke(), 34, "Victory leaderboard");
        UiKit.Button(victoryPage.transform, "MAIN MENU", UiColor.Red, new Vector2(380, -370), new Vector2(340, 92), () => OnMainMenu?.Invoke(), 36, "Victory main menu");
        victoryPage.SetActive(false);

        void StatCard(Vector2 position, string label, out TextMeshProUGUI value, Sprite icon, UiColor color)
        {
            var plate = UiKit.Image(victoryPage.transform, label + " card", A.panelCream, Color.white, position, new Vector2(270, 124), true, 2.6f);
            UiKit.Badge(plate.transform, icon, color, new Vector2(-92, 0), 74);
            UiKit.Text(plate.transform, label, 20, UiKit.SoftInk, new Vector2(36, 30), new Vector2(180, 30), TextAlignmentOptions.Center, true, "Label");
            value = UiKit.Text(plate.transform, "", 44, UiKit.Ink, new Vector2(36, -14), new Vector2(180, 60), TextAlignmentOptions.Center, true, "Value");
        }
    }

    public void ShowVictory(RaceController.Racer winner, int score, int seconds, int rank, IReadOnlyList<RaceController.Racer> standings)
    {
        var character = A.CharacterAt(winner.character);
        victoryPortrait.sprite = character?.portrait;
        victoryName.text = winner.name;
        victoryName.color = Color.Lerp(winner.color, Color.white, .25f);
        victoryRank.text = rank > 0 ? "Hall of Fame rank #" + rank : "Not quite a Hall of Fame score";
        victoryScore.text = score.ToString();
        victoryTime.text = TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
        victoryBad.text = winner.badTiles.ToString();
        victoryTurns.text = winner.turns.ToString();
        var lines = new System.Text.StringBuilder();
        for (int i = 0; i < standings.Count; i++)
        {
            var r = standings[i];
            lines.Append(i + 1).Append(".  <color=#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(r.color, Color.black, .25f))).Append('>').Append(r.name).Append("</color>")
                .Append("  <size=80%><color=#8A6A45>island ").Append(r.tile).Append("</color></size>\n");
        }
        victoryStandings.text = lines.ToString();
        victoryPage.SetActive(true);
        victoryPage.transform.SetAsLastSibling();
        host.StartCoroutine(Punch((RectTransform)victoryPage.transform, .12f));
    }

    public bool VictoryOpen => victoryPage.activeSelf;
    public void HideVictory() => victoryPage.SetActive(false);

    // ── Fades & helpers ────────────────────────────────────────────────────────
    IEnumerator FadeIn()
    {
        float t = 0;
        while (t < 1f) { t += Time.unscaledDeltaTime / .6f; fade.color = new Color(fade.color.r, fade.color.g, fade.color.b, 1f - t); yield return null; }
        fade.gameObject.SetActive(false);
    }

    public IEnumerator FadeOut()
    {
        fade.gameObject.SetActive(true); fade.raycastTarget = true; fade.transform.SetAsLastSibling();
        float t = 0;
        while (t < 1f) { t += Time.unscaledDeltaTime / .4f; fade.color = new Color(fade.color.r, fade.color.g, fade.color.b, t); yield return null; }
    }

    static IEnumerator Punch(RectTransform rect, float amount)
    {
        float t = 0;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / .3f;
            rect.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * amount);
            yield return null;
        }
        rect.localScale = Vector3.one;
    }

    static void DropShadow(Image image)
    {
        var shadow = image.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .3f);
        shadow.effectDistance = new Vector2(0, -8);
    }

    static float EaseOutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
}
