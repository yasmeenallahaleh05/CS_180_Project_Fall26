using UnityEngine;

// Spawns obstacles off the right side of the screen on a timer, plus coin patterns between them.
// On the ObstacleSpawner object in the Game scene.
public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] GameObject obstaclePrefab;
    [SerializeField] float interval = 4f;    // starting seconds between obstacles. gets shorter with difficulty
    [SerializeField] float gapYRange = 3f;   // how far up or down the gap can shift

    [Header("Coins between obstacles")]
    [SerializeField] GameObject coinPrefab;        // leave empty for no coins between obstacles
    [SerializeField] float edgeMargin = 1.5f;      // keep coins this far from the pillars
    [SerializeField] float coinYRange = 3f;        // height range for single coins and lines

    [Header("Pattern chances (bigger number = more often)")]
    [SerializeField] float noCoinsWeight = 4f;
    [SerializeField] float singleWeight = 3f;
    [SerializeField] float lineWeight = 2f;
    [SerializeField] float arcWeight = 2f;

    [Header("Pattern sizes")]
    [SerializeField] int lineCoins = 5;
    [SerializeField] int arcCoins = 6;

    float timer;
    float nextGapY;   // where the next obstacle's gap will be, decided one obstacle early
    float spacing;    // distance between two obstacles

    // spacing = how far an obstacle travels in one interval, so coin patterns fit between two obstacles
    void Start()
    {
        nextGapY = Random.Range(-gapYRange, gapYRange);

        Obstacle obstacle = obstaclePrefab.GetComponent<Obstacle>();
        spacing = obstacle != null ? obstacle.Speed * interval : 8f;
    }

    // Spawns every interval / SpeedMultiplier seconds. Obstacles also move SpeedMultiplier times faster,
    // so the distance between pillars stays the same while the game speeds up
    void Update()
    {
        float multiplier = GameManager.Instance != null ? GameManager.Instance.SpeedMultiplier : 1f;

        timer += Time.deltaTime;
        if (timer < interval / multiplier) return;
        timer = 0f;

        // This obstacle uses the gap we picked last. so pick the one after it now
        float gapY = nextGapY;
        nextGapY = Random.Range(-gapYRange, gapYRange);

        Instantiate(obstaclePrefab, transform.position + Vector3.up * gapY, Quaternion.identity);
        SpawnCoinPattern(gapY, nextGapY);
    }

    // Places coins to the right of the obstacle that just spawned, before the next one
    void SpawnCoinPattern(float fromGapY, float toGapY)
    {
        if (coinPrefab == null) return;

        float startX = edgeMargin;            // just after this obstacle
        float endX = spacing - edgeMargin;    // just before the next one

        // Pick a pattern using the weights.
        float total = noCoinsWeight + singleWeight + lineWeight + arcWeight;
        float roll = Random.Range(0f, total);

        if (roll < noCoinsWeight)
        {
            return; // no coins this time
        }
        roll -= noCoinsWeight;

        if (roll < singleWeight)
        {
            // One coin halfway between, at a random height.
            SpawnCoin(spacing / 2f, Random.Range(-coinYRange, coinYRange));
            return;
        }
        roll -= singleWeight;

        if (roll < lineWeight)
        {
            // A flat line of coins at a random height.
            float y = Random.Range(-coinYRange, coinYRange);
            for (int i = 0; i < lineCoins; i++)
            {
                float t = i / (float)(lineCoins - 1);   // 0 at the first coin, 1 at the last
                SpawnCoin(Mathf.Lerp(startX, endX, t), y);
            }
            return;
        }

        // An arc: curves smoothly from this gap's height to the next gap's height
        for (int i = 0; i < arcCoins; i++)
        {
            float t = i / (float)(arcCoins - 1);
            float x = Mathf.Lerp(startX, endX, t);
            float y = Mathf.Lerp(fromGapY, toGapY, Mathf.SmoothStep(0f, 1f, t));
            SpawnCoin(x, y);
        }
    }

    // x is measured to the right of the spawner, y up from the spawner
    void SpawnCoin(float x, float y)
    {
        Vector3 position = transform.position + new Vector3(x, y, 0f);
        Instantiate(coinPrefab, position, Quaternion.identity);
    }
}