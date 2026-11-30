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
    [SerializeField] float skipBoostStrength = 5f;   // upward speed from using a Skip Word token (about 2.5x a flap)
    [SerializeField] TypingInput typingInput;
    [SerializeField] float reviveY = 0f;   // height after an extra life: the middle of the screen (camera center, halfway between floor and ceiling)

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
        ApplySkin(PlayerData.EquippedSkinId);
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

    // Called by GameManager.UseSkipWord when a skip token is used: one big flap
    public void SkipBoost()
    {
        rb.linearVelocity = new Vector2(0f, skipBoostStrength);
    }

    // Called by GameManager.TryUseExtraLife: back to the middle height, not moving
    public void ResetForRevive()
    {
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, reviveY, p.z);
        rb.position = new Vector2(p.x, reviveY);
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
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