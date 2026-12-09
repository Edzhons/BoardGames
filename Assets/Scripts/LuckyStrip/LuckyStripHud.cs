using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Lucky Strip HUD: the players card, the bet panel, the slot machine and the shared HUD widgets (see HudWidgets.cs).</summary>
public sealed class LuckyStripHud
{
    sealed class PlayerRow
    {
        public Image background, police, bar, leader;
        public TextMeshProUGUI name, chips, lap;
        public RectTransform rect;
    }

    readonly MonoBehaviour host;
    readonly CircusAssets A;
    public Canvas Canvas { get; }
    readonly List<PlayerRow> rows = new List<PlayerRow>();
    TextMeshProUGUI turnLabel, stakeLabel, betHint, finalLapLine, flashText;
    RectTransform finalLapPill;
    float cardHeight;
    Coroutine rowMover, flashRoutine;
    RectTransform turnRibbon, betPanel;
    Button highButton, lowButton, stakeDown, stakeUp;
    GameObject slotPage;
    Image[] reels;
    TextMeshProUGUI slotResult;
    ToastCard toast;
    TooltipCard tooltip;
    DicePanel dice;
    TopBar topBar;
    GuidePage guide;
    VictoryCard victory;
    ScreenFade fade;

    public Action OnPlayAgain, OnLeaderboard, OnMainMenu;
    /// <summary>The cursor entered (true = HIGH, false = LOW) or left (null) one of the bet buttons.</summary>
    public Action<bool?> OnBetHover;
    public Button RollButton => dice.RollButton;
    public bool GuideOpen => guide.IsOpen;
    public bool VictoryOpen => victory.IsOpen;
    public bool BetPanelOpen => betPanel.gameObject.activeSelf;
    public bool SlotOpen => slotPage.activeSelf;
    public string ToastTitle => toast.Title;
    public string FinalLapText => finalLapPill.gameObject.activeSelf ? finalLapLine.text : "";
    /// <summary>Index of the player marked as the current leader, or -1 when nobody is ahead.</summary>
    public int LeaderIndex { get; private set; } = -1;
    /// <summary>Player indices from the top row of the card down.</summary>
    public IReadOnlyList<int> RowOrder => rowOrder;
    readonly List<int> rowOrder = new List<int>();

    public LuckyStripHud(MonoBehaviour host)
    {
        this.host = host;
        A = CircusAssets.Get;
        Canvas = UiKit.CreateCanvas("Lucky Strip HUD", 10);
    }

