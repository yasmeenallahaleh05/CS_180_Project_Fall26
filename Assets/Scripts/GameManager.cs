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

    [Header("Mistakes")]
    [SerializeField] int maxMistakes = 4;

    [Header("Power-Up Inventory")]
    public int doubleCoinTokens = 0;
    public int extraLives = 0;
    public int skipWordTokens = 0;
    [SerializeField] float doubleCoinsDuration = 20f;

    [Header("Skins")]
    public HashSet<string> unlockedSkins = new HashSet<string>();
    public string equippedSkinId = "default";

    public event Action<int> onScoreChanged;         // passes the new score
    public event Action onGameStarted;               // the first correct letter was typed
    public event Action onGameOver;
    public event Action<int> onCoinsChanged;
    public int Coins { get; private set; }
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

    void Awake()
    {
        Instance = this;
        Time.timeScale = 0f; // frozen until the player types the first correct letter
    }

    void OnDestroy()
    {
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
            // Only allow quick Enter-restart if they have no extra lives left
            if (extraLives <= 0 && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            {
                Restart();
            }
            return;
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

    public bool HasSkin(string skinId)
    {
        return string.IsNullOrEmpty(skinId) || skinId == "default" || unlockedSkins.Contains(skinId);
    }

    public void UnlockAndEquipSkin(string skinId)
    {
        if (!string.IsNullOrEmpty(skinId))
        {
            unlockedSkins.Add(skinId);
            equippedSkinId = skinId;
        }
        ApplyEquippedSkin();
    }

    public void EquipSkin(string skinId)
    {
        if (!HasSkin(skinId)) return;
        equippedSkinId = string.IsNullOrEmpty(skinId) ? "default" : skinId;
        ApplyEquippedSkin();
    }

    public void ApplyEquippedSkin()
    {
        FishController fish = FindFirstObjectByType<FishController>();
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
        }
        else
        {
            Debug.Log("No Skip Word tokens left! Buy more in the shop.");
        }
    }

    // Power-up buttons stay selected after a click, so Enter/Space while typing would click them again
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

            // Optional: If your SharkController has a method to back off (e.g. ResetShark()), call it here!
            // if (sharkController != null) sharkController.ResetShark();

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

    // Reloads the scene, which resets everything at once
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}