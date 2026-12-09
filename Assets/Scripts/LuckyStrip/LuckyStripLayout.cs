using UnityEngine;

/// <summary>Every kind of field on the Lucky Strip.</summary>
public enum StripField { Normal, Start, Jackpot, Lucky7, Bust, Police, Slot, Cash, Tax }

/// <summary>
/// The Lucky Strip board: a square loop of 32 fields around the outside of a 9 × 9 grid, centred on (0, 0).
/// Field 0 is START in the corner nearest the camera; play runs clockwise (up the left side first).
///
/// A player's <b>progress</b> counts every field walked since the start, so field = progress % 32 and the lap is
/// progress / 32. Whoever first completes <see cref="Laps"/> laps ends the game; the richest player wins.
/// </summary>
public static class LuckyStripLayout
{
    public const int FieldCount = 32, Laps = 2, FinishStep = FieldCount * Laps;
    public const float Cell = 1.7f;

    public const int StartChips = 500, Payday = 100, VipBonus = 200, CashChips = 50, TaxChips = 50;
    public const int JackpotSteps = 3, BustSteps = 3;
    /// <summary>The bets a player can choose from (0 = no bet).</summary>
    public static readonly int[] Stakes = { 0, 25, 50, 100, 200 };

    public static readonly Color[] SeatColors =
    {
        new Color32(236, 72, 92, 255), new Color32(64, 150, 240, 255), new Color32(250, 196, 46, 255), new Color32(90, 200, 110, 255)
    };
    public static readonly UiColor[] SeatUiColors = { UiColor.Red, UiColor.Blue, UiColor.Yellow, UiColor.Green };

    static readonly StripField[] Fields =
    {
        StripField.Start,  StripField.Normal, StripField.Cash,   StripField.Jackpot, StripField.Normal, StripField.Bust,   StripField.Lucky7, StripField.Normal,
        StripField.Slot,   StripField.Normal, StripField.Tax,    StripField.Jackpot, StripField.Normal, StripField.Bust,   StripField.Cash,   StripField.Normal,
        StripField.Police, StripField.Normal, StripField.Lucky7, StripField.Slot,    StripField.Normal, StripField.Bust,   StripField.Jackpot, StripField.Normal,
        StripField.Slot,   StripField.Cash,   StripField.Normal, StripField.Bust,    StripField.Tax,    StripField.Lucky7, StripField.Normal, StripField.Police,
    };

    public static StripField FieldAt(int index) => Fields[((index % FieldCount) + FieldCount) % FieldCount];

    public static int FieldIndex(int progress) => ((progress % FieldCount) + FieldCount) % FieldCount;
    public static int Lap(int progress) => Mathf.Min(Laps, progress / FieldCount + 1);

    /// <summary>Grid coordinates (−4…4) of a field.</summary>
    public static Vector2Int Grid(int index)
    {
        index = FieldIndex(index);
        if (index < 8) return new Vector2Int(-4, -4 + index);         // up the left side
        if (index < 16) return new Vector2Int(-4 + (index - 8), 4);   // along the top
        if (index < 24) return new Vector2Int(4, 4 - (index - 16));   // down the right side
        return new Vector2Int(4 - (index - 24), -4);                  // back along the front
    }

    public static Vector3 World(Vector2 grid) => new Vector3(grid.x * Cell, 0, grid.y * Cell);
    public static Vector3 World(int index) => World(Grid(index));
    public static bool IsCorner(int index) => FieldIndex(index) % 8 == 0;

    /// <summary>Total board size in world units.</summary>
    public static float BoardSize => 9 * Cell;

    public static string Title(StripField kind)
    {
        switch (kind)
        {
            case StripField.Start: return "START · PAYDAY";
            case StripField.Jackpot: return "JACKPOT";
            case StripField.Lucky7: return "LUCKY 7";
            case StripField.Bust: return "BUST";
            case StripField.Police: return "POLICE RAID";
            case StripField.Slot: return "SLOT MACHINE";
            case StripField.Cash: return "CASH PRIZE";
            case StripField.Tax: return "HOUSE TAX";
            default: return "THE STRIP";
        }
    }

