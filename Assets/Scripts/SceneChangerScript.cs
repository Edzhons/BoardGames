using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChangerScript : MonoBehaviour
{
    public SaveLoadScript saveLoadScript;
    public FadeScript fadeScript;
    public string gameSceneName = "Circus";

    public void ExitGame()
    {
        StartCoroutine(Delay("quit", -1, string.Empty, -1));
    }

    // Kept for scenes or UI buttons that use the teacher project's method name.
    public void CLoseGame()
    {
        ExitGame();
    }

    public void StartGame(int characterIndex, string playerName, int playerCount)
    {
        StartCoroutine(Delay("play", characterIndex, playerName, playerCount));
    }

    public void ToMainMenu()
    {
        StartCoroutine(Delay("menu", -1, string.Empty, -1));
    }

    public IEnumerator Delay(string action, int characterIndex, string playerName, int playerCount)
    {
        if (action == "quit")
        {
            if (fadeScript != null)
                yield return fadeScript.FadeOut(0.05f);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            yield break;
        }

        if (action == "play")
        {
            if (saveLoadScript != null)
                saveLoadScript.SavePlayerData(characterIndex, playerName, playerCount);
            else
                SaveLoadScript.SavePlayerSelection(characterIndex, playerName, playerCount);

            if (fadeScript != null)
                yield return fadeScript.FadeOut(0.05f);

            SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
            yield break;
        }

        if (action == "menu")
        {
            if (fadeScript != null)
                yield return fadeScript.FadeOut(0.05f);

            SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
        }
    }
}