    public void Build(IReadOnlyList<LuckyStripController.Player> players, RenderTexture diceTexture, Action roll, Action pause, Action toggleCamera, Action openGuide,
        Action<int> changeStake, Action<bool> chooseSide)
    {
        var root = Canvas.transform;

        // ── Players card (top left) ────────────────────────────────────────────
        cardHeight = 96 + players.Count * 92;
        var card = UiKit.Image(root, "Players card", A.panelYellow, Color.white, Vector2.zero, new Vector2(450, cardHeight), true, 2.2f);
        UiKit.Anchor((RectTransform)card.transform, new Vector2(0, 1), new Vector2(22, -22));
        HudFx.DropShadow(card);
        UiKit.OutlinedText(card.transform, "MOST CHIPS WINS", 34, new Color32(255, 236, 120, 255), new Vector2(0, cardHeight * .5f - 46), new Vector2(400, 50));
        for (int i = 0; i < players.Count; i++) rows.Add(BuildRow(card.transform, players[i], i, cardHeight));

        // ── Turn ribbon (top centre) ───────────────────────────────────────────
        turnRibbon = UiKit.Ribbon(root, "", Vector2.zero, 700, 46);
        UiKit.Anchor(turnRibbon, new Vector2(.5f, 1), new Vector2(0, -14));
        turnRibbon.pivot = new Vector2(.5f, 1);
        turnLabel = turnRibbon.Find("Ribbon title").GetComponent<TextMeshProUGUI>();

        // ── Final lap banner (under the turn ribbon) ───────────────────────────
        var pill = UiKit.Image(root, "Final lap banner", A.sliderBack, new Color32(40, 16, 50, 235), Vector2.zero, new Vector2(820, 50), true);
        finalLapPill = (RectTransform)pill.transform;
        UiKit.Anchor(finalLapPill, new Vector2(.5f, 1), new Vector2(0, -158));
        finalLapLine = UiKit.Text(finalLapPill, "", 24, new Color32(255, 236, 120, 255), Vector2.zero, new Vector2(790, 40), TextAlignmentOptions.Center, true, "Final lap text");
        finalLapLine.textWrappingMode = TextWrappingModes.NoWrap; finalLapLine.enableAutoSizing = true; finalLapLine.fontSizeMin = 14; finalLapLine.fontSizeMax = 24;
        finalLapPill.gameObject.SetActive(false);
        flashText = UiKit.OutlinedText(root, "", 150, new Color32(255, 236, 120, 255), new Vector2(0, 60), new Vector2(1400, 200), TextAlignmentOptions.Center, .3f, "Final lap flash");
        flashText.textWrappingMode = TextWrappingModes.NoWrap;
        flashText.gameObject.SetActive(false);

        topBar = new TopBar(root, "ESC pause   SPACE roll   ←/→ bet   ↑/↓ high/low   C camera", openGuide, toggleCamera, pause);
        dice = new DicePanel(host, root, diceTexture, roll);

        // ── Bet panel (above the dice) ─────────────────────────────────────────
        var betImage = UiKit.Image(root, "Bet panel", A.panelCream, Color.white, Vector2.zero, new Vector2(420, 290), true, 2.6f);
        betPanel = (RectTransform)betImage.transform;
        UiKit.Anchor(betPanel, new Vector2(1, 0), new Vector2(-28, 520));
        HudFx.DropShadow(betImage);
        UiKit.Text(betPanel, "PLACE YOUR BET", 28, UiKit.Ink, new Vector2(0, 108), new Vector2(380, 40), TextAlignmentOptions.Center, true, "Bet title");
        stakeDown = UiKit.IconButton(betPanel, A.iconMinus, UiColor.Orange, new Vector2(-140, 52), 62, () => changeStake(-1), "Stake down");
        stakeUp = UiKit.IconButton(betPanel, A.iconPlus, UiColor.Orange, new Vector2(140, 52), 62, () => changeStake(1), "Stake up");
        var stakeBack = UiKit.Image(betPanel, "Stake back", A.sliderBack, new Color32(40, 30, 50, 255), new Vector2(0, 52), new Vector2(190, 62), true, 2f);
        UiKit.Image(stakeBack.transform, "Stake coin", A.iconCoin, Color.white, new Vector2(-66, 0), new Vector2(40, 40)).preserveAspect = true;
        stakeLabel = UiKit.OutlinedText(stakeBack.transform, "50", 38, new Color32(255, 230, 110, 255), new Vector2(18, 2), new Vector2(130, 56), TextAlignmentOptions.Center, .25f, "Bet amount");
        highButton = UiKit.Button(betPanel, "HIGH 4–6", UiColor.Green, new Vector2(-98, -32), new Vector2(186, 82), () => chooseSide(true), 32, "Bet high");
        lowButton = UiKit.Button(betPanel, "LOW 1–3", UiColor.Purple, new Vector2(98, -32), new Vector2(186, 82), () => chooseSide(false), 32, "Bet low");
        highButton.gameObject.AddComponent<BetHover>().Let(h => h.enter = () => OnBetHover?.Invoke(true)).exit = () => OnBetHover?.Invoke(null);
        lowButton.gameObject.AddComponent<BetHover>().Let(h => h.enter = () => OnBetHover?.Invoke(false)).exit = () => OnBetHover?.Invoke(null);
        betHint = UiKit.Text(betPanel, "", 20, UiKit.SoftInk, new Vector2(0, -106), new Vector2(390, 40), TextAlignmentOptions.Center, true, "Bet hint");
        betPanel.gameObject.SetActive(false);

        toast = new ToastCard(host, root);
        tooltip = new TooltipCard(root);
        BuildSlotMachine(root);

        var cards = new List<GuidePage.Card>
        {
            new GuidePage.Card(A.iconCoin, UiColor.Yellow, "BET, THEN ROLL", "Bet chips on HIGH (4–6) or LOW (1–3). Guess right and win your bet, guess wrong and lose it."),
            new GuidePage.Card(A.iconFlag, UiColor.Orange, "PAYDAY", LuckyStripLayout.Rule(StripField.Start)),
            Card(StripField.Jackpot), Card(StripField.Lucky7), Card(StripField.Slot), Card(StripField.Cash),
            Card(StripField.Bust, true), Card(StripField.Police, true), Card(StripField.Tax, true),
        };
        guide = new GuidePage(root, "HOW TO PLAY", "Most chips wins! Everyone starts with " + LuckyStripLayout.StartChips + " chips. The game ends as soon as someone finishes "
            + LuckyStripLayout.Laps + " laps, so win chips while you can.", cards,
            "The first to finish gets +" + LuckyStripLayout.VipBonus + " chips. Hover HIGH or LOW to see where you could land. Jumps and slides don't trigger a field.");
        victory = new VictoryCard(host, root, "PLAY AGAIN", () => OnPlayAgain?.Invoke(), () => OnLeaderboard?.Invoke(), () => OnMainMenu?.Invoke());

        fade = new ScreenFade(host, root);
    }

