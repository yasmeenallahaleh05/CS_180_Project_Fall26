using System;
using System.Collections.Generic;

// The player's saved stuff (wallet, power-ups, skins). Static, so it survives scene changes
// without needing an object in any scene. FirebaseService loads/saves it for logged-in players.
public static class PlayerData
{
    // Fired whenever anything below changes, so HUDs can redraw
    public static event Action onChanged;

    static int coins, extraLives, doubleCoinTokens, skipWordTokens;
    static string equippedSkinId = "default";

    public static int Coins { get => coins; set { coins = Math.Max(0, value); Changed(); } }
    public static int ExtraLives { get => extraLives; set { extraLives = Math.Max(0, value); Changed(); } }
    public static int DoubleCoinTokens { get => doubleCoinTokens; set { doubleCoinTokens = Math.Max(0, value); Changed(); } }
    public static int SkipWordTokens { get => skipWordTokens; set { skipWordTokens = Math.Max(0, value); Changed(); } }

    public static string EquippedSkinId
    {
        get => equippedSkinId;
        set { equippedSkinId = string.IsNullOrEmpty(value) ? "default" : value; Changed(); }
    }

    // Use UnlockSkin to add to this so onChanged fires
    public static HashSet<string> UnlockedSkins { get; } = new HashSet<string>();

    // Takes the coins and returns true, or returns false and changes nothing
    public static bool TrySpendCoins(int amount)
    {
        if (amount < 0 || coins < amount) return false;
        Coins -= amount;
        return true;
    }

    // "default" (or no id) is always owned
    public static bool HasSkin(string skinId)
    {
        return string.IsNullOrEmpty(skinId) || skinId == "default" || UnlockedSkins.Contains(skinId);
    }

    public static void UnlockSkin(string skinId)
    {
        if (string.IsNullOrEmpty(skinId) || skinId == "default") return;
        if (UnlockedSkins.Add(skinId)) Changed();
    }

    // Only equips skins the player owns. Returns false if they don't
    public static bool EquipSkin(string skinId)
    {
        if (!HasSkin(skinId)) return false;
        EquippedSkinId = skinId;
        return true;
    }

    // Back to a fresh player (used on logout, and before loading a player's saved data)
    public static void Reset()
    {
        coins = extraLives = doubleCoinTokens = skipWordTokens = 0;
        equippedSkinId = "default";
        UnlockedSkins.Clear();
        Changed();
    }

    static void Changed() => onChanged?.Invoke();
}
