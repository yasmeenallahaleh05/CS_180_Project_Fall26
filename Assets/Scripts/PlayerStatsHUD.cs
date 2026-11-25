using TMPro;
using UnityEngine;

public class PlayerStatsHUD : MonoBehaviour
{
    [Header("TextMeshPro Fields")]
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text doubleCoinTokensText;
    [SerializeField] private TMP_Text extraLivesText;
    [SerializeField] private TMP_Text skipWordTokensText;

    [Header("Optional Prefixes")]
    [SerializeField] private string coinsPrefix = "Coins: ";
    [SerializeField] private string doubleCoinPrefix = "2x Coins: ";
    [SerializeField] private string extraLivesPrefix = "Lives: ";
    [SerializeField] private string skipWordPrefix = "Skip: ";

    private void OnEnable()
    {
        RefreshDisplay();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.onCoinsChanged += HandleCoinsChanged;
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.onCoinsChanged -= HandleCoinsChanged;
        }
    }

    private void Update()
    {
        // Keeps token counts synced even if a power-up is used or bought without firing onCoinsChanged
        RefreshDisplay();
    }

    private void HandleCoinsChanged(int newCoins)
    {
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        if (GameManager.Instance == null) return;

        if (coinsText != null)
            coinsText.text = coinsPrefix + GameManager.Instance.Coins;

        if (doubleCoinTokensText != null)
            doubleCoinTokensText.text = doubleCoinPrefix + GameManager.Instance.doubleCoinTokens;

        if (extraLivesText != null)
            extraLivesText.text = extraLivesPrefix + GameManager.Instance.extraLives;

        if (skipWordTokensText != null)
            skipWordTokensText.text = skipWordPrefix + GameManager.Instance.skipWordTokens;
    }
}