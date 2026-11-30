using NUnit.Framework;

public class PlayerDataTests
{
    [SetUp]
    public void Setup()
    {
        PlayerData.Reset();
    }

    [Test]
    public void NegCoinsEqualsZero()
    {
        PlayerData.Coins = -10;
        Assert.AreEqual(0, PlayerData.Coins);
    }

    [Test]
    public void SpendingCoins_MinusBalance()
    {
        PlayerData.Coins = 100;
        bool result = PlayerData.TrySpendCoins(40);
        Assert.IsTrue(result);
        Assert.AreEqual(60, PlayerData.Coins);
    }

    [Test]
    public void SpendingCoins_InsufficientBalance()
    {
        PlayerData.Coins = 30;
        bool result = PlayerData.TrySpendCoins(50);
        Assert.IsFalse(result);
        Assert.IsFalse(PlayerData.TrySpendCoins(-10));
        Assert.AreEqual(30, PlayerData.Coins);
    }

    [Test]
    public void UnlockSkins()
    {
        //makes sure that the player starts and owns the default skin
        Assert.IsTrue(PlayerData.HasSkin("default"));
        Assert.IsTrue(PlayerData.HasSkin("")); //an empty id means the default skin

        //trying to equip a skin that the player doesn't own should fail
        Assert.IsFalse(PlayerData.EquipSkin("dory"));
        Assert.AreEqual("default", PlayerData.EquippedSkinId);

        //unlocking a skin should allow the player to equip it
        PlayerData.UnlockSkin("dory");
        Assert.IsTrue(PlayerData.HasSkin("dory"));
        Assert.IsTrue(PlayerData.EquipSkin("dory"));
        Assert.AreEqual("dory", PlayerData.EquippedSkinId);

        //reset means the player is back to default skin
        PlayerData.Reset();
        Assert.AreEqual("default", PlayerData.EquippedSkinId);
        Assert.IsFalse(PlayerData.HasSkin("dory"));
    }

}