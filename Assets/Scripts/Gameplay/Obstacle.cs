using UnityEngine;

// Moves a pillar pair to the left and deletes it once it's off screen. On the Obstacle prefab.
// Coins reuse this script too (it's also on the Coin prefab), so they scroll at exactly the same speed as the pillars
public class Obstacle : MonoBehaviour
{
    [SerializeField] float speed = 2f;      // starting speed; gets faster with difficulty
    [SerializeField] float destroyX = -12f; // x position where it is off screen and removed
    [SerializeField] GameObject gapCoin;
    [SerializeField, Range(0f, 1f)] float gapCoinChance = 0.3f;

    public float Speed => speed;

    // Each obstacle has a coin in its gap; keep it only gapCoinChance of the time
    void Start()
    {
        if (gapCoin != null && Random.value > gapCoinChance)
        {
            Destroy(gapCoin);
        }
    }

    // Speed is multiplied by GameManager.SpeedMultiplier, so obstacles get faster as the score goes up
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