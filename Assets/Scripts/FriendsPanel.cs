using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

// Friends page: add a friend by username, and see your friends' top scores and online status.
// Put this on the always-active MenuManager object.
public class FriendsPanel : MonoBehaviour
{
    [SerializeField] GameObject mainPanel;       // MainMenu UI
    [SerializeField] GameObject panel;           // Friends Panel
    [SerializeField] TMP_InputField friendInput;
    [SerializeField] TMP_Text statusText;        // "Added Alex!" / "User not found."
    [SerializeField] TMP_Text listText;          // one big text with all friends

    const float RefreshSeconds = 20f;            // re-check online status while the page is open
    bool busy;
    float timer;

    void Start()
    {
        panel.SetActive(false);
    }

    void Update()
    {
        if (!panel.activeSelf) return;
        timer += Time.unscaledDeltaTime;
        if (timer >= RefreshSeconds) { timer = 0; _ = Refresh(); }
    }

    // Hook to the main menu's Friends button
    public void Open()
    {
        mainPanel.SetActive(false);
        panel.SetActive(true);
        statusText.text = "";
        friendInput.text = "";
        timer = 0;
        _ = Refresh();
    }

    // Hook to the Back button
    public void Close()
    {
        panel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // Hook to the Add button
    public async void AddFriend()
    {
        if (busy) return;
        if (!FirebaseService.Ready || FirebaseService.MyUid == null) { statusText.text = "Log in first."; return; }

        busy = true;
        statusText.text = "Adding...";
        try
        {
            var friend = await FirebaseService.AddFriend(friendInput.text);
            friendInput.text = "";
            statusText.text = "Added " + friend.Username + "!";
            await Refresh();
        }
        catch (FriendException e)
        {
            statusText.text = e.Message;      // "User not found.", "Already friends.", etc.
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            statusText.text = "Something went wrong. Try again.";
        }
        busy = false;
    }

    async Task Refresh()
    {
        if (!FirebaseService.Ready || FirebaseService.MyUid == null)
        {
            listText.text = "Log in to see your friends.";
            return;
        }

        try
        {
            var friends = await FirebaseService.GetFriends();
            if (friends.Count == 0) { listText.text = "No friends yet. Add one above!"; return; }

            var sb = new StringBuilder();
            sb.AppendLine("<b>Friend<pos=45%>Top Score<pos=70%>Status</b>");
            foreach (var f in friends.OrderByDescending(x => x.Online).ThenBy(x => x.Username))
            {
                string status = f.Online ? "<color=#4CAF50>Online</color>" : "<color=#9E9E9E>Offline</color>";
                sb.AppendLine($"<noparse>{f.Username}</noparse><pos=45%>{f.TopScore}<pos=70%>{status}");
            }
            listText.text = sb.ToString();
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            listText.text = "Could not load friends.";
        }
    }
}
