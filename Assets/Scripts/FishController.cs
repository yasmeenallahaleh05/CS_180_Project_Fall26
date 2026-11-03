using UnityEngine;

// Flaps once for every correct letter the player types
[RequireComponent(typeof(Rigidbody2D))]
public class FishController : MonoBehaviour
{
    [SerializeField] float flapStrength = 2f;   // upward speed given by each correct letter
    [SerializeField] TypingInput typingInput;

    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        typingInput.onCorrectLetter += Flap;
    }

    void OnDisable()
    {
        typingInput.onCorrectLetter -= Flap;
    }

    // Called by TypingInput's onCorrectLetter event
    public void Flap()
    {
        rb.linearVelocity = new Vector2(0f, flapStrength);
    }

    // Floor and ceiling (normal colliders)
    void OnCollisionEnter2D(Collision2D collision)
    {
        Die();
    }

    // Obstacles (colliders with Is Trigger checked)
    void OnTriggerEnter2D(Collider2D other)
    {
        // Coins are triggers too, but they're good 
        if (other.GetComponent<Coin>() != null) return;

        Die();
    }

    void Die()
    {
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }
}