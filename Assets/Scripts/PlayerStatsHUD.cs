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

        // PlayerData fires this on every buy, use, or load, so no GameManager is needed
        PlayerData.onChanged += RefreshDisplay;
    }

    private void OnDisable()
    {
        PlayerData.onChanged -= RefreshDisplay;
    }

    public void RefreshDisplay()
    {
        if (coinsText != null)
            coinsText.text = coinsPrefix + PlayerData.Coins;

        if (doubleCoinTokensText != null)
            doubleCoinTokensText.text = doubleCoinPrefix + PlayerData.DoubleCoinTokens;

        if (extraLivesText != null)
            extraLivesText.text = extraLivesPrefix + PlayerData.ExtraLives;

        if (skipWordTokensText != null)
            skipWordTokensText.text = skipWordPrefix + PlayerData.SkipWordTokens;
    }
}