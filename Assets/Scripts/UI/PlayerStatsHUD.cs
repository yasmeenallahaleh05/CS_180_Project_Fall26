using TMPro;
using UnityEngine;

// Shows coins and power-up counts. On the Canvas in the Game and Shop scenes.
// Reads PlayerData, so it works in any scene; in the Game scene it also adds this run's coins that aren't banked yet,
// shows the hotkey for each item, and counts down the 2x coins timer.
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

    [Header("Key Hints")]
    [SerializeField] private bool showKeyHints = true;           // untick on the Shop copy if you don't want them there
    [SerializeField] private string doubleCoinKey = "[Ctrl] ";
    [SerializeField] private string skipWordKey = "[Tab] ";

    private GameManager gameManager;   // only in the Game scene, for this run's coins and the 2x timer
    private int lastTimerSecond = -1;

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

    // While 2x coins is running, redraw once per second so the countdown ticks
    private void Update()
    {
        if (gameManager == null) return;

        int sec = gameManager.isDoubleCoinsActive ? Mathf.CeilToInt(gameManager.DoubleCoinsTimeLeft) : -1;
        if (sec != lastTimerSecond)
        {
            lastTimerSecond = sec;
            RefreshDisplay();
        }
    }

    // In the Game scene, also listen for coins picked up during the run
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

    // Called whenever PlayerData or this run's coins change
    public void RefreshDisplay()
    {
        // Saved coins plus this run's coins that GameManager hasn't banked yet (0 once banked, so nothing counts twice)
        int unbanked = gameManager != null ? gameManager.UnbankedCoins : 0;

        // " (14s)" while 2x coins is running, nothing otherwise (and nothing in the Shop)
        string timer = "";
        if (gameManager != null && gameManager.isDoubleCoinsActive)
            timer = " (" + Mathf.CeilToInt(gameManager.DoubleCoinsTimeLeft) + "s)";

        if (coinsText != null)
            coinsText.text = coinsPrefix + (PlayerData.Coins + unbanked);

        if (doubleCoinTokensText != null)
            doubleCoinTokensText.text = (showKeyHints ? doubleCoinKey : "") + doubleCoinPrefix + PlayerData.DoubleCoinTokens + timer;

        if (extraLivesText != null)
            extraLivesText.text = extraLivesPrefix + PlayerData.ExtraLives;

        if (skipWordTokensText != null)
            skipWordTokensText.text = (showKeyHints ? skipWordKey : "") + skipWordPrefix + PlayerData.SkipWordTokens;
    }
}
