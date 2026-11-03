using UnityEngine;

// When the fish touches it, it adds coins to the GameManager and disappears
public class Coin : MonoBehaviour
{
    [SerializeField] int value = 1; 

    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("Coin touched by " + other.gameObject.name);
        // Only the fish can collect coins
        if (other.GetComponent<FishController>() == null) return;

        if (GameManager.Instance != null) GameManager.Instance.AddCoins(value);
        Destroy(gameObject);
    }
}