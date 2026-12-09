using UnityEngine;

/// <summary>The board games in the collection. The number is stored in PlayerPrefs, so keep the values stable.</summary>
public enum BoardGame { Circus = 0, LuckyStrip = 1 }

/// <summary>Names, scenes and player limits of each board game, plus which one the player picked last.</summary>
public static class BoardGames
{
    const string SelectedKey = "SelectedGame";

    public static readonly BoardGame[] All = { BoardGame.Circus, BoardGame.LuckyStrip };

    public static BoardGame Selected
    {
        get => PlayerPrefs.GetInt(SelectedKey, 0) == 1 ? BoardGame.LuckyStrip : BoardGame.Circus;
        set { PlayerPrefs.SetInt(SelectedKey, (int)value); PlayerPrefs.Save(); }
    }

    public static string Title(BoardGame game) => game == BoardGame.LuckyStrip ? "LUCKY STRIP" : "CIRCUS ISLANDS";

    public static string Scene(BoardGame game) => game == BoardGame.LuckyStrip ? "LuckyStrip" : "Circus";

    public static string Tagline(BoardGame game) => game == BoardGame.LuckyStrip
        ? "Bet your chips, roll the dice and get rich!"
        : "Hop across 40 islands to the finish.";

    public static int MinPlayers(BoardGame game) => 1;
    public static int MaxPlayers(BoardGame game) => game == BoardGame.LuckyStrip ? 4 : 7;
    public static int DefaultPlayers(BoardGame game) => 3;

    /// <summary>Each game remembers its own player count ("PlayerCount" is the original Circus key).</summary>
    public static string PlayerCountKey(BoardGame game) => game == BoardGame.LuckyStrip ? "LuckyStripPlayerCount" : "PlayerCount";

    public static int PlayerCount(BoardGame game) =>
        Mathf.Clamp(PlayerPrefs.GetInt(PlayerCountKey(game), DefaultPlayers(game)), MinPlayers(game), MaxPlayers(game));
}
