using UnityEngine;

// When the fish touches it, it adds coins to the GameManager and disappears
// On the Coin prefab. The prefab also has the Obstacle script, which is how coins scroll left at the same speed as the pillars
public class Coin : MonoBehaviour
{
    [SerializeField] int value = 1; 

    // Called by Unity's physics when something touches the coin (its collider is a trigger)
    void OnTriggerEnter2D(Collider2D other)
    {
        // Only the fish can collect coins
        if (other.GetComponent<FishController>() == null) return;

        if (GameManager.Instance != null) GameManager.Instance.AddCoins(value);
        Destroy(gameObject);
    }
}