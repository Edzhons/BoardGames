using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>Saves finished games to one JSON file per board game in the player's persistent data folder.</summary>
public static class LeaderboardStore
{
    [Serializable]
    public sealed class Entry
    {
        public string name;
        public int character;
        public int score;
        public int seconds;
        /// <summary>Circus Islands: bad islands visited. Lucky Strip: bad fields landed on (bust, police, tax).</summary>
        public int badTiles;
        public int turns;
        /// <summary>Lucky Strip: HIGH/LOW bets the winner guessed right.</summary>
        public int betsWon;
        public int racers;
        public bool cpu;
        public string date;
    }

    [Serializable] sealed class Data { public List<Entry> entries = new List<Entry>(); }

    const int MaxEntries = 50;

    public static string FilePath(BoardGame game) =>
        Path.Combine(Application.persistentDataPath, game == BoardGame.LuckyStrip ? "luckyStripResults.json" : "circusResults.json");

    /// <summary>
    /// Circus Islands score rewards a fast race with few turns and few unlucky islands:
    /// 1000 − 2 per second − 75 per bad island − 10 per turn (never below 50).
    /// </summary>
    public static int CalculateScore(int seconds, int badTiles, int turns) =>
        Mathf.Max(50, 1000 - seconds * 2 - badTiles * 75 - turns * 10);

    /// <summary>Lucky Strip has no formula: the score is the winner's chips at the end of the game.</summary>
    public static string ScoreFormula(BoardGame game) => game == BoardGame.LuckyStrip
        ? "Score = the winner's chips at the end (everyone starts with 500)"
        : "Score = 1000 − 2 per second − 75 per bad island − 10 per turn";

    public static List<Entry> Load(BoardGame game)
    {
        MigrateFromOldProductFolder();
        try
        {
            string path = FilePath(game);
            if (!File.Exists(path)) return new List<Entry>();
            var data = JsonUtility.FromJson<Data>(File.ReadAllText(path));
            return (data?.entries ?? new List<Entry>()).Where(e => e != null)
                .OrderByDescending(e => e.score).ThenBy(e => e.seconds).ToList();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not read the " + BoardGames.Title(game) + " leaderboard: " + e.Message);
            return new List<Entry>();
        }
    }

    /// <summary>Adds a result and returns its 1-based rank (0 if it did not make the list).</summary>
    public static int Add(BoardGame game, Entry entry)
    {
        var list = Load(game);
        entry.date = DateTime.Now.ToString("yyyy-MM-dd");
        list.Add(entry);
        list = list.OrderByDescending(e => e.score).ThenBy(e => e.seconds).Take(MaxEntries).ToList();
        try
        {
            File.WriteAllText(FilePath(game), JsonUtility.ToJson(new Data { entries = list }, true));
        }
        catch (Exception e)
        {
            Debug.LogError("Could not save the result: " + e.Message);
            return 0;
        }
        return list.IndexOf(entry) + 1;
    }

    /// <summary>Deletes every saved result of one game.</summary>
    public static void Clear(BoardGame game)
    {
        try { if (File.Exists(FilePath(game))) File.Delete(FilePath(game)); }
        catch (Exception e) { Debug.LogError("Could not reset the " + BoardGames.Title(game) + " leaderboard: " + e.Message); }
    }

    static bool migrationChecked;

    /// <summary>
    /// The game used to be called "Circus Islands", so its results lived in a folder of that name.
    /// Copy them over once so renaming the product doesn't wipe the Hall of Fame.
    /// </summary>
    static void MigrateFromOldProductFolder()
    {
        if (migrationChecked) return;
        migrationChecked = true;
        try
        {
            string target = FilePath(BoardGame.Circus);
            var company = Directory.GetParent(Application.persistentDataPath);
            if (File.Exists(target) || company == null) return;
            string old = Path.Combine(company.FullName, "Circus Islands", "circusResults.json");
            if (File.Exists(old)) File.Copy(old, target);
        }
        catch (Exception e) { Debug.LogWarning("Could not copy the old Circus Islands results: " + e.Message); }
    }
}
