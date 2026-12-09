using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens the shared Hall of Fame panel from the main menu.</summary>
public sealed class MainMenuLeaderboardController : MonoBehaviour
{
    LeaderboardPanel panel;

    void Awake()
    {
        var canvas = UiKit.CreateCanvas("Main Menu Leaderboard", 90);
        panel = new LeaderboardPanel(canvas.transform, null);
        var target = GameObject.Find("LeaderboardButton");
        if (target != null && target.TryGetComponent(out Button button)) button.onClick.AddListener(() => panel.Open(BoardGames.Selected));
        else Debug.LogWarning("Main menu Leaderboard button was not found.");
    }

    void Update()
    {
        if (panel != null && panel.IsOpen && Input.GetKeyDown(KeyCode.Escape)) panel.Close();
    }

    public void Open() => panel?.Open(BoardGames.Selected);
}
