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
            { "leaderboard", 0 }
            // add new default fields here for user stats
        });
    }

    public static async Task Login(string email, string password)
    {
        await Auth.SignInWithEmailAndPasswordAsync(email, password);
    }

    public static void Logout() => Auth.SignOut();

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

    /// Live updates, onChange fires immediately and again whenever that user's data changes and Call .Stop() to unsubscribe.
    public static ListenerRegistration Watch(string uid, System.Action<Dictionary<string, object>> onChange)
    {
        return Users.Document(uid).Listen(snap => { if (snap.Exists) onChange(snap.ToDictionary()); });
    }
}