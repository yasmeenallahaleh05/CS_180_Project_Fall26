using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shop scene: buy skins and power-ups with coins from PlayerData. Every purchase is saved to Firebase right away.
// On ShopManager and on each item button in the Shop scene; the buttons' On Click () call the public methods below.

// One skin button, set in the Inspector: which skin, its price, and the button images for normal / equipped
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

    // Show which skin is equipped as soon as the shop opens
    private void OnEnable()
    {
        RefreshSkinButtons();
    }

    // Add wrapper methods like this for each skin button so they appear in Button On Click ()
    public void EquipDefaultSkin() => BuyOrEquipSkin("default");
    public void BuyDorySkin() => BuyOrEquipSkin("dory");
    public void BuyBlobFishSkin() => BuyOrEquipSkin("blob_fish");

    // Owned skin: equip it for free. Not owned: buy and equip it if there are enough coins.
    // Called by the skin button wrappers above
    public void BuyOrEquipSkin(string skinId)
    {
        SkinButtonSlot slot = skinSlots.Find(s => s.skinId == skinId);
        if (slot == null)
        {
            Debug.LogWarning("No SkinButtonSlot found for skinId: [" + skinId + "] on " + gameObject.name +
                 ". Slots here: " + string.Join(", ", skinSlots.ConvertAll(s => "[" + s.skinId + "]")));
            return;
        }

        if (PlayerData.HasSkin(skinId))
        {
            PlayerData.EquipSkin(skinId);
            SaveProgress();
            Debug.Log("Equipped skin: " + skinId);
        }
        else if (PlayerData.TrySpendCoins(slot.price))
        {
            PlayerData.UnlockSkin(skinId);
            PlayerData.EquipSkin(skinId);
            SaveProgress();
            Debug.Log("Purchased and equipped skin: " + skinId);
        }
        else
        {
            Debug.Log("Not enough coins to buy skin: " + skinId);
        }

        RefreshSkinButtons();
    }

    // Shows the equipped image on the equipped skin's button and the normal image on the others
    public void RefreshSkinButtons()
    {
        foreach (SkinButtonSlot slot in skinSlots)
        {
            Image targetImage = slot.buttonImage != null
                ? slot.buttonImage
                : (slot.button != null ? slot.button.GetComponent<Image>() : null);

            if (targetImage == null) continue;

            bool isEquipped = PlayerData.EquippedSkinId == slot.skinId;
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

    // Power-up buttons: each one spends coins and adds 1 to PlayerData (prices are set in the Inspector)
    // BUY DOUBLE COIN POWER-UP
    public void BuyDoubleCoin()
    {
        if (PlayerData.TrySpendCoins(doubleCoinPrice))
        {
            PlayerData.DoubleCoinTokens++;
            SaveProgress();

            Debug.Log("Purchased Double Coin! Total tokens: " + PlayerData.DoubleCoinTokens);
        }
        else
        {
            Debug.Log("Not enough coins to buy Double Coin!");
        }
    }

    // BUY EXTRA LIFE
    public void BuyExtraLife()
    {
        if (PlayerData.TrySpendCoins(extraLifePrice))
        {
            PlayerData.ExtraLives++;
            SaveProgress();

            Debug.Log("Purchased Extra Life! Total extra lives: " + PlayerData.ExtraLives);
        }
        else
        {
            Debug.Log("Not enough coins to buy Extra Life!");
        }
    }

    // BUY SKIP A WORD
    public void BuySkipWord()
    {
        if (PlayerData.TrySpendCoins(skipWordPrice))
        {
            PlayerData.SkipWordTokens++;
            SaveProgress();

            Debug.Log("Purchased Skip Word token! Total skip tokens: " + PlayerData.SkipWordTokens);
        }
        else
        {
            Debug.Log("Not enough coins to buy Skip Word!");
        }
    }

    // Saves to Firebase in the background. Does nothing if not logged in.
    void SaveProgress()
    {
        _ = FirebaseService.SavePlayerData();
    }
}