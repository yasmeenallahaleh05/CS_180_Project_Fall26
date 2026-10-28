using System.Collections.Generic;
using Firebase;
using Firebase.Firestore;
using UnityEngine;

public class Firestore : MonoBehaviour
{
    async void Start()
    {
        var status = await FirebaseApp.CheckAndFixDependenciesAsync();
        if (status != DependencyStatus.Available)
        {
            Debug.LogError("Firebase not ready: " + status);
            return;
        }

        FirebaseFirestore db = FirebaseFirestore.DefaultInstance;

        var data = new Dictionary<string, object>
        {
            { "username", "TestUser" },
            { "coins", 0 },
            { "topScore", 0 }
        };
    }
}