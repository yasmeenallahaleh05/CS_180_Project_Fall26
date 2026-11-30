using UnityEngine;

public class Obstacle : MonoBehaviour
{
    [SerializeField] float speed = 2f;      // starting speed; gets faster with difficulty
    [SerializeField] float destroyX = -12f; // x position where it is off screen and removed
    [SerializeField] GameObject gapCoin;
    [SerializeField, Range(0f, 1f)] float gapCoinChance = 0.3f;

    public float Speed => speed;

    void Start()
    {
        if (gapCoin != null && Random.value > gapCoinChance)
        {
            Destroy(gapCoin);
        }
    }

    void Update()
    {
        float multiplier = GameManager.Instance != null ? GameManager.Instance.SpeedMultiplier : 1f;
        transform.Translate(Vector3.left * speed * multiplier * Time.deltaTime);

        if (transform.position.x < destroyX)
        {
            Destroy(gameObject);
        }
    }
}