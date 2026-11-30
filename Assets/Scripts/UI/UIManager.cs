using TMPro;
using UnityEngine;
// Game scene UI: the word being typed (colored by progress), upcoming words, score, level, SPEED UP! and the game over panel.
// On the UIManager object. Everything here reacts to events from WordManager, TypingInput and GameManager.
public class UIManager : MonoBehaviour
{
    [Header("Connections")]
    [SerializeField] WordManager wordManager;   
    [SerializeField] TypingInput typingInput;   
    [SerializeField] GameManager gameManager;   

    [Header("Words")]
    [SerializeField] TMP_Text wordText;         // big text near the bottom
    [SerializeField] TMP_Text upcomingText;     // smaller text underneath
    [SerializeField] int upcomingCount = 5;     // how many next words to show

    [Header("Letter colors")]
    [SerializeField] Color typedColor = new Color(0.55f, 0.55f, 0.55f); // letters already typed
    [SerializeField] Color currentColor = new Color(0.2f, 0.9f, 0.35f); // the letter you're on
    [SerializeField] Color mistakeColor = new Color(1f, 0.25f, 0.25f);  // flash on a wrong letter
    [SerializeField] float flashTime = 0.15f;                           // seconds the red lasts

        [Header("Score and game over")]
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] GameObject gameOverPanel;  // hidden until the game ends
    [SerializeField] TMP_Text finalScoreText;   // text on the game over panel
    [SerializeField] GameObject extraLifeButton;



    [Header("Power-Ups")]
    [SerializeField] TMP_Text doubleCoinText;
    [SerializeField] TMP_Text extraLivesText;
    [SerializeField] TMP_Text skipWordText;

    [Header("Difficulty")]
    [SerializeField] TMP_Text levelText;        // small text, e.g. "Level 3  -  Speed 1.5x"
    [SerializeField] TMP_Text speedUpText;      // big "SPEED UP!" in the middle, hidden until a level up
    [SerializeField] float speedUpShowTime = 1f;

    string currentWord = "";
    float speedUpUntil;  // unscaled time when the SPEED UP! message hides
    float redUntil;      // the time when the red flash ends
    bool flashing;

    void Awake()
    {
        if (coinsText != null) coinsText.text = "Coins: 0";
        gameOverPanel.SetActive(false);
        scoreText.text = "0";
        if (speedUpText != null) speedUpText.gameObject.SetActive(false);
    }

    void Start()
    {
        ShowLevel(gameManager.Level);
    }

    // Subscribe to every event this UI shows
    void OnEnable()
    {
        wordManager.onNewWord += ShowWord;
        typingInput.onCorrectLetter += OnCorrectLetter;
        typingInput.onMistake += OnMistake;
        gameManager.onScoreChanged += ShowScore;
        gameManager.onGameOver += ShowGameOver;
        gameManager.onCoinsChanged += ShowCoins;
        gameManager.onRevived += HideGameOver;
        gameManager.onLevelChanged += OnLevelUp;
    }

    void OnDisable()
    {
        wordManager.onNewWord -= ShowWord;
        typingInput.onCorrectLetter -= OnCorrectLetter;
        typingInput.onMistake -= OnMistake;
        gameManager.onScoreChanged -= ShowScore;
        gameManager.onGameOver -= ShowGameOver;
        gameManager.onCoinsChanged -= ShowCoins;
        gameManager.onRevived -= HideGameOver;
        gameManager.onLevelChanged -= OnLevelUp;
    }

    void Update()
    {
        // When the red flash time is up, redraw the word with the letter green again. unscaled time so the flash still ends while the game is frozen
        if (flashing && Time.unscaledTime >= redUntil)
        {
            flashing = false;
            DrawWord(typingInput.LettersTyped);
        }

        // Hide SPEED UP! after its time. unscaled so it still hides if the game freezes
        if (speedUpText != null && speedUpText.gameObject.activeSelf && Time.unscaledTime >= speedUpUntil)
        {
            speedUpText.gameObject.SetActive(false);
        }

        // Update power-up counts from GameManager
        if (gameManager != null)
        {
            if (doubleCoinText != null) doubleCoinText.text = "2x Coins: " + gameManager.doubleCoinTokens;
            if (extraLivesText != null) extraLivesText.text = "Lives: " + gameManager.extraLives;
            if (skipWordText != null) skipWordText.text = "Skips: " + gameManager.skipWordTokens;
        }
    }

    // ---------- Words ----------

    // Called by WordManager's onNewWord event
    void ShowWord(string word)
    {
        currentWord = word;
        flashing = false;
        DrawWord(0); // new word nothing typed yet

        string line = "";
        for (int i = 1; i <= upcomingCount; i++)
        {
            line += wordManager.PeekWord(i) + " ";
        }
        upcomingText.text = line;
    }

    // Called by TypingInput's onCorrectLetter event
    void OnCorrectLetter()
    {
        flashing = false;
        DrawWord(typingInput.LettersTyped);
    }

    // Called by TypingInput's onMistake event.
    void OnMistake()
    {
        flashing = true;
        redUntil = Time.unscaledTime + flashTime;
        DrawWord(typingInput.LettersTyped);
    }

    // Draws the word in three parts. typed , current letter , rest
    void DrawWord(int typed)
    {
        typed = Mathf.Clamp(typed, 0, currentWord.Length);

        string done = currentWord.Substring(0, typed);
        string current = typed < currentWord.Length ? currentWord.Substring(typed, 1) : "";
        string rest = typed + 1 < currentWord.Length ? currentWord.Substring(typed + 1) : "";

        Color letterColor = flashing ? mistakeColor : currentColor;

        wordText.text =
            Colored(done, typedColor) +
            Colored(current, letterColor) +
            rest;
    }

    // Wraps text in a TextMeshPro color tag, like <color=#33E659>i</color>
    string Colored(string text, Color color)
    {
        if (text.Length == 0) return "";
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
    }

    // ---------- Score and game over ----------

    // Called by GameManager's onScoreChanged event.
    void ShowScore(int score)
    {
        scoreText.text = score.ToString();
    }

    // Called by GameManager's onGameOver event.
    void ShowGameOver()
    {
        finalScoreText.text = "Game Over\nScore: " + gameManager.Score +
                  "\nCoins: " + gameManager.Coins +
                  (gameManager.extraLives > 0 ? "\nUse an extra life, or press Enter to restart" : "\nPress Enter to restart");
        gameOverPanel.SetActive(true);

        if (extraLifeButton != null)
        {
            extraLifeButton.SetActive(gameManager.extraLives > 0);
        }
    }

    // Called by GameManager's onRevived event (extra life used)
    void HideGameOver()
    {
        gameOverPanel.SetActive(false);
    }

    // Called by GameManager's onCoinsChanged event
    void ShowCoins(int coins)
    {
        if (coinsText != null) coinsText.text = "Coins: " + coins;
    }

    // ---------- Difficulty ----------

    // Called by GameManager's onLevelChanged event
    void OnLevelUp(int level)
    {
        ShowLevel(level);

        if (speedUpText != null)
        {
            speedUpText.text = "SPEED UP!";
            speedUpText.gameObject.SetActive(true);
            speedUpUntil = Time.unscaledTime + speedUpShowTime;
        }
    }

    // Level text, e.g. "Level 3  -  Speed 1.5x". Called in Start and on level up
    void ShowLevel(int level)
    {
        if (levelText != null) levelText.text = "Level " + level + "  -  Speed " + gameManager.LevelSpeed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x";
    }
}