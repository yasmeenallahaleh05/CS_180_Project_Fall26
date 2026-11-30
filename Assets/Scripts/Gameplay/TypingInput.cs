using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Checks what the player types against the current word.
// On the WordSystem object in the Game scene (next to WordManager). FishController, GameManager and UIManager
// listen to its events, so it doesn't need to know about any of them.
[RequireComponent(typeof(WordManager))]
public class TypingInput : MonoBehaviour
{
    // So GameManager can save and restore typing progress on game over / extra life
    public static TypingInput Instance { get; private set; }
    
    public event Action onCorrectLetter;   // the fish flaps
    public event Action onMistake;         // the shark gets closer
    public event Action onWordCompleted;   // the score goes up

    // How many letters of the current word are typed correctly so far. UIManager reads this to color the word.
    public int LettersTyped { get; private set; }

    WordManager wordManager;
    string target; // the word we are checking against

    void Awake()
    {
        Instance = this;
        wordManager = GetComponent<WordManager>();
    }

    void OnEnable()
    {
        wordManager.onNewWord += SetTarget; // adds SetTarget() method to the onNewWord event
        if (Keyboard.current != null) Keyboard.current.onTextInput += OnCharTyped; // onTextInput is also an event like onNewWord. So this adds OnCharTyped() method to onTextInput
    }

    void OnDisable()
    {
        wordManager.onNewWord -= SetTarget;
        if (Keyboard.current != null) Keyboard.current.onTextInput -= OnCharTyped;
    }

    // Called by WordManager's onNewWord event with the new word.
    void SetTarget(string word)
    {
        target = word;
        LettersTyped = 0;
    }

    private int savedLettersTyped = 0;

    // Called by GameManager.GameOver
    public void SaveProgress()
    {
        savedLettersTyped = LettersTyped; // Save how many letters you got right
    }

    // Called by GameManager.TryUseExtraLife, so a revive continues the same word
    public void RestoreProgress()
    {
        LettersTyped = savedLettersTyped; // Put your letter progress back
       
    }

    // Called by the keyboard's onTextInput event with each typed character.
    void OnCharTyped(char c)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return; // typing on the game over screen does nothing
        if (string.IsNullOrEmpty(target)) return; // no word yet
        if (char.IsControl(c)) return;           // ignore backspace, enter, etc.
        if (c == ' ') return;                    // ignore spaces between words for now

        char expected = target[LettersTyped];

        if (c == expected)
        {
            LettersTyped++;
            onCorrectLetter?.Invoke();

            if (LettersTyped == target.Length)
            {
                onWordCompleted?.Invoke();
                wordManager.NextWord(); // this fires onNewWord, which calls SetTarget
            }
        }
        else
        {
            // Wrong letter: stay on the same letter so the player can try again.
            onMistake?.Invoke();
        }
    }
}
