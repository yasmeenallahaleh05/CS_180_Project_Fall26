using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;

// Firebase SDK layer for user collection
public static class FirebaseService
{
    static FirebaseAuth Auth => FirebaseAuth.DefaultInstance;
    static CollectionReference Users => FirebaseFirestore.DefaultInstance.Collection("user");

    /// Call once at game start, before anything else. Returns false if Firebase isn't set up right.
    public static async Task<bool> Init()
    {
        var status = await FirebaseApp.CheckAndFixDependenciesAsync();
        return status == DependencyStatus.Available;
    }

    /// Creates the login account and the user document.
    public static async Task Register(string email, string password, string username)
    {
        var result = await Auth.CreateUserWithEmailAndPasswordAsync(email, password);
        string uid = result.User.UserId;

        // Undo the new account if username already exists
        if (await FindUser(username) != null)
        {
            await result.User.DeleteAsync();
            throw new System.Exception("Username already taken.");
        }

        await Users.Document(uid).SetAsync(new Dictionary<string, object>
        {
            { "username", username },
            { "coins", 0 },
            { "inventory", new List<string>() },
            { "friends", new List<string>() },
            { "topScore", 0 },
            { "leaderboard", 0 },
            { "extraLives", 0 },
            { "doubleCoinTokens", 0 },
            { "skipWordTokens", 0 },
            { "equippedSkin", "default" },
            { "unlockedSkins", new List<string>() }
            // add new default fields here for user stats
        });
    }

    public static async Task Login(string email, string password)
    {
        await Auth.SignInWithEmailAndPasswordAsync(email, password);
    }

    public static void Logout()
    {
        Auth.SignOut();
        loadedUid = null;
    }

    public static string MyUid => Auth.CurrentUser?.UserId;

    /// Finds a user by username and returns null if not found
    public static async Task<DocumentSnapshot> FindUser(string username)
    {
        var snap = await Users.WhereEqualTo("username", username).Limit(1).GetSnapshotAsync();
        foreach (var doc in snap.Documents) return doc;
        return null;
    }

    /// Reads a user's data by UID
    public static async Task<Dictionary<string, object>> GetUser(string uid)
    {
        var doc = await Users.Document(uid).GetSnapshotAsync();
        return doc.Exists ? doc.ToDictionary() : null;
    }

    /// Edits only the fields you pass
    public static Task EditUser(string uid, Dictionary<string, object> changes)
    {
        return Users.Document(uid).UpdateAsync(changes);
    }

    // List fields by add/remove one item without rewriting the whole list
    public static Task AddToList(string uid, string field, string item) =>
        Users.Document(uid).UpdateAsync(field, FieldValue.ArrayUnion(item));

    public static Task RemoveFromList(string uid, string field, string item) =>
        Users.Document(uid).UpdateAsync(field, FieldValue.ArrayRemove(item));

    // ---------- PlayerData ----------

    static string loadedUid;   // whose data is in PlayerData, so returning to the menu doesn't overwrite unsaved coins

    /// Copies a user document (from GetUser) into PlayerData. Missing fields count as 0/empty so older accounts work.
    /// Only loads once per logged-in user.
    public static void LoadPlayerData(Dictionary<string, object> data)
    {
        if (data == null || MyUid == null || loadedUid == MyUid) return;
        loadedUid = MyUid;

        PlayerData.Reset();
        PlayerData.Coins = ReadInt(data, "coins");
        PlayerData.ExtraLives = ReadInt(data, "extraLives");
        PlayerData.DoubleCoinTokens = ReadInt(data, "doubleCoinTokens");
        PlayerData.SkipWordTokens = ReadInt(data, "skipWordTokens");

        if (data.TryGetValue("unlockedSkins", out var skins) && skins is IEnumerable<object> list)
            foreach (var s in list)
                if (s != null) PlayerData.UnlockSkin(s.ToString());

        if (data.TryGetValue("equippedSkin", out var skin) && skin != null)
            PlayerData.EquipSkin(skin.ToString());
    }

    /// PlayerData as absolute values, ready for EditUser
    public static Dictionary<string, object> PlayerDataFields()
    {
        return new Dictionary<string, object>
        {
            { "coins", PlayerData.Coins },
            { "extraLives", PlayerData.ExtraLives },
            { "doubleCoinTokens", PlayerData.DoubleCoinTokens },
            { "skipWordTokens", PlayerData.SkipWordTokens },
            { "equippedSkin", PlayerData.EquippedSkinId },
            { "unlockedSkins", new List<string>(PlayerData.UnlockedSkins) }
        };
    }

    /// Saves PlayerData to the logged-in user's document. Does nothing if not logged in, never throws.
    public static async Task SavePlayerData()
    {
        try
        {
            if (!await Init() || MyUid == null) return;
            await EditUser(MyUid, PlayerDataFields());
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError("Save failed: " + e.Message);
        }
    }

    static int ReadInt(Dictionary<string, object> data, string field)
    {
        return data.TryGetValue(field, out var v) && v != null ? System.Convert.ToInt32(v) : 0;
    }

    /// Live updates, onChange fires immediately and again whenever that user's data changes and Call .Stop() to unsubscribe.
    public static ListenerRegistration Watch(string uid, System.Action<Dictionary<string, object>> onChange)
    {
        return Users.Document(uid).Listen(snap => { if (snap.Exists) onChange(snap.ToDictionary()); });
    }
}