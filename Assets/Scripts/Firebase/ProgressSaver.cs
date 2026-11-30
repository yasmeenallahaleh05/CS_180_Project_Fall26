using System.Collections.Generic;
using Firebase.Firestore;
using UnityEngine;

// Put on any object in the GAME scene. When a run ends it
// saves the player's PlayerData (wallet now includes this run's coins, power-ups, skins)
// updates topScore if the score is higher than the saved top score
// Listens to onTrueGameOver (not onGameOver), so nothing is saved while an extra life could still be used.
public class ProgressSaver : MonoBehaviour
{
    [SerializeField] GameManager gameManager;

    // Finds the GameManager if it wasn't set in the Inspector
    void Awake()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
    }

   void OnEnable() { gameManager.onTrueGameOver += Save; }
    void OnDisable() { gameManager.onTrueGameOver -= Save; }

    // async because Firebase calls take time; the game keeps running instead of waiting for them
    async void Save()
    {
        // Read these before any await: pressing Enter reloads the scene while the save is still running
        int coins = gameManager.Coins;   // coins collected this run (already added to PlayerData.Coins by GameManager)
        int score = gameManager.Score;   // final score this run

        try
        {
            await FirebaseService.Init();
            if (FirebaseService.MyUid == null)
            {
                Debug.Log("Not logged in, progress not saved.");
                return;
            }

            // Read the saved top score so we only overwrite it when beaten
            var data = await FirebaseService.GetUser(FirebaseService.MyUid);
            long best = 0;
            if (data != null && data.TryGetValue("topScore", out var v) && v != null)
                best = System.Convert.ToInt64(v);

            // Absolute values from PlayerData (wallet, power-ups, skins), so nothing is counted twice
            var changes = FirebaseService.PlayerDataFields();
            if (score > best) changes["topScore"] = score;

            await FirebaseService.EditUser(FirebaseService.MyUid, changes);

            // A new top score can change everyone's position, so refresh the "leaderboard" field for all players
            if (score > best) await FirebaseService.RefreshRanks();
            Debug.Log($"Saved: +{coins} coins (total {PlayerData.Coins})" + (score > best ? $", new top score {score}" : ""));
        }
        catch (System.Exception e)
        {
            Debug.LogError("Save failed: " + e.Message);
        }
    }
}
