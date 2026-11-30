using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Tests SharkController's chase: starting it and it ending on its own
public class SharkTests
{
    SharkController shark;
    readonly List<Object> created = new List<Object>();

    [SetUp]
    public void Setup()
    {
        PlayerData.Reset();
        Time.timeScale = 1f; // no GameManager here; WaitForSeconds needs time running

        GameObject go = new GameObject("Shark");
        go.SetActive(false);
        shark = go.AddComponent<SharkController>();
        typeof(SharkController).GetField("chaseDuration", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shark, 0.2f);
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

    // TriggerChase makes the shark close in straight away
    [Test]
    public void TriggerChase_SetsChasingClose()
    {
        shark.TriggerChase(1);

        Assert.IsTrue(shark.IsChasingClose);
    }

    // The chase ends by itself after chaseDuration (0.2s here)
    [UnityTest, Timeout(10000)]
    public IEnumerator Chase_EndsAfterChaseDuration()
    {
        shark.TriggerChase(1);
        Assert.IsTrue(shark.IsChasingClose);

        // Wait until the chase ends, or 2 real seconds
        float end = Time.realtimeSinceStartup + 2f;
        while (shark.IsChasingClose && Time.realtimeSinceStartup < end)
        {
            yield return null;
        }

        Assert.IsFalse(shark.IsChasingClose);
    }
}