    static GuidePage.Card Card(StripField kind, bool harmful = false) =>
        new GuidePage.Card(LuckyStripLayout.Icon(kind), LuckyStripLayout.BadgeColor(kind), LuckyStripLayout.Title(kind), LuckyStripLayout.Rule(kind), harmful);

    PlayerRow BuildRow(Transform card, LuckyStripController.Player player, int index, float cardHeight)
    {
        var row = new PlayerRow();
        float y = cardHeight * .5f - 124 - index * 92;
        row.background = UiKit.Image(card, "Player row " + index, A.panelCream, Color.white, new Vector2(0, y), new Vector2(410, 84), true, 3.4f);
        row.rect = (RectTransform)row.background.transform;
        var portraitBack = UiKit.Image(row.rect, "Portrait back", A.Circle(LuckyStripLayout.SeatUiColors[player.seat]), Color.white, new Vector2(-163, 0), new Vector2(64, 64));
        portraitBack.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var character = A.CharacterAt(player.character);
        if (character != null && character.portrait != null)
            UiKit.Image(portraitBack.transform, "Portrait", character.portrait, Color.white, new Vector2(0, -9), new Vector2(88, 88)).preserveAspect = true;
        row.name = UiKit.Text(row.rect, "", 25, UiKit.Ink, new Vector2(-30, 18), new Vector2(200, 34), TextAlignmentOptions.Left, true, "Name");
        row.name.textWrappingMode = TextWrappingModes.NoWrap; row.name.overflowMode = TextOverflowModes.Ellipsis;
        UiKit.Image(row.rect, "Chip icon", A.iconCoin, Color.white, new Vector2(98, 18), new Vector2(28, 28)).preserveAspect = true;
        row.chips = UiKit.Text(row.rect, "", 26, new Color32(150, 96, 10, 255), new Vector2(150, 18), new Vector2(80, 34), TextAlignmentOptions.Left, true, "Chips");
        var barBack = UiKit.Image(row.rect, "Lap bar back", A.sliderBack, Color.white, new Vector2(-28, -18), new Vector2(200, 16), true, 3f);
        row.bar = UiKit.Image(barBack.transform, "Lap bar", A.sliderFill, LuckyStripLayout.SeatColors[player.seat], Vector2.zero, new Vector2(200, 16), true, 3f);
        row.bar.type = Image.Type.Filled; row.bar.fillMethod = Image.FillMethod.Horizontal;
        row.lap = UiKit.Text(row.rect, "", 19, UiKit.SoftInk, new Vector2(140, -18), new Vector2(110, 28), TextAlignmentOptions.Center, true, "Lap");
        row.police = UiKit.Image(row.rect, "Locked up", A.iconLock, Color.white, new Vector2(178, 28), new Vector2(22, 26));
        row.leader = UiKit.Image(row.rect, "Leader", A.medalGold != null ? A.medalGold : A.iconTrophy, Color.white, new Vector2(-186, 16), new Vector2(46, 54));
        row.leader.preserveAspect = true;
        row.leader.gameObject.SetActive(false);
        return row;
    }

    float RowY(int slot) => cardHeight * .5f - 124 - slot * 92;

