using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>In-race HUD for Circus Islands: the racers card plus the shared HUD widgets (see HudWidgets.cs).</summary>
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
    TextMeshProUGUI turnLabel;
    RectTransform turnRibbon;
    ToastCard toast;
    TooltipCard tooltip;
    DicePanel dice;
    TopBar topBar;
    GuidePage guide;
    VictoryCard victory;
    ScreenFade fade;

    public Button RollButton => dice.RollButton;
    public Button PauseButton => topBar.PauseButton;
    public Button CameraButton => topBar.CameraButton;
    public Button GuideButton => topBar.GuideButton;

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
        HudFx.DropShadow(card);
        UiKit.OutlinedText(card.transform, "RACERS", 34, new Color32(255, 236, 120, 255), new Vector2(0, cardHeight * .5f - 46), new Vector2(380, 50));
        for (int i = 0; i < racers.Count; i++) rows.Add(BuildRow(card.transform, racers[i], i, cardHeight));

        // ── Turn ribbon (top centre) ───────────────────────────────────────────
        turnRibbon = UiKit.Ribbon(root, "", Vector2.zero, 700, 46);
        UiKit.Anchor(turnRibbon, new Vector2(.5f, 1), new Vector2(0, -14));
        turnRibbon.pivot = new Vector2(.5f, 1);
        turnLabel = turnRibbon.Find("Ribbon title").GetComponent<TextMeshProUGUI>();

        topBar = new TopBar(root, "ESC  pause    SPACE  roll    C  camera", openGuide, toggleCamera, pause);
        dice = new DicePanel(host, root, diceTexture, roll);
        toast = new ToastCard(host, root);
        tooltip = new TooltipCard(root);

        var cards = TileCatalog.GuideOrder.Select(k => new GuidePage.Card(TileCatalog.Icon(k), TileCatalog.BadgeColor(k), TileCatalog.Title(k), TileCatalog.Rule(k), TileCatalog.IsHarmful(k))).ToList();
        guide = new GuidePage(root, "TILE GUIDE", "Roll the dice, hop across the islands and be the first to reach island " + finish + "!", cards,
            "Good islands are bright, bad islands sit on pink cards. Shields block one bad island. Bad island visits lower your score.");
        victory = new VictoryCard(host, root, "RACE AGAIN", () => OnRaceAgain?.Invoke(), () => OnLeaderboard?.Invoke(), () => OnMainMenu?.Invoke());

        fade = new ScreenFade(host, root);
    }

    RosterRow BuildRow(Transform card, RaceController.Racer racer, int index, float cardHeight)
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

    public void SetBanner(string text) { turnLabel.text = text; host.StartCoroutine(HudFx.Punch(turnRibbon, .08f)); }
    public void SetTurn(RaceController.Racer racer) => SetBanner(HudFx.Possessive(racer.name));
    public void SetTimer(float seconds) => topBar.SetTime(seconds);
    public void SetRollState(bool humanCanRoll, string status) => dice.SetState(humanCanRoll, status);
    public void ShowDiceResult(int value) => dice.ShowResult(value);
    public void ClearDiceResult() => dice.ClearResult();
    public void Toast(Sprite icon, UiColor badgeColor, string title, string body, float duration = 2.6f) => toast.Show(icon, badgeColor, title, body, duration);

    public void ShowTooltip(int tile, TileKind kind, int target)
    {
        string rule = TileCatalog.Rule(kind);
        if (target >= 0) rule = kind == TileKind.Cannon ? "BOOM! Blasted ahead to island " + target + "." : "Sucked back to island " + target + ".";
        tooltip.Show(TileCatalog.Icon(kind), TileCatalog.BadgeColor(kind), (tile == 0 ? "" : "ISLAND " + tile + " · ") + TileCatalog.Title(kind), rule);
    }

    public void HideTooltip() => tooltip.Hide();

    public bool GuideOpen => guide.IsOpen;
    public void OpenGuide(Action onClosed) => guide.Open(onClosed);
    public void CloseGuide() => guide.Close();

    // ── Victory ────────────────────────────────────────────────────────────────
    public Action OnRaceAgain, OnLeaderboard, OnMainMenu;

    public void ShowVictory(RaceController.Racer winner, int score, int seconds, int rank, IReadOnlyList<RaceController.Racer> standings)
    {
        var stats = new[]
        {
            new VictoryCard.Stat("SCORE", score.ToString(), A.iconStar, UiColor.Yellow),
            new VictoryCard.Stat("TIME", TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss"), A.iconClock, UiColor.Blue),
            new VictoryCard.Stat("BAD ISLANDS", winner.badTiles.ToString(), A.iconCross, UiColor.Red),
            new VictoryCard.Stat("TURNS", winner.turns.ToString(), A.iconRestart, UiColor.Green),
        };
        var lines = new System.Text.StringBuilder();
        for (int i = 0; i < standings.Count; i++)
        {
            var r = standings[i];
            lines.Append(i + 1).Append(".  <color=#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(r.color, Color.black, .25f))).Append('>').Append(r.name).Append("</color>")
                .Append("  <size=80%><color=#8A6A45>island ").Append(r.tile).Append("</color></size>\n");
        }
        victory.Show(winner.character, winner.name, winner.color, rank, stats, lines.ToString());
    }

    public bool VictoryOpen => victory.IsOpen;
    public void HideVictory() => victory.Hide();

    public IEnumerator FadeOut() => fade.FadeOut();
}
