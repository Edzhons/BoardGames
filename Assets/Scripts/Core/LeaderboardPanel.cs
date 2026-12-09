using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Hall of Fame" overlay (main menu, pause menus and victory screens). Each board game has its own tab and
/// its own results, and each tab can be reset after a confirmation.
/// </summary>
public sealed class LeaderboardPanel
{
    const int VisibleRows = 8;
    readonly GameObject root, confirmPage;
    readonly RectTransform rowsRoot, headersRoot;
    readonly TextMeshProUGUI emptyLabel, formulaLabel, confirmBody;
    readonly Button resetButton;
    readonly Dictionary<BoardGame, Image> tabs = new Dictionary<BoardGame, Image>();
    readonly Action onClose;
    BoardGame game;
    int highlightRank;

    public bool IsOpen => root.activeSelf;
    public BoardGame Game => game;

    public LeaderboardPanel(Transform canvas, Action onClose)
    {
        this.onClose = onClose;
        var A = CircusAssets.Get;
        root = UiKit.Overlay(canvas, "Leaderboard page", new Color(.06f, .03f, .1f, .72f)).gameObject;
        UiKit.Panel(root.transform, "Leaderboard card", A.panelYellow, new Vector2(0, -20), new Vector2(1180, 900));
        UiKit.Ribbon(root.transform, "HALL OF FAME", new Vector2(0, 410), 820, 60);

        float tabX = -200;
        foreach (var g in BoardGames.All)
        {
            var chosen = g;
            var tab = UiKit.Button(root.transform, BoardGames.Title(g), UiColor.Purple, new Vector2(tabX, 312), new Vector2(380, 74), () => ShowGame(chosen), 30, "Leaderboard tab " + g);
            tabs[g] = (Image)tab.targetGraphic;
            tabX += 400;
        }
        formulaLabel = UiKit.Text(root.transform, "", 21, UiKit.SoftInk, new Vector2(0, 252), new Vector2(1060, 34), TextAlignmentOptions.Center, false, "Score formula");
        headersRoot = UiKit.Rect(root.transform, "Headers", new Vector2(0, 212), new Vector2(1100, 34));

        rowsRoot = UiKit.Rect(root.transform, "Rows", Vector2.zero, new Vector2(1100, 600));
        emptyLabel = UiKit.Text(root.transform, "", 30, UiKit.Ink, new Vector2(0, -40), new Vector2(900, 200), TextAlignmentOptions.Center, true, "Empty leaderboard");
        resetButton = UiKit.Button(root.transform, "RESET", UiColor.Red, new Vector2(-200, -405), new Vector2(320, 88), AskReset, 36, "Leaderboard reset");
        UiKit.Button(root.transform, "BACK", UiColor.Green, new Vector2(200, -405), new Vector2(320, 88), Close, 36, "Leaderboard back");

        // Confirmation dialog for the reset button
        confirmPage = UiKit.Overlay(root.transform, "Reset confirm page", new Color(.06f, .03f, .1f, .6f)).gameObject;
        UiKit.Panel(confirmPage.transform, "Reset confirm card", A.panelCream, new Vector2(0, 0), new Vector2(780, 420), 2f);
        UiKit.Badge(confirmPage.transform, A.iconExclamation, UiColor.Red, new Vector2(0, 150), 110);
        UiKit.Text(confirmPage.transform, "RESET RESULTS?", 44, UiKit.Ink, new Vector2(0, 60), new Vector2(700, 60), TextAlignmentOptions.Center, true, "Reset confirm title");
        confirmBody = UiKit.Text(confirmPage.transform, "", 26, UiKit.SoftInk, new Vector2(0, -10), new Vector2(680, 80), TextAlignmentOptions.Center, true, "Reset confirm body");
        UiKit.Button(confirmPage.transform, "YES, DELETE", UiColor.Red, new Vector2(-170, -125), new Vector2(300, 86), ConfirmReset, 32, "Reset confirm yes");
        UiKit.Button(confirmPage.transform, "KEEP THEM", UiColor.Green, new Vector2(170, -125), new Vector2(300, 86), () => confirmPage.SetActive(false), 32, "Reset confirm no");
        confirmPage.SetActive(false);

        root.SetActive(false);
    }

    public bool ConfirmOpen => confirmPage.activeSelf;

    /// <summary>Opens on the given game's tab; highlight is the 1-based rank of a result that was just saved.</summary>
    public void Open(BoardGame showGame, int highlight = 0)
    {
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        confirmPage.SetActive(false);
        highlightRank = highlight;
        game = showGame;
        Rebuild();
    }

    public void Close()
    {
        if (!root.activeSelf) return;
        if (confirmPage.activeSelf) { confirmPage.SetActive(false); return; } // Esc first closes the dialog
        root.SetActive(false);
        onClose?.Invoke();
    }

    public void ShowGame(BoardGame showGame)
    {
        if (showGame != game) highlightRank = 0; // the highlight belongs to the game that was just played
        game = showGame;
        Rebuild();
    }

