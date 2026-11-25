using System;
using UnityEngine;

[Serializable]
public struct FishSkin
{
    public string skinId;
    public Sprite sprite;
}

// Flaps once for every correct letter the player types
[RequireComponent(typeof(Rigidbody2D))]
public class FishController : MonoBehaviour
{
    [SerializeField] float flapStrength = 2f;   // upward speed given by each correct letter
    [SerializeField] TypingInput typingInput;

    [Header("Skins")]
    [SerializeField] private SpriteRenderer fishRenderer;
    [SerializeField] private FishSkin[] skins;

    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (fishRenderer == null)
        {
            fishRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            ApplySkin(GameManager.Instance.equippedSkinId);
        }
    }

    void OnEnable()
    {
        if (typingInput != null)
        {
            typingInput.onCorrectLetter += Flap;
        }
    }

    void OnDisable()
    {
        if (typingInput != null)
        {
            typingInput.onCorrectLetter -= Flap;
        }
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

    public void ApplySkin(string skinId)
    {
        if (fishRenderer == null)
            fishRenderer = GetComponentInChildren<SpriteRenderer>();

        if (fishRenderer == null) return;

        foreach (FishSkin skin in skins)
        {
            if (skin.skinId == skinId && skin.sprite != null)
            {
                fishRenderer.sprite = skin.sprite;
                return;
            }
        }
    }
}