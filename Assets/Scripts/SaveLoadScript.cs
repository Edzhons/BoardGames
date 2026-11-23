using System;
using System.IO;
using UnityEngine;

public class SaveLoadScript : MonoBehaviour
{
    [Serializable]
    public class GameData
    {
        public int characterIndex;
        public string characterName;
        public int playerCount;
    }

    public string saveFileName = "playerData.json";

    public GameData Data { get; private set; } = new GameData();

    private void Start()
    {
        LoadPlayerData();
    }

    public void SavePlayerData(int characterIndex, string characterName, int playerCount)
    {
        Data.characterIndex = characterIndex;
        Data.characterName = characterName;
        Data.playerCount = playerCount;
        WriteData(Data, saveFileName);
    }

    public static void SavePlayerSelection(int characterIndex, string characterName, int playerCount)
    {
        var data = new GameData
        {
            characterIndex = characterIndex,
            characterName = characterName,
            playerCount = playerCount
        };

        WriteData(data, "playerData.json");
    }

    public void LoadPlayerData()
    {
        var path = GetSavePath(saveFileName);
        if (!File.Exists(path))
        {
            Debug.LogWarning("Save file not found at " + path);
            return;
        }

        try
        {
            var json = File.ReadAllText(path);
            Data = JsonUtility.FromJson<GameData>(json) ?? new GameData();
            Debug.Log("Player data loaded from " + path);
        }
        catch (IOException exception)
        {
            Debug.LogError("Could not load player data: " + exception.Message);
        }
    }

    private static void WriteData(GameData data, string fileName)
    {
        var path = GetSavePath(fileName);
        try
        {
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            Debug.Log("Player data saved to " + path);
        }
        catch (IOException exception)
        {
            Debug.LogError("Could not save player data: " + exception.Message);
        }
    }

    private static string GetSavePath(string fileName)
    {
        return Path.Combine(Application.persistentDataPath, fileName);
    }
}