    void AskReset()
    {
        int count = LeaderboardStore.Load(game).Count;
        confirmBody.text = "Delete all " + count + (count == 1 ? " result" : " results") + " of <b>" + BoardGames.Title(game) + "</b>?\nThis can't be undone.";
        confirmPage.SetActive(true);
        confirmPage.transform.SetAsLastSibling();
    }

    void ConfirmReset()
    {
        LeaderboardStore.Clear(game);
        confirmPage.SetActive(false);
        highlightRank = 0;
        GameAudio.Play(CircusAssets.Get?.whoosh, .7f);
        Rebuild();
    }

    void Rebuild()
    {
        var A = CircusAssets.Get;
        bool strip = game == BoardGame.LuckyStrip;
        foreach (var pair in tabs) pair.Value.sprite = A.Button(pair.Key == game ? UiColor.Orange : UiColor.Purple);
        formulaLabel.text = LeaderboardStore.ScoreFormula(game);

        for (int i = headersRoot.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(headersRoot.GetChild(i).gameObject);
        Header("RANK", -470, 110); Header(strip ? "PLAYER" : "RACER", -215, 380); Header(strip ? "CHIPS" : "SCORE", 105, 160); Header("TIME", 265, 140);
        Header(strip ? "BETS WON" : "BAD", 385, 120); Header("TURNS", 490, 90);
        void Header(string text, float x, float width)
        {
            var label = UiKit.Text(headersRoot, text, 22, UiKit.SoftInk, new Vector2(x, 0), new Vector2(width, 30), TextAlignmentOptions.Center, true, "Header " + text);
            label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = 22; // long words shrink instead of overlapping
        }

        for (int i = rowsRoot.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(rowsRoot.GetChild(i).gameObject);
        List<LeaderboardStore.Entry> entries = LeaderboardStore.Load(game);
        emptyLabel.text = strip ? "No Lucky Strip games finished yet.\nGet rich on the Strip to claim the first spot!"
                               : "No races finished yet.\nWin a race on the Circus Islands to claim the first spot!";
        emptyLabel.gameObject.SetActive(entries.Count == 0);
        resetButton.interactable = entries.Count > 0;

        for (int i = 0; i < Mathf.Min(VisibleRows, entries.Count); i++)
        {
            var e = entries[i];
            float y = 150 - i * 68;
            bool highlighted = highlightRank == i + 1;
            var row = UiKit.Image(rowsRoot, "Result row " + (i + 1), highlighted ? A.panelPink : A.panelCream, Color.white, new Vector2(0, y), new Vector2(1080, 62), true, 3f);
            if (i < 3)
            {
                var medal = UiKit.Image(row.transform, "Medal", i == 0 ? A.medalGold : i == 1 ? A.medalSilver : A.medalBronze, Color.white, new Vector2(-470, 4), new Vector2(46, 62));
                medal.preserveAspect = true;
            }
            else UiKit.OutlinedText(row.transform, (i + 1).ToString(), 30, Color.white, new Vector2(-470, 2), new Vector2(80, 50));

            var character = A.CharacterAt(e.character);
            var portraitBack = UiKit.Image(row.transform, "Portrait back", A.circleBlue, Color.white, new Vector2(-370, 0), new Vector2(56, 56));
            var mask = portraitBack.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;
            if (character != null && character.portrait != null)
            {
                var portrait = UiKit.Image(portraitBack.transform, "Portrait", character.portrait, Color.white, new Vector2(0, -8), new Vector2(76, 76));
                portrait.preserveAspect = true;
            }
            var name = UiKit.Text(row.transform, (string.IsNullOrWhiteSpace(e.name) ? "Unknown player" : e.name) + (e.cpu ? " <size=70%><color=#8A6A45>(CPU)</color></size>" : ""),
                28, UiKit.Ink, new Vector2(-170, 1), new Vector2(330, 54), TextAlignmentOptions.Left, true, "Player name");
            name.textWrappingMode = TextWrappingModes.NoWrap; name.overflowMode = TextOverflowModes.Ellipsis;
            UiKit.Text(row.transform, e.score + (strip ? "" : "<size=65%> P</size>"), 32, new Color32(196, 92, 24, 255), new Vector2(105, 1), new Vector2(160, 54), TextAlignmentOptions.Center, true, "Score");
            UiKit.Text(row.transform, TimeSpan.FromSeconds(Mathf.Max(0, e.seconds)).ToString(@"mm\:ss"), 28, UiKit.Ink, new Vector2(265, 1), new Vector2(140, 54), TextAlignmentOptions.Center, true, "Time");
            if (strip) UiKit.Text(row.transform, e.betsWon.ToString(), 28, new Color32(46, 140, 70, 255), new Vector2(385, 1), new Vector2(120, 54), TextAlignmentOptions.Center, true, "Bets won");
            else UiKit.Text(row.transform, e.badTiles.ToString(), 28, new Color32(186, 46, 52, 255), new Vector2(390, 1), new Vector2(110, 54), TextAlignmentOptions.Center, true, "Bad islands");
            UiKit.Text(row.transform, e.turns.ToString(), 28, UiKit.Ink, new Vector2(490, 1), new Vector2(110, 54), TextAlignmentOptions.Center, true, "Turns");
        }
    }
}
