using UnityEngine;

public class Shop : MonoBehaviour
{
    [Header("Item Prices")]
    [SerializeField] int doubleCoinPrice = 20;
    [SerializeField] int extraLifePrice = 50;
    [SerializeField] int skipWordPrice = 10;

    [Header("UI")]
    [SerializeField] ShopUI shopUI;

    // BUY DOUBLE COIN POWER-UP
    public void BuyDoubleCoin()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.Coins >= doubleCoinPrice)
        {
            GameManager.Instance.AddCoins(-doubleCoinPrice);
            GameManager.Instance.doubleCoinTokens++;
            shopUI?.RefreshUI();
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
            shopUI?.RefreshUI();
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
            shopUI?.RefreshUI();
            Debug.Log("Purchased Skip Word token! Total skip tokens: " + GameManager.Instance.skipWordTokens);
        }
        else
        {
            Debug.Log("Not enough coins to buy Skip Word!");
        }
    }
}