    public void UpdateRoster(IReadOnlyList<LuckyStripController.Player> players, int active)
    {
        // Rows are sorted the way the game is decided: most chips first, then furthest along
        var order = new List<int>();
        for (int i = 0; i < players.Count && i < rows.Count; i++) order.Add(i);
        order.Sort((a, b) => players[a].chips != players[b].chips ? players[b].chips.CompareTo(players[a].chips)
            : players[a].progress != players[b].progress ? players[b].progress.CompareTo(players[a].progress) : a.CompareTo(b));
        // The trophy only shows when someone has strictly more chips than everyone else
        LeaderIndex = order.Count > 1 && players[order[0]].chips > players[order[1]].chips ? order[0] : -1;
        bool moved = rowOrder.Count != order.Count;
        for (int k = 0; k < order.Count && !moved; k++) moved = rowOrder[k] != order[k];
        rowOrder.Clear(); rowOrder.AddRange(order);
        if (moved)
        {
            if (rowMover != null) host.StopCoroutine(rowMover);
            rowMover = host.StartCoroutine(MoveRows());
        }
        for (int i = 0; i < players.Count && i < rows.Count; i++)
        {
            rows[i].leader.gameObject.SetActive(i == LeaderIndex);
            var p = players[i]; var row = rows[i];
            row.name.text = p.name + (p.cpu ? " <size=70%><color=#9A7A55>CPU</color></size>" : "");
            row.chips.text = p.chips.ToString();
            row.lap.text = p.Finished ? "DONE" : "LAP " + LuckyStripLayout.Lap(p.progress) + "/" + LuckyStripLayout.Laps;
            row.bar.fillAmount = Mathf.Clamp01(p.progress / (float)LuckyStripLayout.FinishStep);
            row.police.enabled = p.skipTurns > 0;
            bool isActive = i == active;
            row.background.sprite = isActive ? A.panelPink : A.panelCream;
            row.rect.localScale = Vector3.one * (isActive ? 1.04f : 1f);
        }
    }

