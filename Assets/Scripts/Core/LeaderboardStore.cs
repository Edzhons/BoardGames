using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>Saves finished races to a JSON file in the player's persistent data folder.</summary>
public static class LeaderboardStore
{
    [Serializable]
    public sealed class Entry
    {
        public string name;
        public int character;
        public int score;
        public int seconds;
        public int badTiles;
        public int turns;
        public int racers;
        public bool cpu;
        public string date;
    }

    [Serializable] sealed class Data { public List<Entry> entries = new List<Entry>(); }

    const int MaxEntries = 50;
    public static string FilePath => Path.Combine(Application.persistentDataPath, "circusResults.json");

    /// <summary>
    /// Score rewards a fast race with few turns and few unlucky islands:
    /// 1000 − 2 per second − 75 per bad island − 10 per turn (never below 50).
    /// </summary>
    public static int CalculateScore(int seconds, int badTiles, int turns) =>
        Mathf.Max(50, 1000 - seconds * 2 - badTiles * 75 - turns * 10);

    public static List<Entry> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<Entry>();
            var data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
            return (data?.entries ?? new List<Entry>()).Where(e => e != null)
                .OrderByDescending(e => e.score).ThenBy(e => e.seconds).ToList();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not read the leaderboard: " + e.Message);
            return new List<Entry>();
        }
    }

    /// <summary>Adds a result and returns its 1-based rank (0 if it did not make the list).</summary>
    public static int Add(Entry entry)
    {
        var list = Load();
        entry.date = DateTime.Now.ToString("yyyy-MM-dd");
        list.Add(entry);
        list = list.OrderByDescending(e => e.score).ThenBy(e => e.seconds).Take(MaxEntries).ToList();
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(new Data { entries = list }, true));
        }
        catch (Exception e)
        {
            Debug.LogError("Could not save the race result: " + e.Message);
            return 0;
        }
        return list.IndexOf(entry) + 1;
    }
}
