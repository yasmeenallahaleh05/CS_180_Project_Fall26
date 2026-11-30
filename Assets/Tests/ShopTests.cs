using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Tests Shop purchases: skins (buy vs equip) and power-ups
public class ShopTests
{
    Shop shop;
    readonly List<Object> created = new List<Object>();

    [SetUp]
    public void Setup()
    {
        // Purchases call FirebaseService.SavePlayerData(), which saves for whoever is signed in, and Firebase
        // stays signed in between editor sessions. Signing out means these tests never save over a real account.
        FirebaseService.Logout();
        PlayerData.Reset();

        GameObject go = new GameObject("Shop");
        go.SetActive(false);
        shop = go.AddComponent<Shop>();
        typeof(Shop).GetField("skinSlots", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shop,
            new List<SkinButtonSlot> { new SkinButtonSlot { skinId = "dory", price = 50 } });
        created.Add(go);
        go.SetActive(true);
    }

    [TearDown]
    public void Teardown()
    {
        foreach (Object obj in created)
        {
            if (obj != null) Object.DestroyImmediate(obj);
        }
        created.Clear();

        PlayerData.Reset();
        Time.timeScale = 1f;
    }

    // With enough coins, buying a skin unlocks it, equips it and takes the price
    [Test]
    public void BuySkin_EnoughCoins_UnlocksAndEquips()
    {
        PlayerData.Coins = 50;

        shop.BuyOrEquipSkin("dory");

        Assert.IsTrue(PlayerData.HasSkin("dory"));
        Assert.AreEqual("dory", PlayerData.EquippedSkinId);
        Assert.AreEqual(0, PlayerData.Coins);
    }

    // With too few coins, nothing is bought or equipped and no coins are taken
    [Test]
    public void BuySkin_TooFewCoins_DoesNothing()
    {
        PlayerData.Coins = 49;

        shop.BuyOrEquipSkin("dory");

        Assert.IsFalse(PlayerData.HasSkin("dory"));
        Assert.AreEqual("default", PlayerData.EquippedSkinId);
        Assert.AreEqual(49, PlayerData.Coins);
    }

    // A skin the player already owns is equipped for free
    [Test]
    public void OwnedSkin_EquipsWithoutCharging()
    {
        PlayerData.UnlockSkin("dory");
        PlayerData.Coins = 100;

        shop.BuyOrEquipSkin("dory");

        Assert.AreEqual("dory", PlayerData.EquippedSkinId);
        Assert.AreEqual(100, PlayerData.Coins);
    }

    // Buying double coins adds one token and costs 20
    [Test]
    public void BuyDoubleCoin_AddsOneToken()
    {
        PlayerData.Coins = 100;

        shop.BuyDoubleCoin();

        Assert.AreEqual(1, PlayerData.DoubleCoinTokens);
        Assert.AreEqual(80, PlayerData.Coins);
    }

    // Buying an extra life adds one life and costs 50
    [Test]
    public void BuyExtraLife_AddsOneLife()
    {
        PlayerData.Coins = 100;

        shop.BuyExtraLife();

        Assert.AreEqual(1, PlayerData.ExtraLives);
        Assert.AreEqual(50, PlayerData.Coins);
    }

    // Buying skip word adds one token and costs 10
    [Test]
    public void BuySkipWord_AddsOneToken()
    {
        PlayerData.Coins = 100;

        shop.BuySkipWord();

        Assert.AreEqual(1, PlayerData.SkipWordTokens);
        Assert.AreEqual(90, PlayerData.Coins);
    }
}
