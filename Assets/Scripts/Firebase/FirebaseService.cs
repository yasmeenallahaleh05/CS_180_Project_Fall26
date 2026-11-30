using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;

/// Shown to the player as-is (e.g. "User not found.").
public class FriendException : Exception
{
    public FriendException(string message) : base(message) { }
}

// Firebase SDK layer: accounts, the "user" collection, leaderboard, friends and online presence.
// Requires the FirebaseAuth and FirebaseFirestore Unity packages (SDK 9+).
// Static so any scene can use it without placing an object. Each player is one document in the "user" collection,
// with the account's UID as the document id.
public static class FirebaseService
{
    static FirebaseAuth Auth => FirebaseAuth.DefaultInstance;
    static CollectionReference Users => FirebaseFirestore.DefaultInstance.Collection("user");

    /// A player is "online" if their last heartbeat is newer than this (heartbeat is sent every 60s).
    const double OnlineWindowSeconds = 150;

    /// True once Init() has succeeded.
    public static bool Ready { get; private set; }

    /// Small summary of a player, used by the leaderboard and friends list.
    public class PlayerInfo
    {
        public string Uid;
        public string Username;
        public long TopScore;
        public bool Online;
    }

    /// Call once at game start, before anything else. Returns false if Firebase isn't set up right.
    public static async Task<bool> Init()
    {
        var status = await FirebaseApp.CheckAndFixDependenciesAsync();
        Ready = status == DependencyStatus.Available;
        return Ready;
    }

    // ------------------------------------------------------------ accounts

    /// Creates the login account AND the user document. The document ID is the account's UID.
    /// Called by MenuAuth.Submit in sign-up mode.
    public static async Task Register(string email, string password, string username)
    {
        var result = await Auth.CreateUserWithEmailAndPasswordAsync(email, password);
        string uid = result.User.UserId;

        // Username already taken? Undo the new account.
        if (await FindUser(username) != null)
        {
            await result.User.DeleteAsync();
            throw new Exception("Username already taken.");
        }

        await Users.Document(uid).SetAsync(new Dictionary<string, object>
        {
            { "username", username },
            { "usernameLower", username.ToLowerInvariant() },   // for case-insensitive search
            { "coins", 0 },
            { "inventory", new List<string>() },
            { "friends", new List<string>() },                  // UIDs of friends
            { "topScore", 0 },
            { "leaderboard", 0 },
            { "lastSeen", FieldValue.ServerTimestamp },
            { "extraLives", 0 },
            { "doubleCoinTokens", 0 },
            { "skipWordTokens", 0 },
            { "equippedSkin", "default" },
            { "unlockedSkins", new List<string>() }
            // add new default fields here
        });
    }

    /// Called by MenuAuth.Submit. Firebase Auth needs an email, so MenuAuth turns the username into one.
    public static async Task Login(string email, string password)
    {
        await Auth.SignInWithEmailAndPasswordAsync(email, password);
    }

    /// Called by MenuAuth's Logout button (and by ShopTests, so tests never save over a real account).
    public static void Logout()
    {
        Auth.SignOut();
        loadedUid = null;
    }

    /// The logged-in player's UID, or null when nobody is logged in.
    public static string MyUid => Auth.CurrentUser?.UserId;

    // ------------------------------------------------------------ user documents

    /// Finds a user by username, ignoring capitals. Returns null if not found.
    /// Use .Id for the UID and .ToDictionary() for the fields.
    public static async Task<DocumentSnapshot> FindUser(string username)
    {
        username = (username ?? "").Trim();

        var snap = await Users.WhereEqualTo("usernameLower", username.ToLowerInvariant()).Limit(1).GetSnapshotAsync();
        foreach (var doc in snap.Documents) return doc;

        // Older accounts created before "usernameLower" existed
        snap = await Users.WhereEqualTo("username", username).Limit(1).GetSnapshotAsync();
        foreach (var doc in snap.Documents) return doc;
        return null;
    }

    /// Reads a user's data by UID (pass MyUid for the logged-in player).
    public static async Task<Dictionary<string, object>> GetUser(string uid)
    {
        var doc = await Users.Document(uid).GetSnapshotAsync();
        return doc.Exists ? doc.ToDictionary() : null;
    }

    /// Edits only the fields you pass, e.g. new Dictionary<string,object>{ {"coins", 50} }
    public static Task EditUser(string uid, Dictionary<string, object> changes)
    {
        return Users.Document(uid).UpdateAsync(changes);
    }

    // List fields: add/remove one item without rewriting the whole list
    public static Task AddToList(string uid, string field, string item) =>
        Users.Document(uid).UpdateAsync(field, FieldValue.ArrayUnion(item));

    public static Task RemoveFromList(string uid, string field, string item) =>
        Users.Document(uid).UpdateAsync(field, FieldValue.ArrayRemove(item));

