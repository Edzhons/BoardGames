using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hidden demo tools, opened with F10 during a game. They are meant for showing a game to an audience quickly:
/// pick the next dice value, jump ahead, end the game, speed it up or let the CPU play for you.
/// The game is paused while the panel is open.
/// </summary>
public sealed class DemoPanel
{
    public const KeyCode Hotkey = KeyCode.F10;

    /// <summary>Kept for the whole session, so a restarted game stays fast.</summary>
    public static float Speed = 1f;
    public static bool AutoPlay;

    public struct Item
    {
        public string caption;
        public Action action;
        public Func<bool> isOn;
        /// <summary>Only usable between moves (teleports and ending the game would break a move in progress).</summary>
        public bool betweenMoves;
        public UiColor color;
    }

    public static Item Button(string caption, Action action, UiColor color = UiColor.Blue, Func<bool> isOn = null, bool betweenMoves = false) =>
        new Item { caption = caption, action = action, color = color, isOn = isOn, betweenMoves = betweenMoves };

    sealed class Entry { public Button button; public Item item; }

    readonly Transform root;
    readonly Action onClosed;
    readonly List<(string label, Item[] items)> rows = new List<(string, Item[])>();
    readonly List<Entry> entries = new List<Entry>();
    GameObject page;
    TextMeshProUGUI status;
    bool calm;

    public bool IsOpen => page != null && page.activeSelf;
    public string Status => status != null ? status.text : "";

    public DemoPanel(Transform root, Action onClosed)
    {
        this.root = root;
        this.onClosed = onClosed;
    }

    public DemoPanel Row(string label, params Item[] items) { rows.Add((label, items)); return this; }

    void Build()
    {
        var A = CircusAssets.Get;
        const float rowHeight = 70, width = 820;
        float height = 170 + rows.Count * rowHeight + 150;
        var overlay = UiKit.Overlay(root, "Demo tools page", new Color(0, 0, 0, .35f));
        page = overlay.gameObject;
        var panel = UiKit.Image(overlay.transform, "Demo tools", A.panelPurple, Color.white, Vector2.zero, new Vector2(width, height), true, 2.2f);
        HudFx.DropShadow(panel);
        float top = height * .5f;
        UiKit.OutlinedText(panel.transform, "DEMO TOOLS", 50, new Color32(255, 236, 120, 255), new Vector2(0, top - 62), new Vector2(700, 64));
        UiKit.Text(panel.transform, "For showing the game quickly. The game waits while this is open.", 22, Color.white,
            new Vector2(0, top - 112), new Vector2(740, 32), TextAlignmentOptions.Center, true, "Demo subtitle");

        const float buttonsLeft = -165, buttonsRight = 375, gap = 10;
        for (int r = 0; r < rows.Count; r++)
        {
            float y = top - 175 - r * rowHeight;
            var (label, items) = rows[r];
            var labelText = UiKit.OutlinedText(panel.transform, label, 26, Color.white, new Vector2(-272, y), new Vector2(190, 50), TextAlignmentOptions.Left, .22f, "Row " + label);
            labelText.enableAutoSizing = true; labelText.fontSizeMin = 16; labelText.fontSizeMax = 26;
            float buttonWidth = (buttonsRight - buttonsLeft - gap * (items.Length - 1)) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                float x = buttonsLeft + buttonWidth * .5f + i * (buttonWidth + gap);
                var entry = new Entry { item = item };
                entry.button = UiKit.Button(panel.transform, item.caption, item.color, new Vector2(x, y), new Vector2(buttonWidth, 58), () =>
                {
                    item.action?.Invoke();
                    GameAudio.Play(CircusAssets.Get.toggle, .7f);
                    Refresh();
                }, 24, "Demo " + item.caption);
                entries.Add(entry);
            }
        }

        status = UiKit.Text(panel.transform, "", 23, new Color32(255, 236, 120, 255), new Vector2(0, -top + 118), new Vector2(740, 60), TextAlignmentOptions.Center, true, "Demo status");
        status.enableAutoSizing = true; status.fontSizeMin = 14; status.fontSizeMax = 23;
        UiKit.Button(panel.transform, "CLOSE  (F10)", UiColor.Red, new Vector2(0, -top + 52), new Vector2(300, 66), Close, 28, "Demo close");
        page.SetActive(false);
    }

    /// <param name="betweenMoves">False while a piece is moving: buttons that teleport or end the game are disabled.</param>
    public void Open(bool betweenMoves, string statusText)
    {
        if (page == null) Build();
        calm = betweenMoves;
        page.SetActive(true);
        page.transform.SetAsLastSibling();
        SetStatus(betweenMoves ? statusText : "A move is in progress: jumping and ending are available after it.");
        Refresh();
        GameAudio.Play(CircusAssets.Get.toggle, .8f);
    }

    public void Close()
    {
        if (!IsOpen) return;
        page.SetActive(false);
        onClosed?.Invoke();
    }

    public void SetStatus(string text) { if (status != null) status.text = text; }

    void Refresh()
    {
        var A = CircusAssets.Get;
        foreach (var e in entries)
        {
            bool on = e.item.isOn != null && e.item.isOn();
            ((Image)e.button.targetGraphic).sprite = A.Button(on ? UiColor.Green : e.item.color);
            e.button.interactable = calm || !e.item.betweenMoves;
        }
    }

    /// <summary>Buttons for the speed row: 1×, 2× and 4×.</summary>
    public static Item[] SpeedItems(Action changed)
    {
        var list = new List<Item>();
        foreach (float s in new[] { 1f, 2f, 4f })
        {
            float speed = s;
            list.Add(Button(speed + "×", () => { Speed = speed; changed?.Invoke(); }, UiColor.Blue, () => Mathf.Approximately(Speed, speed)));
        }
        return list.ToArray();
    }

    public static Item[] AutoPlayItems(Action changed) => new[]
    {
        Button("OFF", () => { AutoPlay = false; changed?.Invoke(); }, UiColor.Blue, () => !AutoPlay),
        Button("ON: CPU PLAYS FOR YOU", () => { AutoPlay = true; changed?.Invoke(); }, UiColor.Blue, () => AutoPlay),
    };
}
