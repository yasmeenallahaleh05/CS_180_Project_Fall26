using System.Text;
using TMPro;
using UnityEngine;

// Leaderboard page: top 10 players by topScore. Put this on the always-active MenuManager object (Main Menu scene).
public class LeaderboardPanel : MonoBehaviour
{
    [SerializeField] GameObject mainPanel;   // MainMenu UI
    [SerializeField] GameObject panel;       // Leaderboard Panel
    [SerializeField] TMP_Text listText;      // one big text that shows all 10 rows

    void Start()
    {
        panel.SetActive(false);
    }

    // Hook to the main menu's Leaderboard button
    public async void Open()
    {
        mainPanel.SetActive(false);
        panel.SetActive(true);

        if (!FirebaseService.Ready || FirebaseService.MyUid == null)
        {
            listText.text = "Log in to view the leaderboard.";
            return;
        }

        listText.text = "Loading...";
        try
        {
            var players = await FirebaseService.GetTopPlayers(10);
            if (players.Count == 0) { listText.text = "No scores yet. Be the first!"; return; }

            var sb = new StringBuilder();
            sb.AppendLine("<b>#<pos=12%>Player<pos=75%>Top Score</b>");
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                string line = $"{i + 1}.<pos=12%><noparse>{p.Username}</noparse><pos=75%>{p.TopScore}";
                // highlight your own row
                sb.AppendLine(p.Uid == FirebaseService.MyUid ? $"<color=#FFD54F>{line}</color>" : line);
            }
            listText.text = sb.ToString();
        }
        catch (System.Exception e)
        {
            Debug.LogError(e);
            listText.text = "Could not load the leaderboard.";
        }
    }

    // Hook to the Back button on the leaderboard page
    public void Close()
    {
        panel.SetActive(false);
        mainPanel.SetActive(true);
    }
}