    /// Live updates: onChange fires immediately and again whenever that user's data changes. Call .Stop() to unsubscribe.
    public static ListenerRegistration Watch(string uid, Action<Dictionary<string, object>> onChange)
    {
        return Users.Document(uid).Listen(snap => { if (snap.Exists) onChange(snap.ToDictionary()); });
    }

    // ------------------------------------------------------------ player data (coins, power-ups, skins)

    static string loadedUid;   // whose data is in PlayerData, so returning to the menu doesn't overwrite unsaved coins

    /// Copies a user document (from GetUser) into PlayerData. Missing fields count as 0/empty so older accounts work.
    /// Only loads once per logged-in user.
    /// Called by MenuAuth.ShowLoggedIn after login, sign-up or auto-login.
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
    /// Called by Shop after every purchase.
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

    // ------------------------------------------------------------ leaderboard

    /// Top players by topScore, highest first. Players with a score of 0 are left out.
    /// Called by LeaderboardPanel.Open.
    public static async Task<List<PlayerInfo>> GetTopPlayers(int count = 10)
    {
        var snap = await Users.OrderByDescending("topScore").Limit(count).GetSnapshotAsync();
        var list = new List<PlayerInfo>();
        foreach (var doc in snap.Documents)
        {
            var info = ToInfo(doc);
            if (info.TopScore > 0) list.Add(info);
        }
        return list;
    }

    // ------------------------------------------------------------ friends

    /// Adds a friend by username to the logged-in player's friends array.
    /// Throws FriendException with a player-friendly message if it can't.
    /// Called by FriendsDropdown.AddFriend.
    public static async Task<PlayerInfo> AddFriend(string username)
    {
        username = (username ?? "").Trim();
        if (username.Length == 0) throw new FriendException("Enter a username.");

        var found = await FindUser(username);
        if (found == null) throw new FriendException("User not found.");
        if (found.Id == MyUid) throw new FriendException("You can't add yourself.");

        var me = await GetUser(MyUid);
        if (me != null && me.TryGetValue("friends", out var f) && f is IEnumerable<object> current
            && current.Any(x => x != null && x.ToString() == found.Id))
            throw new FriendException("Already friends.");

        await AddToList(MyUid, "friends", found.Id);
        return ToInfo(found);
    }

    /// The logged-in player's friends with their top scores and online status.
    /// Called by FriendsDropdown.Refresh.
    public static async Task<List<PlayerInfo>> GetFriends()
    {
        var result = new List<PlayerInfo>();
        var me = await GetUser(MyUid);
        if (me == null || !me.TryGetValue("friends", out var f) || !(f is IEnumerable<object> ids)) return result;

        var tasks = ids.Where(x => x != null).Select(x => Users.Document(x.ToString()).GetSnapshotAsync()).ToList();
        var snaps = await Task.WhenAll(tasks);
        foreach (var s in snaps)
            if (s.Exists) result.Add(ToInfo(s));
        return result;
    }

    /// Rewrites every player's "leaderboard" field to their current rank (1 = best, 0 = no score yet).
    /// Only writes documents whose rank actually changed. Call after someone sets a new top score.
    /// Called by ProgressSaver.
    public static async Task RefreshRanks()
    {
        var snap = await Users.OrderByDescending("topScore").GetSnapshotAsync();
        var db = FirebaseFirestore.DefaultInstance;
        var batch = db.StartBatch();
        int pending = 0, rank = 0;

        foreach (var doc in snap.Documents)
        {
            rank++;
            long score = doc.TryGetValue("topScore", out long s) ? s : 0;
            long wanted = score > 0 ? rank : 0;
            long current = doc.TryGetValue("leaderboard", out long c) ? c : -1;
            if (current == wanted) continue;

            batch.Update(doc.Reference, new Dictionary<string, object> { { "leaderboard", wanted } });
            if (++pending == 400)   // a batch holds at most 500 writes
            {
                await batch.CommitAsync();
                batch = db.StartBatch();
                pending = 0;
            }
        }
        if (pending > 0) await batch.CommitAsync();
    }

    // ------------------------------------------------------------ online presence

    /// Marks the logged-in player as online right now (server time). Called every 60s by PresenceHeartbeat.
    public static Task UpdatePresence() =>
        Users.Document(MyUid).UpdateAsync("lastSeen", FieldValue.ServerTimestamp);

    // ------------------------------------------------------------ helpers

    /// Turns a user document into a PlayerInfo. "Online" means seen within OnlineWindowSeconds.
    static PlayerInfo ToInfo(DocumentSnapshot doc)
    {
        var info = new PlayerInfo { Uid = doc.Id, Username = "?" };
        if (doc.TryGetValue("username", out string name)) info.Username = name;
        if (doc.TryGetValue("topScore", out long score)) info.TopScore = score;
        if (doc.TryGetValue("lastSeen", out Timestamp seen))
            info.Online = (DateTime.UtcNow - seen.ToDateTime()).TotalSeconds < OnlineWindowSeconds;
        return info;
    }
}