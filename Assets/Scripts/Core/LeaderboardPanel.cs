using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>"Hall of Fame" overlay listing previous races (used by the main menu and the pause menu).</summary>
public sealed class LeaderboardPanel
{
    const int VisibleRows = 8;
    readonly GameObject root;
    readonly RectTransform rowsRoot;
    readonly TextMeshProUGUI emptyLabel;
    readonly Action onClose;
    int highlightRank;

    public bool IsOpen => root.activeSelf;

    public LeaderboardPanel(Transform canvas, Action onClose)
    {
        this.onClose = onClose;
        var A = CircusAssets.Get;
        root = UiKit.Overlay(canvas, "Leaderboard page", new Color(.06f, .03f, .1f, .72f)).gameObject;
        UiKit.Panel(root.transform, "Leaderboard card", A.panelYellow, new Vector2(0, -20), new Vector2(1180, 880));
        UiKit.Ribbon(root.transform, "HALL OF FAME", new Vector2(0, 405), 820, 60);
        UiKit.Text(root.transform, "Score = 1000 − 2 per second − 75 per bad island − 10 per turn", 21, UiKit.SoftInk, new Vector2(0, 300), new Vector2(1000, 34), TextAlignmentOptions.Center, false, "Score formula");

        float headerY = 255;
        Header("RANK", -470, 110); Header("RACER", -215, 380); Header("SCORE", 105, 160); Header("TIME", 265, 140); Header("BAD", 390, 110); Header("TURNS", 480, 110);
        void Header(string text, float x, float width) =>
            UiKit.Text(root.transform, text, 22, UiKit.SoftInk, new Vector2(x, headerY), new Vector2(width, 30), TextAlignmentOptions.Center, true, "Header " + text);

        rowsRoot = UiKit.Rect(root.transform, "Rows", Vector2.zero, new Vector2(1100, 600));
        emptyLabel = UiKit.Text(root.transform, "No races finished yet.\nWin a race on the Circus Islands to claim the first spot!", 30, UiKit.Ink, new Vector2(0, -10), new Vector2(900, 200), TextAlignmentOptions.Center, true, "Empty leaderboard");
        UiKit.Button(root.transform, "BACK", UiColor.Green, new Vector2(0, -400), new Vector2(340, 88), Close, 36, "Leaderboard back");
        root.SetActive(false);
    }

    public void Open(int highlight = 0)
    {
        highlightRank = highlight;
        Rebuild();
        root.SetActive(true);
        root.transform.SetAsLastSibling();
    }

    public void Close()
    {
        if (!root.activeSelf) return;
        root.SetActive(false);
        onClose?.Invoke();
    }

    void Rebuild()
    {
        for (int i = rowsRoot.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(rowsRoot.GetChild(i).gameObject);
        List<LeaderboardStore.Entry> entries = LeaderboardStore.Load();
        emptyLabel.gameObject.SetActive(entries.Count == 0);
        var A = CircusAssets.Get;
        for (int i = 0; i < Mathf.Min(VisibleRows, entries.Count); i++)
        {
            var e = entries[i];
            float y = 195 - i * 72;
            bool highlighted = highlightRank == i + 1;
            var row = UiKit.Image(rowsRoot, "Result row " + (i + 1), highlighted ? A.panelPink : A.panelCream, Color.white, new Vector2(0, y), new Vector2(1080, 64), true, 3f);
            if (i < 3)
            {
                var medal = UiKit.Image(row.transform, "Medal", i == 0 ? A.medalGold : i == 1 ? A.medalSilver : A.medalBronze, Color.white, new Vector2(-470, 4), new Vector2(46, 64));
                medal.preserveAspect = true;
            }
            else UiKit.OutlinedText(row.transform, (i + 1).ToString(), 30, Color.white, new Vector2(-470, 2), new Vector2(80, 50));

            var character = A.CharacterAt(e.character);
            var portraitBack = UiKit.Image(row.transform, "Portrait back", A.circleBlue, Color.white, new Vector2(-370, 0), new Vector2(58, 58));
            var mask = portraitBack.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;
            if (character != null && character.portrait != null)
            {
                var portrait = UiKit.Image(portraitBack.transform, "Portrait", character.portrait, Color.white, new Vector2(0, -8), new Vector2(78, 78));
                portrait.preserveAspect = true;
            }
            var name = UiKit.Text(row.transform, (string.IsNullOrWhiteSpace(e.name) ? "Unknown racer" : e.name) + (e.cpu ? " <size=70%><color=#8A6A45>(CPU)</color></size>" : ""),
                28, UiKit.Ink, new Vector2(-170, 1), new Vector2(330, 54), TextAlignmentOptions.Left, true, "Racer name");
            name.textWrappingMode = TextWrappingModes.NoWrap; name.overflowMode = TextOverflowModes.Ellipsis;
            UiKit.Text(row.transform, e.score + "<size=65%> P</size>", 32, new Color32(196, 92, 24, 255), new Vector2(105, 1), new Vector2(160, 54), TextAlignmentOptions.Center, true, "Score");
            UiKit.Text(row.transform, TimeSpan.FromSeconds(Mathf.Max(0, e.seconds)).ToString(@"mm\:ss"), 28, UiKit.Ink, new Vector2(265, 1), new Vector2(140, 54), TextAlignmentOptions.Center, true, "Time");
            UiKit.Text(row.transform, e.badTiles.ToString(), 28, new Color32(186, 46, 52, 255), new Vector2(390, 1), new Vector2(110, 54), TextAlignmentOptions.Center, true, "Bad islands");
            UiKit.Text(row.transform, e.turns.ToString(), 28, UiKit.Ink, new Vector2(480, 1), new Vector2(110, 54), TextAlignmentOptions.Center, true, "Turns");
        }
    }
}
