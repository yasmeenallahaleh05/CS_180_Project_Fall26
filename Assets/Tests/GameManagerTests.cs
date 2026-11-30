using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Tests GameManager's run rules: game over, coins, difficulty, levels and power-up tokens
// Objects are created inactive so private fields can be set (by reflection) before Awake/OnEnable run.
// Run all tests in Unity: Window > General > Test Runner > PlayMode > Run All.
public class GameManagerTests
{
    GameManager gm;
    readonly List<Object> created = new List<Object>();

    [SetUp]
    public void Setup()
    {
        PlayerData.Reset();
        gm = Create<GameManager>("GameManager"); // Awake sets Instance and timeScale = 0
    }

    [TearDown]
    public void Teardown()
    {
        foreach (Object obj in created)
        {
            if (obj != null) Object.DestroyImmediate(obj); // GameManager.OnDestroy banks coins into PlayerData...
        }
        created.Clear();

        PlayerData.Reset(); // ...so reset the static data afterwards
        Time.timeScale = 1f;
        typeof(GameManager).GetProperty("Instance").SetValue(null, null);
    }

    // Makes an inactive object, adds T, then activates it so Awake/OnEnable run
    T Create<T>(string name) where T : Component
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        T component = go.AddComponent<T>();
        created.Add(go);
        go.SetActive(true);
        return component;
    }

    // A WordManager with a single known passage, already on its first word
    WordManager CreateWordManager()
    {
        GameObject go = new GameObject("WordManager");
        go.SetActive(false);
        WordManager wm = go.AddComponent<WordManager>();
        typeof(WordManager).GetField("passagesFile", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(wm, new TextAsset("alpha beta gamma"));
        created.Add(go);
        go.SetActive(true);
        wm.NextWord(); // Start() doesn't run inside a [Test], so load the first word by hand
        return wm;
    }

    void CallHandleMistake()
    {
        typeof(GameManager).GetMethod("HandleMistake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(gm, null);
    }

    // onGameOver only fires once, even if GameOver is called again
    [Test]
    public void GameOver_FiresOnlyOnce()
    {
        int count = 0;
        gm.onGameOver += () => count++;

        gm.GameOver();
        gm.GameOver();

        Assert.AreEqual(1, count);
    }

    // Coins can't be collected after the run is over
    [Test]
    public void AddCoins_IgnoredAfterGameOver()
    {
        gm.GameOver();
        gm.AddCoins(5);

        Assert.AreEqual(0, gm.Coins);
    }

    // A mistake while the shark is already chasing ends the run
    [Test]
    public void MistakeWhileSharkChasing_EndsRun()
    {
        SharkController shark = Create<SharkController>("Shark");
        typeof(GameManager).GetField("sharkController", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(gm, shark);
        typeof(GameManager).GetProperty("HasStarted").SetValue(gm, true);

        CallHandleMistake(); // first mistake: shark starts chasing, run continues
        Assert.IsTrue(shark.IsChasingClose);
        Assert.IsFalse(gm.IsGameOver);

        CallHandleMistake(); // second mistake while chasing: game over
        Assert.IsTrue(gm.IsGameOver);
    }

    // SpeedMultiplier never goes above the max (2.5)
    [Test]
    public void SpeedMultiplier_CapsAtMax()
    {
        gm.AddCoins(1000); // 5000 points, far past the cap

        Assert.AreEqual(2.5f, gm.SpeedMultiplier);
    }

    // onLevelChanged fires with the new level when the speed crosses a level step
    [Test]
    public void LevelUp_FiresOnLevelChanged()
    {
        List<int> levels = new List<int>();
        gm.onLevelChanged += level => levels.Add(level);

        gm.AddCoins(10); // 50 points -> speed 1.25 -> level 2

        CollectionAssert.AreEqual(new[] { 2 }, levels);
        Assert.AreEqual(2, gm.Level);
    }

    // When the run truly ends, its coins move into the wallet and nothing is left unbanked
    [Test]
    public void TrueGameOver_BanksCoins()
    {
        gm.AddCoins(3);
        Assert.AreEqual(3, gm.UnbankedCoins);

        gm.GameOver(); // no extra lives, so this is the true game over

        Assert.AreEqual(0, gm.UnbankedCoins);
        Assert.AreEqual(3, PlayerData.Coins);
    }

    // Double coins does nothing without a token
    [Test]
    public void DoubleCoins_NoToken_DoesNothing()
    {
        gm.ActivateDoubleCoins();
        gm.AddCoins(1);

        Assert.IsFalse(gm.isDoubleCoinsActive);
        Assert.AreEqual(1, gm.Coins);
        Assert.AreEqual(0, PlayerData.DoubleCoinTokens);
    }

    // Double coins with a token uses it and doubles coins
    [Test]
    public void DoubleCoins_WithToken_DoublesCoins()
    {
        PlayerData.DoubleCoinTokens = 1;

        gm.ActivateDoubleCoins();
        gm.AddCoins(1);

        Assert.IsTrue(gm.isDoubleCoinsActive);
        Assert.AreEqual(2, gm.Coins);
        Assert.AreEqual(0, PlayerData.DoubleCoinTokens);
    }

    // Skip word does nothing without a token
    [Test]
    public void SkipWord_NoToken_DoesNothing()
    {
        WordManager wm = CreateWordManager();
        string before = wm.CurrentWord;

        gm.UseSkipWord();

        Assert.AreEqual(before, wm.CurrentWord);
        Assert.AreEqual(0, PlayerData.SkipWordTokens);
    }

    // Skip word with a token uses it and moves to the next word
    [Test]
    public void SkipWord_WithToken_SkipsWord()
    {
        WordManager wm = CreateWordManager();
        string next = wm.PeekWord(1);
        PlayerData.SkipWordTokens = 1;

        gm.UseSkipWord();

        Assert.AreEqual(next, wm.CurrentWord);
        Assert.AreEqual(0, PlayerData.SkipWordTokens);
    }
}
