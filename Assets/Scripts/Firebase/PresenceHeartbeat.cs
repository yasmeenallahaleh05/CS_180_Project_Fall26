using System;
using UnityEngine;

// Tells Firestore "I'm online" once a minute while a player is logged in.
// Creates itself automatically when the game starts and survives scene changes, so no setup is needed.
public class PresenceHeartbeat : MonoBehaviour
{
    const float IntervalSeconds = 60f;

    float timer;
    string lastUid;

    // Unity calls this once when the game starts, so this object never has to be placed in a scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("PresenceHeartbeat");
        DontDestroyOnLoad(go);
        go.AddComponent<PresenceHeartbeat>();
    }

    // Uses unscaled time so the heartbeat keeps going while the game is frozen
    void Update()
    {
        if (!FirebaseService.Ready) return;

        string uid = FirebaseService.MyUid;
        if (uid == null) { lastUid = null; return; }     // logged out

        timer += Time.unscaledDeltaTime;
        // send right after logging in, then every minute
        if (uid != lastUid || timer >= IntervalSeconds)
        {
            lastUid = uid;
            timer = 0;
            Send();
        }
    }

    async void Send()
    {
        try { await FirebaseService.UpdatePresence(); }
        catch (Exception e) { Debug.LogWarning("Presence update failed: " + e.Message); }
    }
}
