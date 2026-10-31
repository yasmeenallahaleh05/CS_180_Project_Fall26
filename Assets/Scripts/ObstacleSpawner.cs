using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] GameObject obstaclePrefab;
    [SerializeField] float interval = 4f;    // starting seconds between obstacles. gets shorter with difficulty
    [SerializeField] float gapYRange = 1f;   // how far up or down the gap can shift

    float timer;

    void Update()
    {
        float multiplier = GameManager.Instance != null ? GameManager.Instance.SpeedMultiplier : 1f;

        timer += Time.deltaTime;
        if (timer < interval / multiplier) return;

        timer = 0f;
        Vector3 position = transform.position + Vector3.up * Random.Range(-gapYRange, gapYRange);
        Instantiate(obstaclePrefab, position, Quaternion.identity);
    }
}