using System;
using System.Collections.Generic;
using UnityEngine;


// Loads the passages from Data/passages.txt and keeps a queue of upcoming words.
// On the WordSystem object in the Game scene. TypingInput and UIManager listen to onNewWord.
public class WordManager : MonoBehaviour
{
    // So GameManager.UseSkipWord can jump to the next word
    public static WordManager Instance { get; private set; }

    [SerializeField] TextAsset passagesFile; 
    [SerializeField] int minQueued = 10;     // keep at least this many words ready

    // Fired every time a new word is ready.
    public event Action<string> onNewWord;

    public string CurrentWord { get; private set; }

    string[] passages;                          
    List<string> queue = new List<string>();    // queue[0] is the current word
    int lastPassage = -1;                       // so we don't repeat a passage twice in a row

    // Splits the file into passages once, at the start
    void Awake()
    {
        Instance = this;

        // Windows line endings are "\r\n"; turn them into "\n" so splitting works everywhere.
        string text = passagesFile.text.Replace("\r\n", "\n");

        // Blank line between passages = "\n\n".
        passages = text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

        if (passages.Length == 0)
        {
            Debug.LogError("passages.txt has no passages in it");
        }
    }

    void Start()
    {
        NextWord();
    }

    // TypingInput calls this when the player finishes a word
    // Also called in Start (first word) and by GameManager.UseSkipWord
    public void NextWord()
    {
        if (queue.Count > 0) queue.RemoveAt(0); 
        Refill(minQueued);

        CurrentWord = queue[0];
        onNewWord?.Invoke(CurrentWord);
    }

    // Looks ahead without moving on (UIManager shows the next few words)
    public string PeekWord(int ahead)
    {
        Refill(ahead + 1);
        return queue[ahead];
    }

    // Adds random passage until the queue has at least "count" words.
    void Refill(int count)
    {
        while (queue.Count < count)
        {
            AddRandomPassage();
        }
    }

    void AddRandomPassage()
    {
        int pick = UnityEngine.Random.Range(0, passages.Length);

        // Avoid the same passage twice in a row (when there is more than one).
        if (passages.Length > 1 && pick == lastPassage)
        {
            pick = (pick + 1) % passages.Length;
        }
        lastPassage = pick;

        // Split on spaces and line breaks, and add every word to the end of the queue.
        string[] words = passages[pick].Split(new[] { ' ', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        queue.AddRange(words);
    }
}
