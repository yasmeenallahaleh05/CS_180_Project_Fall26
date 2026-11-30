using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

// Friends list as a dropdown on the main menu, plus an "add friend by username" box.
// On the always-active MenuManager object in the Main Menu scene.
public class FriendsDropdown : MonoBehaviour
{
    [SerializeField] GameObject container;        // group holding everything below; lives inside MainMenu UI
    [SerializeField] TMP_Dropdown dropdown;
    [SerializeField] TMP_InputField friendInput;
    [SerializeField] TMP_Text statusText;         // "Added Alex!" / "User not found."

    const float RefreshSeconds = 20f;             // re-check scores and online status
    bool busy;
    float timer;
    string lastUid;

    void Awake()
    {
        // The dropdown is a viewer, not a chooser: after picking a row, snap back to the "Friends (N)" title
        dropdown.onValueChanged.AddListener(_ => dropdown.SetValueWithoutNotify(0));
    }

    // Shows the friends group only while logged in, and refreshes the list on login and every RefreshSeconds
    void Update()
    {
        string uid = FirebaseService.Ready ? FirebaseService.MyUid : null;

        // Only show the friends group while logged in
        if (container.activeSelf != (uid != null)) container.SetActive(uid != null);
        if (uid == null) { lastUid = null; return; }

        timer += Time.unscaledDeltaTime;
        if (uid != lastUid || timer >= RefreshSeconds)
        {
            lastUid = uid;
            timer = 0;
            if (!dropdown.IsExpanded) _ = Refresh();   // don't rebuild the list while the player is looking at it
        }
    }

    // Hook to the Add button
    public async void AddFriend()
    {
        if (busy) return;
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

    // Rebuilds the dropdown from Firestore: online friends first, then by name
    async Task Refresh()
    {
        try
        {
            var friends = await FirebaseService.GetFriends();

            // First row is the title that shows while the dropdown is closed
            var options = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData($"Friends ({friends.Count})")
            };
            foreach (var f in friends.OrderByDescending(x => x.Online).ThenBy(x => x.Username))
            {
                string status = f.Online ? "<color=#4CAF50>Online</color>" : "<color=#9E9E9E>Offline</color>";
                options.Add(new TMP_Dropdown.OptionData($"<noparse>{f.Username}</noparse>  -  {f.TopScore}  -  {status}"));
            }

            dropdown.ClearOptions();
            dropdown.AddOptions(options);
            dropdown.SetValueWithoutNotify(0);
            dropdown.RefreshShownValue();
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }
}