    public static string Rule(StripField kind)
    {
        switch (kind)
        {
            case StripField.Start: return "Every time you pass START you get +" + Payday + " chips. The game ends when someone finishes " + Laps + " laps.";
            case StripField.Jackpot: return "Big win! Jump " + JackpotSteps + " fields forward.";
            case StripField.Lucky7: return "Lucky you: roll again right away.";
            case StripField.Bust: return "You went bust! Walk " + BustSteps + " fields back.";
            case StripField.Police: return "The casino is raided: skip your next turn.";
            case StripField.Slot: return "Pull the lever! Win or lose chips, or move up to 4 fields.";
            case StripField.Cash: return "Found a winning ticket: +" + CashChips + " chips.";
            case StripField.Tax: return "The house always wins: pay " + TaxChips + " chips.";
            default: return "A quiet spot on the Strip.";
        }
    }

    public static UiColor BadgeColor(StripField kind)
    {
        switch (kind)
        {
            case StripField.Jackpot: return UiColor.Green;
            case StripField.Lucky7: return UiColor.Teal;
            case StripField.Bust: return UiColor.Red;
            case StripField.Police: return UiColor.Blue;
            case StripField.Slot: return UiColor.Purple;
            case StripField.Cash: return UiColor.Yellow;
            case StripField.Tax: return UiColor.Orange;
            case StripField.Start: return UiColor.Orange;
            default: return UiColor.Teal;
        }
    }

    public static Color TileColor(StripField kind)
    {
        switch (kind)
        {
            case StripField.Start: return new Color32(255, 150, 60, 255);
            case StripField.Jackpot: return new Color32(90, 210, 120, 255);
            case StripField.Lucky7: return new Color32(70, 210, 210, 255);
            case StripField.Bust: return new Color32(232, 70, 80, 255);
            case StripField.Police: return new Color32(70, 110, 230, 255);
            case StripField.Slot: return new Color32(170, 100, 240, 255);
            case StripField.Cash: return new Color32(250, 210, 70, 255);
            case StripField.Tax: return new Color32(240, 140, 70, 255);
            default: return new Color32(40, 120, 84, 255);
        }
    }

    public static Sprite Icon(StripField kind)
    {
        var a = CircusAssets.Get;
        if (a == null) return null;
        switch (kind)
        {
            case StripField.Start: return a.iconFlag;
            case StripField.Jackpot: return a.iconDiamond;
            case StripField.Lucky7: return a.iconRestart;
            case StripField.Bust: return a.iconCross;
            case StripField.Police: return a.iconLock;
            case StripField.Slot: return a.iconStar;
            case StripField.Cash: return a.iconCoin;
            case StripField.Tax: return a.iconMinus;
            default: return null;
        }
    }

    public static bool IsHelpful(StripField kind) => kind == StripField.Jackpot || kind == StripField.Lucky7 || kind == StripField.Cash;
    public static bool IsHarmful(StripField kind) => kind == StripField.Bust || kind == StripField.Police || kind == StripField.Tax;
    public static bool IsSpecial(StripField kind) => kind != StripField.Normal;

    // ── Slot machine ──────────────────────────────────────────────────────────
    public enum SlotPrize { Forward4, Forward2, Chips100, MegaJackpot, Back2, Lose50 }

    /// <summary>Weighted prize table: mostly small wins, sometimes a loss, rarely the mega jackpot.</summary>
    public static SlotPrize SpinSlot(float random01)
    {
        if (random01 < .22f) return SlotPrize.Forward2;
        if (random01 < .40f) return SlotPrize.Forward4;
        if (random01 < .62f) return SlotPrize.Chips100;
        if (random01 < .82f) return SlotPrize.Back2;
        if (random01 < .95f) return SlotPrize.Lose50;
        return SlotPrize.MegaJackpot;
    }

    public static string PrizeText(SlotPrize prize)
    {
        switch (prize)
        {
            case SlotPrize.Forward4: return "Move 4 fields forward!";
            case SlotPrize.Forward2: return "Move 2 fields forward!";
            case SlotPrize.Chips100: return "Win 100 chips!";
            case SlotPrize.MegaJackpot: return "7-7-7 MEGA JACKPOT: +300 chips!";
            case SlotPrize.Back2: return "Lemons… move 2 fields back.";
            default: return "Nothing! Lose 50 chips.";
        }
    }
}