    IEnumerator MoveRows()
    {
        var starts = new float[rows.Count];
        for (int i = 0; i < rows.Count; i++) starts[i] = rows[i].rect.anchoredPosition.y;
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / .35f)
        {
            float e = 1f - (1f - t) * (1f - t);
            for (int slot = 0; slot < rowOrder.Count; slot++)
            {
                var r = rows[rowOrder[slot]].rect;
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, Mathf.Lerp(starts[rowOrder[slot]], RowY(slot), e));
            }
            yield return null;
        }
        for (int slot = 0; slot < rowOrder.Count; slot++)
        {
            var r = rows[rowOrder[slot]].rect;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, RowY(slot));
        }
        rowMover = null;
    }

    /// <summary>A big flash in the middle of the screen, then a banner that stays under the turn ribbon.</summary>
    public void ShowFinalLap(string title, string line)
    {
        finalLapLine.text = "<b>" + title + "</b>   " + line;
        finalLapPill.gameObject.SetActive(true);
        host.StartCoroutine(HudFx.Punch(finalLapPill, .12f));
        flashText.text = title;
        if (flashRoutine != null) host.StopCoroutine(flashRoutine);
        flashRoutine = host.StartCoroutine(Flash());
        GameAudio.Play(A.good, 1f);
    }

    IEnumerator Flash()
    {
        flashText.gameObject.SetActive(true);
        flashText.transform.SetAsLastSibling();
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.8f)
        {
            float pop = t < .15f ? Mathf.Lerp(.4f, 1.1f, t / .15f) : Mathf.Lerp(1.1f, 1f, (t - .15f) / .85f);
            flashText.rectTransform.localScale = Vector3.one * pop;
            flashText.alpha = t < .7f ? 1f : Mathf.Lerp(1f, 0f, (t - .7f) / .3f);
            yield return null;
        }
        flashText.gameObject.SetActive(false);
        flashRoutine = null;
    }

    public void PunchChips(int index) { if (index >= 0 && index < rows.Count) host.StartCoroutine(HudFx.Punch(rows[index].chips.rectTransform, .25f)); }

    // ── Bet panel ──────────────────────────────────────────────────────────────
    public void ShowBet(bool visible)
    {
        if (betPanel.gameObject.activeSelf == visible) return;
        betPanel.gameObject.SetActive(visible);
        if (visible) host.StartCoroutine(HudFx.Punch(betPanel, .06f));
        else OnBetHover?.Invoke(null);
    }

    public void SetBet(int stake, bool high, int chips, bool interactive)
    {
        stakeLabel.text = stake == 0 ? "NO BET" : stake.ToString();
        ((Image)highButton.targetGraphic).sprite = A.Button(high ? UiColor.Green : UiColor.Purple);
        ((Image)lowButton.targetGraphic).sprite = A.Button(!high ? UiColor.Green : UiColor.Purple);
        betHint.text = stake == 0 ? (chips == 0 ? "You're broke! Roll without a bet." : "Just roll: no chips at risk.")
                                  : "Right: <color=#2E8B3E>+" + stake + "</color>   Wrong: <color=#C0303A>−" + stake + "</color>";
        highButton.interactable = lowButton.interactable = interactive && stake > 0;
        stakeDown.interactable = stakeUp.interactable = interactive && chips > 0;
    }

    public void PunchStake() => host.StartCoroutine(HudFx.Punch(stakeLabel.rectTransform, .2f));

    // ── Slot machine ───────────────────────────────────────────────────────────
    void BuildSlotMachine(Transform root)
    {
        var overlay = UiKit.Overlay(root, "Slot machine page", new Color(0, 0, 0, .45f));
        slotPage = overlay.gameObject;
        var panel = UiKit.Image(overlay.transform, "Slot cabinet", A.panelPurple, Color.white, new Vector2(0, 40), new Vector2(720, 420), true, 2.2f);
        HudFx.DropShadow(panel);
        UiKit.OutlinedText(panel.transform, "SLOT MACHINE", 52, new Color32(255, 236, 120, 255), new Vector2(0, 150), new Vector2(640, 70));
        reels = new Image[3];
        for (int r = 0; r < 3; r++)
        {
            var window = UiKit.Image(panel.transform, "Reel window " + (r + 1), A.panelCream, Color.white, new Vector2(-200 + r * 200, 10), new Vector2(170, 170), true, 2.6f);
            reels[r] = UiKit.Image(window.transform, "Reel " + (r + 1), A.iconStar, Color.white, Vector2.zero, new Vector2(110, 110));
            reels[r].preserveAspect = true;
        }
        slotResult = UiKit.OutlinedText(panel.transform, "", 34, Color.white, new Vector2(0, -130), new Vector2(660, 60), TextAlignmentOptions.Center, .28f, "Slot result");
        slotPage.SetActive(false);
    }

    Sprite[] ReelSymbols => new[] { A.iconStar, A.iconCoin, A.iconDiamond, A.iconHeart, A.iconLightning, A.iconCross };

    static int SymbolFor(LuckyStripLayout.SlotPrize prize)
    {
        switch (prize)
        {
            case LuckyStripLayout.SlotPrize.MegaJackpot: return 0;
            case LuckyStripLayout.SlotPrize.Chips100: return 1;
            case LuckyStripLayout.SlotPrize.Forward4: return 2;
            case LuckyStripLayout.SlotPrize.Forward2: return 4;
            case LuckyStripLayout.SlotPrize.Back2: return 3;
            default: return 5;
        }
    }

    /// <summary>Spins the three reels, stopping them one after another on the prize's symbols.</summary>
    public IEnumerator SpinSlot(LuckyStripLayout.SlotPrize prize, AudioClip tick)
    {
        var symbols = ReelSymbols;
        slotPage.SetActive(true);
        slotPage.transform.SetAsLastSibling();
        slotResult.text = "";
        host.StartCoroutine(HudFx.Punch((RectTransform)slotPage.transform.GetChild(0), .08f));
        int target = SymbolFor(prize);
        bool win = prize != LuckyStripLayout.SlotPrize.Back2 && prize != LuckyStripLayout.SlotPrize.Lose50;
        // A win shows three matching symbols; a loss shows a mixed row
        int[] stops = win ? new[] { target, target, target } : new[] { target, (target + 2) % symbols.Length, (target + 4) % symbols.Length };
        float spin = 0, tickTimer = 0;
        int stopped = 0;
        var counters = new int[3];
        while (stopped < 3)
        {
            spin += Time.deltaTime;
            tickTimer -= Time.deltaTime;
            for (int r = stopped; r < 3; r++)
            {
                counters[r]++;
                reels[r].sprite = symbols[(counters[r] / 3 + r * 2) % symbols.Length];
                reels[r].rectTransform.anchoredPosition = new Vector2(0, Mathf.Sin(spin * 40f + r) * 10f);
            }
            if (tickTimer <= 0 && tick != null) { GameAudio.Play(tick, .35f, .08f); tickTimer = .08f; }
            if (spin > .9f + stopped * .45f)
            {
                reels[stopped].sprite = symbols[stops[stopped]];
                reels[stopped].rectTransform.anchoredPosition = Vector2.zero;
                host.StartCoroutine(HudFx.Punch(reels[stopped].rectTransform, .3f));
                GameAudio.Play(A.diceHit, .7f);
                stopped++;
            }
            yield return null;
        }
        slotResult.text = LuckyStripLayout.PrizeText(prize);
        slotResult.color = win ? new Color32(255, 236, 120, 255) : new Color32(255, 150, 150, 255);
        host.StartCoroutine(HudFx.Punch(slotResult.rectTransform, .2f));
        yield return new WaitForSeconds(1.3f);
        slotPage.SetActive(false);
    }

    // ── Shared widgets ─────────────────────────────────────────────────────────
    public void SetBanner(string text) { turnLabel.text = text; host.StartCoroutine(HudFx.Punch(turnRibbon, .08f)); }
    public void SetTurn(LuckyStripController.Player player) => SetBanner(HudFx.Possessive(player.name));
    public void SetTimer(float seconds) => topBar.SetTime(seconds);
    public void SetRollState(bool humanCanRoll, string status) => dice.SetState(humanCanRoll, status);
    public void ShowDiceResult(int value) => dice.ShowResult(value);
    public void ClearDiceResult() => dice.ClearResult();
    public void Toast(Sprite icon, UiColor color, string title, string body, float duration = 2.4f) => toast.Show(icon, color, title, body, duration);

    public void ShowFieldTooltip(int index)
    {
        var kind = LuckyStripLayout.FieldAt(index);
        tooltip.Show(LuckyStripLayout.Icon(kind) != null ? LuckyStripLayout.Icon(kind) : A.iconStar, LuckyStripLayout.BadgeColor(kind),
            LuckyStripLayout.Title(kind) + "  <size=70%>· FIELD " + index + "</size>", LuckyStripLayout.Rule(kind));
    }

    public void ShowPlayerTooltip(LuckyStripController.Player p)
    {
        string state = p.Finished ? "Finished the Strip!" : "Lap " + LuckyStripLayout.Lap(p.progress) + " of " + LuckyStripLayout.Laps + ", "
            + (LuckyStripLayout.FinishStep - p.progress) + " fields to the finish.";
        tooltip.Show(A.iconPerson, LuckyStripLayout.SeatUiColors[p.seat], p.name.ToUpperInvariant() + " · " + p.chips + " CHIPS",
            state + " Bets won: " + p.betsWon + " of " + p.betsPlaced + ".");
    }

    public void HideTooltip() => tooltip.Hide();

    public void OpenGuide(Action onClosed) => guide.Open(onClosed);
    public void CloseGuide() => guide.Close();

    public void ShowVictory(LuckyStripController.Player winner, int seconds, int rank, IReadOnlyList<LuckyStripController.Player> standings)
    {
        var stats = new[]
        {
            new VictoryCard.Stat("CHIPS", winner.chips.ToString(), A.iconCoin, UiColor.Yellow),
            new VictoryCard.Stat("TIME", TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss"), A.iconClock, UiColor.Blue),
            new VictoryCard.Stat("BETS WON", winner.betsWon + "/" + winner.betsPlaced, A.iconCheck, UiColor.Green),
            new VictoryCard.Stat("TURNS", winner.turns.ToString(), A.iconRestart, UiColor.Purple),
        };
        var lines = new System.Text.StringBuilder();
        for (int i = 0; i < standings.Count; i++)
        {
            var p = standings[i];
            lines.Append(i + 1).Append(".  <color=#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(p.color, Color.black, .3f))).Append('>').Append(p.name).Append("</color>")
                .Append("  <size=80%><color=#8A6A45>").Append(p.chips).Append(" chips").Append(p.Finished ? " · finished" : "").Append("</color></size>\n");
        }
        victory.Show(winner.character, winner.name, winner.color, rank, stats, lines.ToString());
    }

    public IEnumerator FadeOut() => fade.FadeOut();
}

/// <summary>Reports when the mouse enters or leaves a bet button (the board then lights up the reachable fields).</summary>
public sealed class BetHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Action enter, exit;
    public void OnPointerEnter(PointerEventData eventData) => enter?.Invoke();
    public void OnPointerExit(PointerEventData eventData) => exit?.Invoke();
    void OnDisable() => exit?.Invoke();
}
