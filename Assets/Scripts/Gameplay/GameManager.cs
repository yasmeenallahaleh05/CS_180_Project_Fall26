using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // Lets any script find the GameManager without dragging it into a slot. Needed because spawned obstacles come from a prefab and can't have scene objects dragged in.
    public static GameManager Instance { get; private set; }
    public event Action onTrueGameOver;
    public event Action onRevived;

    [SerializeField] TypingInput typingInput;
    [SerializeField] SharkController sharkController;

    [Header("Score")]
    [SerializeField] float pointsPerSecond = 1f;     // score for staying alive
    [SerializeField] int pointsPerWord = 10;         // bonus for finishing a word
    [SerializeField] int pointsPerCoin = 5;         // bonus for getting coin

    [Header("Difficulty")]
    [SerializeField] float speedUpPerPoint = 0.005f; // 200 points = twice as fast
    [SerializeField] float maxSpeedMultiplier = 2.5f;
    [SerializeField] float levelStep = 0.25f;        // +1 level every time the speed multiplier rises by this much

    [Header("Mistakes")]
    [SerializeField] int maxMistakes = 4;

    [Header("Power-Up Inventory")]
    [SerializeField] float doubleCoinsDuration = 20f;
    [SerializeField] float reviveClearDistance = 4f;  // after an extra life, obstacles and coins this close to the fish (left or right) are removed

    // Inventory and skins live in PlayerData so they survive scene changes. These forward to it.
    public int doubleCoinTokens { get => PlayerData.DoubleCoinTokens; set => PlayerData.DoubleCoinTokens = value; }
    public int extraLives { get => PlayerData.ExtraLives; set => PlayerData.ExtraLives = value; }
    public int skipWordTokens { get => PlayerData.SkipWordTokens; set => PlayerData.SkipWordTokens = value; }

    // Skins
    public HashSet<string> unlockedSkins => PlayerData.UnlockedSkins;
    public string equippedSkinId => PlayerData.EquippedSkinId;

    public event Action<int> onScoreChanged;         // passes the new score
    public event Action onGameStarted;               // the first correct letter was typed
    public event Action onGameOver;
    public event Action<int> onCoinsChanged;
    public int Coins { get; private set; }           // coins collected THIS run (the wallet is PlayerData.Coins)
    public int UnbankedCoins => coinsBanked ? 0 : Coins;   // this run's coins not yet added to PlayerData.Coins
    public event Action<int> onLevelChanged;         // passes the new level when it goes up
    public int Level { get; private set; } = 1;
    public float LevelSpeed => Mathf.Min(1f + (Level - 1) * levelStep, maxSpeedMultiplier);   // speed multiplier this level started at
    public int Score => Mathf.FloorToInt(score);
    public bool HasStarted { get; private set; }
    public bool IsGameOver { get; private set; }

    // Public flag for power-up status
    public bool isDoubleCoinsActive { get; private set; } = false;
    private Coroutine doubleCoinsCoroutine;

    // 1 at the start, goes up with score. Obstacles and the spawner multiply by this
    public float SpeedMultiplier => Mathf.Min(1f + score * speedUpPerPoint, maxSpeedMultiplier);

    float score;
    int lastSentScore = -1;
    int currMistakes = 0;
    bool coinsBanked;    // true once this run's coins were added to PlayerData.Coins

    void Awake()
    {
        Instance = this;
        Time.timeScale = 0f; // frozen until the player types the first correct letter
    }

    void OnDestroy()
    {
        BankRunCoins(); // leaving the scene mid-run still keeps the coins
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        if (typingInput != null)
        {
            typingInput.onCorrectLetter += StartGame;
            typingInput.onWordCompleted += AddWordBonus;
            typingInput.onMistake += HandleMistake;
        }
    }

    void OnDisable()
    {
        if (typingInput != null)
        {
            typingInput.onCorrectLetter -= StartGame;
            typingInput.onWordCompleted -= AddWordBonus;
            typingInput.onMistake -= HandleMistake;
        }
    }

    // Called on every correct letter, but only does something the first time.
    void StartGame()
    {
        if (HasStarted) return;
        HasStarted = true;
        Time.timeScale = 1f; // un-freeze: the fish falls, obstacles move, score counts
        onGameStarted?.Invoke();
    }

    void Update()
    {
        if (IsGameOver)
        {
            // Enter = restart without reviving. With extra lives left the run isn't truly over yet, so end it first (banks coins, saves progress)
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            {
                if (extraLives > 0) TriggerTrueGameOver();
                Restart();
            }
            return;
        }

        // Power-up hotkeys while the run is going: Tab = skip word, Left Ctrl = double coins
        if (HasStarted && Keyboard.current != null)
        {
            if (Keyboard.current.tabKey.wasPressedThisFrame) UseSkipWord();
            if (Keyboard.current.leftCtrlKey.wasPressedThisFrame) ActivateDoubleCoins();
        }

        score += pointsPerSecond * Time.deltaTime;
        SendScoreIfChanged();
    }

    void AddWordBonus()
    {
        if (IsGameOver) return;
        score += pointsPerWord;
        SendScoreIfChanged();
    }

    public void AddCoins(int amount)
    {
        if (IsGameOver) return;

        // Only double if we are earning positive coins, not when spending them in the shop!
        if (isDoubleCoinsActive && amount > 0)
        {
            amount *= 2;
        }

        Coins += amount;

        // Only add score bonus when earning coins, never when buying items
        if (amount > 0)
        {
            score += pointsPerCoin * amount;
        }

        SendScoreIfChanged();
        onCoinsChanged?.Invoke(Coins);
    }

    // Adds this run's coins to the wallet. Only does something the first time.
    void BankRunCoins()
    {
        if (coinsBanked) return;
        coinsBanked = true;
        if (Coins > 0) PlayerData.Coins += Coins;
    }

    public bool HasSkin(string skinId)
    {
        return PlayerData.HasSkin(skinId);
    }

    public void UnlockAndEquipSkin(string skinId)
    {
        PlayerData.UnlockSkin(skinId);
        PlayerData.EquipSkin(skinId);
        ApplyEquippedSkin();
    }

    public void EquipSkin(string skinId)
    {
        if (!PlayerData.EquipSkin(skinId)) return;
        ApplyEquippedSkin();
    }

    public void ApplyEquippedSkin()
    {
        FishController fish = FindAnyObjectByType<FishController>();
        if (fish != null)
        {
            fish.ApplySkin(equippedSkinId);
        }
    }

    // Double Coin Power Up
    public void ActivateDoubleCoins()
    {
        ClearSelectedButton();
        if (IsGameOver) return;

        // Check if the player actually has tokens purchased from the shop
        if (doubleCoinTokens > 0)
        {
            doubleCoinTokens--; // Consume 1 token from inventory
            Debug.Log("Double Coin token used! Remaining tokens: " + doubleCoinTokens);

            // If clicked again while active, reset the 20-second timer
            if (doubleCoinsCoroutine != null)
            {
                StopCoroutine(doubleCoinsCoroutine);
            }

            doubleCoinsCoroutine = StartCoroutine(DoubleCoinsRoutine());
        }
        else
        {
            Debug.Log("No Double Coin tokens left! Buy more in the shop.");
        }
    }

    private IEnumerator DoubleCoinsRoutine()
    {
        isDoubleCoinsActive = true;
        Debug.Log("Double Coins Activated! Value is 2x for " + doubleCoinsDuration + " seconds.");

        yield return new WaitForSeconds(doubleCoinsDuration);

        isDoubleCoinsActive = false;
        doubleCoinsCoroutine = null;
        Debug.Log("Double Coins Expired.");
    }

    // Skip Word Power Up
    public void UseSkipWord()
    {
        ClearSelectedButton();
        if (IsGameOver) return;

        // Check if the player owns any skip tokens
        if (skipWordTokens > 0)
        {
            skipWordTokens--; // Consume 1 skip token from inventory
            Debug.Log("Skip Word token used! Remaining tokens: " + skipWordTokens);

            // Force WordManager to jump to the next word immediately
            if (WordManager.Instance != null)
            {
                WordManager.Instance.NextWord();
            }
            else
            {
                Debug.LogWarning("WordManager Instance could not be found!");
            }

            // Big flap and the shark backs off, as a reward for the skip
            FishController fish = FindAnyObjectByType<FishController>();
            if (fish != null) fish.SkipBoost();

            if (sharkController != null) sharkController.ResetShark();
        }
        else
        {
            Debug.Log("No Skip Word tokens left! Buy more in the shop.");
        }
    }

    // Skip word and double coins are used with Tab and Left Ctrl, but the Extra Life button is still a UI button.
    // A clicked button stays selected, so Enter/Space would click it again; clearing the selection prevents that
    void ClearSelectedButton()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // Only fire the event when the whole number score changes, not every frame
    void SendScoreIfChanged()
    {
        if (Score != lastSentScore)
        {
            lastSentScore = Score;
            onScoreChanged?.Invoke(Score);
            UpdateLevel();
        }
    }

    // Level 1 at the start, +1 per levelStep of speed multiplier. Stops at the cap because SpeedMultiplier does
    void UpdateLevel()
    {
        if (levelStep <= 0f) return;
        int newLevel = 1 + Mathf.FloorToInt((SpeedMultiplier - 1f) / levelStep + 0.0001f); // tiny bit so 1.5 / 0.25 isn't 5.9999
        if (newLevel > Level)
        {
            Level = newLevel;
            onLevelChanged?.Invoke(Level);
        }
    }

    void HandleMistake()
    {
        if (IsGameOver) return;
        if (!HasStarted) return;

        bool alreadyChasing = sharkController != null && sharkController.IsChasingClose;

        currMistakes++;

        if (sharkController != null)
        {
            sharkController.TriggerChase(currMistakes);
        }

        if (currMistakes >= maxMistakes || alreadyChasing)
        {
            GameOver();
        }
    }

    // Called by FishController when the fish hits something.
    public void GameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        if (TypingInput.Instance != null)
        {
            TypingInput.Instance.SaveProgress();
        }

        Time.timeScale = 0f;
        onGameOver?.Invoke(); // Fires the death UI / Revive prompt

        // If you have NO extra lives left, the run is truly over right now
        if (extraLives <= 0)
        {
            TriggerTrueGameOver();
        }
    }

    public void TriggerTrueGameOver()
    {
        BankRunCoins(); // before the event, so ProgressSaver saves the new wallet total
        onTrueGameOver?.Invoke();
    }

    // EXTRA LIFE POWER-UP
    public void TryUseExtraLife()
    {
        ClearSelectedButton();
        if (!IsGameOver) return;

        if (extraLives > 0)
        {
            extraLives--;
            IsGameOver = false;
            currMistakes = 0;

            if (TypingInput.Instance != null)
            {
                TypingInput.Instance.RestoreProgress();
            }

            // Fair restart: fish back to the middle, nothing right next to it, shark backed off.
            // Score, coins and the current word stay as they were.
            FishController fish = FindAnyObjectByType<FishController>();
            if (fish != null)
            {
                fish.ResetForRevive();
                ClearObstaclesNear(fish.transform.position.x);
            }
            if (sharkController != null) sharkController.ResetShark(); // after the fish moves, so the shark lines up with it

            Time.timeScale = 1f;
            onRevived?.Invoke(); // Automatically hides the Game Over panel
            Debug.Log("Extra life used! Game continues. Remaining lives: " + extraLives);
        }
        else
        {
            Debug.Log("No extra lives left!");
            TriggerTrueGameOver();
        }
    }

    // Removes obstacles and coins within reviveClearDistance of the fish horizontally.
    // Coin prefabs also have an Obstacle component (that's how they scroll), so most coins are caught by the first loop.
    void ClearObstaclesNear(float fishX)
    {
        foreach (Obstacle obstacle in FindObjectsByType<Obstacle>(FindObjectsInactive.Exclude))
        {
            if (Mathf.Abs(obstacle.transform.position.x - fishX) <= reviveClearDistance) Destroy(obstacle.gameObject);
        }

        foreach (Coin coin in FindObjectsByType<Coin>(FindObjectsInactive.Exclude))
        {
            if (Mathf.Abs(coin.transform.position.x - fishX) <= reviveClearDistance) Destroy(coin.gameObject);
        }
    }

    // Reloads the scene, which resets everything at once
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}