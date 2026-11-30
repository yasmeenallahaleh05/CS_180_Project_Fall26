using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Tests Obstacle movement/cleanup and ObstacleSpawner timing
public class ObstacleTests
{
    readonly List<Object> created = new List<Object>();

    [SetUp]
    public void Setup()
    {
        PlayerData.Reset();
        Time.timeScale = 1f; // no GameManager here, so time runs normally
    }

    [TearDown]
    public void Teardown()
    {
        foreach (Object obj in created)
        {
            if (obj != null) Object.DestroyImmediate(obj);
        }
        created.Clear();

        // Obstacles spawned by the spawner (inactive clones of the template)
        foreach (Obstacle o in Object.FindObjectsByType<Obstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(o.gameObject);
        }

        PlayerData.Reset();
        Time.timeScale = 1f;
    }

    // Makes an inactive object, adds T, then activates it so Awake/OnEnable run
    T Create<T>(string name, Vector3 position) where T : Component
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        go.transform.position = position;
        T component = go.AddComponent<T>();
        created.Add(go);
        go.SetActive(true);
        return component;
    }

    void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }

    // Waits frame by frame until done() is true, or until 2 real seconds have passed
    IEnumerator WaitUntilOrTimeout(System.Func<bool> done)
    {
        float end = Time.realtimeSinceStartup + 2f;
        while (!done() && Time.realtimeSinceStartup < end)
        {
            yield return null;
        }
    }

    int SpawnedCount()
    {
        // Includes inactive objects; minus 1 for the template itself
        return Object.FindObjectsByType<Obstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length - 1;
    }

    // An obstacle moves left as time passes
    [UnityTest, Timeout(10000)]
    public IEnumerator Obstacle_MovesLeft()
    {
        Obstacle obstacle = Create<Obstacle>("Obstacle", Vector3.zero);
        float startX = obstacle.transform.position.x;

        yield return WaitUntilOrTimeout(() => obstacle.transform.position.x < startX);

        Assert.Less(obstacle.transform.position.x, startX);
    }

    // An obstacle removes itself once it goes past destroyX (-12)
    [UnityTest, Timeout(10000)]
    public IEnumerator Obstacle_DestroyedPastDestroyX()
    {
        Obstacle obstacle = Create<Obstacle>("Obstacle", new Vector3(-11.5f, 0f, 0f));
        SetField(obstacle, "speed", 20f); // crosses the line quickly

        yield return WaitUntilOrTimeout(() => obstacle == null);

        Assert.IsTrue(obstacle == null);
    }

    // The spawner makes nothing on the first frame, then one obstacle once the interval (1s) passes
    [UnityTest, Timeout(10000)]
    public IEnumerator Spawner_SpawnsAfterInterval()
    {
        // Inactive template acts as the prefab; its clones stay inactive so they don't move or destroy themselves
        GameObject template = new GameObject("ObstacleTemplate");
        template.SetActive(false);
        template.AddComponent<Obstacle>();
        created.Add(template);

        GameObject spawnerObj = new GameObject("Spawner");
        spawnerObj.SetActive(false);
        ObstacleSpawner spawner = spawnerObj.AddComponent<ObstacleSpawner>();
        SetField(spawner, "obstaclePrefab", template);
        SetField(spawner, "interval", 1f);
        created.Add(spawnerObj);
        spawnerObj.SetActive(true);

        yield return null; // one frame is at most 0.33s, well under the interval
        Assert.AreEqual(0, SpawnedCount());

        yield return WaitUntilOrTimeout(() => SpawnedCount() > 0);

        Assert.AreEqual(1, SpawnedCount());
    }
}
