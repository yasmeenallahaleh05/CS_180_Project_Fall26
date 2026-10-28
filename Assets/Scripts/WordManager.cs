using System;
using UnityEngine;

// Hands out words one at a time.
// For now it loops through a single sentence. Later this is the only script that changes when we add a big word list, randomizing, or difficulty.
public class WordManager : MonoBehaviour
{
    // Editable in the Inspector, so you can change the sentence without touching code.
    [SerializeField] string sentence = "sphinx of black quartz judge my vow";

    // Fired every time a new word is ready. Anyone who needs the word (TypingInput, the word display, later the UI) listens to this.
    public event Action<string> onNewWord;

    public string CurrentWord { get; private set; }

    string[] words;
    int index = -1;

    void Awake()
    {
       // Splits the sentences into single words.
        words = sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    void Start()
    {
        NextWord();
    }

    public void NextWord()
    {
        index = (index + 1) % words.Length; // wraps back to 0 after the last word
        CurrentWord = words[index];
        onNewWord?.Invoke(CurrentWord); // calls every method in the event
        Debug.Log("New word: " + CurrentWord);
    }
}