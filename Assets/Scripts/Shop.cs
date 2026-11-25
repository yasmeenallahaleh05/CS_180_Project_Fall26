using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SkinButtonSlot
{
    public string skinId;
    public int price = 50;
    public Button button;
    public Image buttonImage;       // Optional: auto-filled from button if left blank
    public Sprite defaultSprite;     // Normal button image
    public Sprite equippedSprite;    // Selected / checkmark image when equipped
}

public class Shop : MonoBehaviour
{
    [Header("Item Prices")]
    [SerializeField] int doubleCoinPrice = 20;
    [SerializeField] int extraLifePrice = 50;
    [SerializeField] int skipWordPrice = 10;

    [Header("Skin Buttons")]
    [SerializeField] private List<SkinButtonSlot> skinSlots = new List<SkinButtonSlot>();

    private void OnEnable()
    {
        RefreshSkinButtons();
    }

    // Add wrapper methods like this for each skin button so they appear in Button On Click ()
    public void EquipDefaultSkin() => BuyOrEquipSkin("default");
    public void BuyDorySkin() => BuyOrEquipSkin("dory");
    public void BuyBlobFishSkin() => BuyOrEquipSkin("blob_fish");

    public void BuyOrEquipSkin(string skinId)
    {
        if (GameManager.Instance == null) return;

        SkinButtonSlot slot = skinSlots.Find(s => s.skinId == skinId);
        if (slot == null)
        {
            Debug.LogWarning("No SkinButtonSlot found for skinId: " + skinId);
            return;
        }

        if (GameManager.Instance.HasSkin(skinId))
        {
            GameManager.Instance.EquipSkin(skinId);
            Debug.Log("Equipped skin: " + skinId);
        }
        else if (GameManager.Instance.Coins >= slot.price)
        {
            GameManager.Instance.AddCoins(-slot.price);
            GameManager.Instance.UnlockAndEquipSkin(skinId);
            Debug.Log("Purchased and equipped skin: " + skinId);
        }
        else
        {
            Debug.Log("Not enough coins to buy skin: " + skinId);
        }

        RefreshSkinButtons();
    }

    public void RefreshSkinButtons()
    {
        if (GameManager.Instance == null) return;

        foreach (SkinButtonSlot slot in skinSlots)
        {
            Image targetImage = slot.buttonImage != null
                ? slot.buttonImage
                : (slot.button != null ? slot.button.GetComponent<Image>() : null);

            if (targetImage == null) continue;

            bool isEquipped = GameManager.Instance.equippedSkinId == slot.skinId;
            if (isEquipped && slot.equippedSprite != null)
            {
                targetImage.sprite = slot.equippedSprite;
            }
            else if (slot.defaultSprite != null)
            {
                targetImage.sprite = slot.defaultSprite;
            }
        }
    }

    // BUY DOUBLE COIN POWER-UP
    public void BuyDoubleCoin()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.Coins >= doubleCoinPrice)
        {
            GameManager.Instance.AddCoins(-doubleCoinPrice);
            GameManager.Instance.doubleCoinTokens++;

            Debug.Log("Purchased Double Coin! Total tokens: " + GameManager.Instance.doubleCoinTokens);
        }
        else
        {
            Debug.Log("Not enough coins to buy Double Coin!");
        }
    }

    // BUY EXTRA LIFE
    public void BuyExtraLife()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.Coins >= extraLifePrice)
        {
            GameManager.Instance.AddCoins(-extraLifePrice);
            GameManager.Instance.extraLives++;

            Debug.Log("Purchased Extra Life! Total extra lives: " + GameManager.Instance.extraLives);
        }
        else
        {
            Debug.Log("Not enough coins to buy Extra Life!");
        }
    }

    // BUY SKIP A WORD
    public void BuySkipWord()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.Coins >= skipWordPrice)
        {
            GameManager.Instance.AddCoins(-skipWordPrice);
            GameManager.Instance.skipWordTokens++;

            Debug.Log("Purchased Skip Word token! Total skip tokens: " + GameManager.Instance.skipWordTokens);
        }
        else
        {
            Debug.Log("Not enough coins to buy Skip Word!");
        }
    }
}