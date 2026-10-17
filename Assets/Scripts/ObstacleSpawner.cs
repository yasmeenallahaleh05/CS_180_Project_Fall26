using UnityEngine;


public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] GameObject obstaclePrefab;
    [SerializeField] float interval = 4f;    // seconds between obstacles
    [SerializeField] float gapYRange = 2f;   // how far up or down the gap can shift

    float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < interval) return;

        timer = 0f;
        Vector3 position = transform.position + Vector3.up * Random.Range(-gapYRange, gapYRange);
        Instantiate(obstaclePrefab, position, Quaternion.identity);
    }
}