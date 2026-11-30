using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Tests FishController: flapping, what ends the run on contact, and skins
// The collision tests use real 2D physics, so they wait a few frames (capped, with a 10s timeout so they can't hang).
public class FishTests
{
    GameManager gm;
    FishController fish;
    Rigidbody2D rb;
    SpriteRenderer fishRenderer;
    Sprite defaultSprite, dorySprite;
    readonly List<Object> created = new List<Object>();

    [SetUp]
    public void Setup()
    {
        PlayerData.Reset();

        // GameManager so the fish has something to call GameOver/AddCoins on
        GameObject gmObj = new GameObject("GameManager");
        gmObj.SetActive(false);
        gm = gmObj.AddComponent<GameManager>();
        created.Add(gmObj);
        gmObj.SetActive(true);
        Time.timeScale = 1f; // GameManager.Awake just froze time (and physics), so unfreeze it after activating

        defaultSprite = MakeSprite("default");
        dorySprite = MakeSprite("dory");

        // Fish built inactive so its fields can be set before Awake/OnEnable
        GameObject fishObj = new GameObject("Fish");
        fishObj.SetActive(false);
        created.Add(fishObj);

        GameObject rendererObj = new GameObject("Renderer");
        rendererObj.transform.SetParent(fishObj.transform);
        fishRenderer = rendererObj.AddComponent<SpriteRenderer>();

        fishObj.AddComponent<CircleCollider2D>();
        fish = fishObj.AddComponent<FishController>(); // RequireComponent adds the Rigidbody2D
        rb = fishObj.GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f; // stay put so only the test's contacts happen

        typeof(FishController).GetField("skins", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(fish, new[]
        {
            new FishSkin { skinId = "default", sprite = defaultSprite },
            new FishSkin { skinId = "dory", sprite = dorySprite },
        });

        fishObj.SetActive(true);
    }

    [TearDown]
    public void Teardown()
    {
        foreach (Object obj in created)
        {
            if (obj != null) Object.DestroyImmediate(obj);
        }
        created.Clear();

        PlayerData.Reset(); // GameManager.OnDestroy may have banked coins
        Time.timeScale = 1f;
        typeof(GameManager).GetProperty("Instance").SetValue(null, null);
    }

    Sprite MakeSprite(string name)
    {
        Texture2D tex = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        sprite.name = name;
        created.Add(tex);
        created.Add(sprite);
        return sprite;
    }

    // A trigger collider sitting on top of the fish
    GameObject MakeTriggerAtFish(string name)
    {
        GameObject go = new GameObject(name);
        go.transform.position = fish.transform.position;
        go.AddComponent<BoxCollider2D>().isTrigger = true;
        created.Add(go);
        return go;
    }

    // Waits up to maxFrames frames, stopping early once done() is true.
    // Waits on frames, not physics steps: GameOver sets timeScale = 0, and a physics wait would then never finish.
    const int maxFrames = 60;

    IEnumerator WaitFramesUntil(System.Func<bool> done)
    {
        for (int i = 0; i < maxFrames && !done(); i++)
        {
            yield return null;
        }
    }

    // Flap sets the fish moving straight up at flapStrength (2)
    [Test]
    public void Flap_SetsUpwardVelocity()
    {
        fish.Flap();

        Assert.AreEqual(new Vector2(0f, 2f), rb.linearVelocity);
    }

    // Touching a coin collects it and doesn't end the run
    [UnityTest, Timeout(10000)]
    public IEnumerator TouchingCoin_DoesNotEndRun()
    {
        GameObject coin = MakeTriggerAtFish("Coin");
        coin.AddComponent<Coin>();

        yield return WaitFramesUntil(() => coin == null || gm.IsGameOver); // collected (and destroyed), or the run wrongly ended

        Assert.IsFalse(gm.IsGameOver);
        Assert.AreEqual(1, gm.Coins);
        Assert.IsTrue(coin == null); // the coin destroyed itself
    }

    // Touching an obstacle (any non-coin trigger) calls GameOver
    [UnityTest, Timeout(10000)]
    public IEnumerator TouchingObstacle_CallsGameOver()
    {
        MakeTriggerAtFish("Obstacle");

        yield return WaitFramesUntil(() => gm.IsGameOver);

        Assert.IsTrue(gm.IsGameOver);
    }

    // ApplySkin switches to the matching sprite and ignores unknown ids
    [Test]
    public void ApplySkin_SwitchesSprite()
    {
        fish.ApplySkin("dory");
        Assert.AreEqual(dorySprite, fishRenderer.sprite);

        fish.ApplySkin("not-a-skin");
        Assert.AreEqual(dorySprite, fishRenderer.sprite);
    }
}
