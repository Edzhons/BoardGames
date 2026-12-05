using UnityEngine;

/// <summary>Every kind of island on the race board.</summary>
public enum TileKind { Start, Normal, Star, Trap, Cannon, Whirlpool, Encore, Cage, Mystery, Shield, Finish }

/// <summary>Display data for each island type: name, rule text, colours and icon.</summary>
public static class TileCatalog
{
    public const int StarSteps = 3;
    public const int TrapSteps = 3;

    /// <summary>Tile types shown in the tile guide, in a sensible reading order.</summary>
    public static readonly TileKind[] GuideOrder =
        { TileKind.Star, TileKind.Cannon, TileKind.Encore, TileKind.Shield, TileKind.Mystery, TileKind.Trap, TileKind.Whirlpool, TileKind.Cage, TileKind.Finish };

    public static bool IsHelpful(TileKind kind) => kind == TileKind.Star || kind == TileKind.Cannon || kind == TileKind.Encore || kind == TileKind.Shield;
    public static bool IsHarmful(TileKind kind) => kind == TileKind.Trap || kind == TileKind.Whirlpool || kind == TileKind.Cage;

    public static string Title(TileKind kind)
    {
        switch (kind)
        {
            case TileKind.Start: return "START";
            case TileKind.Star: return "LUCKY STAR";
            case TileKind.Trap: return "SPIKE TRAP";
            case TileKind.Cannon: return "HUMAN CANNON";
            case TileKind.Whirlpool: return "WHIRLPOOL";
            case TileKind.Encore: return "ENCORE!";
            case TileKind.Cage: return "LION CAGE";
            case TileKind.Mystery: return "MYSTERY BOX";
            case TileKind.Shield: return "HEART SHIELD";
            case TileKind.Finish: return "FINISH";
            default: return "ISLAND";
        }
    }

    public static string Rule(TileKind kind)
    {
        switch (kind)
        {
            case TileKind.Start: return "Everyone starts here.";
            case TileKind.Star: return "Zoom " + StarSteps + " islands forward.";
            case TileKind.Trap: return "Ouch! Stumble " + TrapSteps + " islands back.";
            case TileKind.Cannon: return "BOOM! Get blasted far ahead along the dotted arc.";
            case TileKind.Whirlpool: return "Sucked under and washed back along the purple arc.";
            case TileKind.Encore: return "Take another roll right away.";
            case TileKind.Cage: return "Locked up! Skip your next turn.";
            case TileKind.Mystery: return "Anything can happen: move, swap, shield or roll again.";
            case TileKind.Shield: return "Blocks the next trap, whirlpool or cage.";
            case TileKind.Finish: return "First racer to reach it wins the show!";
            default: return "A calm island. Nothing happens.";
        }
    }

    /// <summary>Top surface colour of the island.</summary>
    public static Color TopColor(TileKind kind)
    {
        switch (kind)
        {
            case TileKind.Star: return new Color32(255, 204, 51, 255);
            case TileKind.Trap: return new Color32(222, 66, 74, 255);
            case TileKind.Cannon: return new Color32(64, 150, 230, 255);
            case TileKind.Whirlpool: return new Color32(118, 74, 196, 255);
            case TileKind.Encore: return new Color32(84, 205, 110, 255);
            case TileKind.Cage: return new Color32(92, 86, 104, 255);
            case TileKind.Mystery: return new Color32(236, 104, 190, 255);
            case TileKind.Shield: return new Color32(70, 212, 214, 255);
            case TileKind.Start: return new Color32(255, 240, 200, 255);
            case TileKind.Finish: return Color.white;
            default: return Color.white;
        }
    }

    public static UiColor BadgeColor(TileKind kind)
    {
        switch (kind)
        {
            case TileKind.Star: return UiColor.Yellow;
            case TileKind.Trap: return UiColor.Red;
            case TileKind.Cannon: return UiColor.Blue;
            case TileKind.Whirlpool: return UiColor.Purple;
            case TileKind.Encore: return UiColor.Green;
            case TileKind.Cage: return UiColor.Orange;
            case TileKind.Mystery: return UiColor.Purple;
            case TileKind.Shield: return UiColor.Teal;
            case TileKind.Finish: return UiColor.Orange;
            default: return UiColor.Green;
        }
    }

    public static Sprite Icon(TileKind kind)
    {
        var a = CircusAssets.Get;
        if (a == null) return null;
        switch (kind)
        {
            case TileKind.Star: return a.iconStar;
            case TileKind.Trap: return a.iconCross;
            case TileKind.Cannon: return a.iconLightning;
            case TileKind.Whirlpool: return a.swirlSprite;
            case TileKind.Encore: return a.iconRestart;
            case TileKind.Cage: return a.iconLock;
            case TileKind.Mystery: return a.iconQuestion;
            case TileKind.Shield: return a.iconHeart;
            case TileKind.Finish: return a.iconTrophy;
            case TileKind.Start: return a.iconFlag;
            default: return null;
        }
    }

    /// <summary>White glyph icons need no tint; coloured art icons (star, heart, lightning) keep their colours.</summary>
    public static Color IconTint(TileKind kind) => Color.white;
}
