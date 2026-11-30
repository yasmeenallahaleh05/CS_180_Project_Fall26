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

    private GameManager gameManager;   // only in the Game scene, for this run's coins

    private void OnEnable()
    {
        // PlayerData fires this on every buy, use, or load, so no GameManager is needed
        PlayerData.onChanged += RefreshDisplay;
        HookGameManager();
        RefreshDisplay();
    }

    private void Start()
    {
        // GameManager.Instance may not be set yet in OnEnable, depending on script order
        HookGameManager();
        RefreshDisplay();
    }

    private void OnDisable()
    {
        PlayerData.onChanged -= RefreshDisplay;
        if (gameManager != null) gameManager.onCoinsChanged -= HandleCoinsChanged;
        gameManager = null;
    }

    private void HookGameManager()
    {
        if (gameManager != null || GameManager.Instance == null) return;
        gameManager = GameManager.Instance;
        gameManager.onCoinsChanged += HandleCoinsChanged;
    }

    private void HandleCoinsChanged(int runCoins)
    {
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        // Saved coins plus this run's coins that GameManager hasn't banked yet (0 once banked, so nothing counts twice)
        int unbanked = gameManager != null ? gameManager.UnbankedCoins : 0;

        if (coinsText != null)
            coinsText.text = coinsPrefix + (PlayerData.Coins + unbanked);

        if (doubleCoinTokensText != null)
            doubleCoinTokensText.text = doubleCoinPrefix + PlayerData.DoubleCoinTokens;

        if (extraLivesText != null)
            extraLivesText.text = extraLivesPrefix + PlayerData.ExtraLives;

        if (skipWordTokensText != null)
            skipWordTokensText.text = skipWordPrefix + PlayerData.SkipWordTokens;
    }
}