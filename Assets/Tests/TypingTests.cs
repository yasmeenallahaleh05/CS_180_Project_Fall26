using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

//this file tests character typing matching etc.etc,
// Play Mode tests for WordManager and TypingInput. Typing is simulated by calling the private OnCharTyped with reflection.

public class TypingTests
{
    GameObject testObj;
    WordManager wordManager;
    TypingInput typingInput;

    // Builds a WordManager + TypingInput with a tiny test passage instead of passages.txt
    [SetUp]
    public void Setup()
    {
        testObj = new GameObject("TypingSystem");
        testObj.SetActive(false); // Disable the GameObject to prevent Start() from being called automatically

        wordManager = testObj.AddComponent<WordManager>();
        typingInput = testObj.AddComponent<TypingInput>();

        TextAsset testPassages = new TextAsset("shark\n\nswims and\n\nfish");
        typeof(WordManager).GetField("passagesFile", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(wordManager, testPassages);

        testObj.SetActive(true); //triggers awake()
    }

    [TearDown]
    public void Teardown()
    {
        Object.DestroyImmediate(testObj);
    }

    // The queue has words, and PeekWord(1) is the word NextWord moves to
    [UnityTest]
    public IEnumerator WordsFillQueue()
    {
        yield return null; // Wait for one frame to allow Start() to complete

        string firstWord = wordManager.CurrentWord;
        Assert.IsFalse(string.IsNullOrEmpty(firstWord));

        string peeked = wordManager.PeekWord(1);
        Assert.IsFalse(string.IsNullOrEmpty(peeked));

        wordManager.NextWord();
        Assert.AreEqual(peeked, wordManager.CurrentWord);
    }

    // Spaces are ignored, a wrong letter is a mistake, and a fully typed word completes and resets
    [UnityTest]
    public IEnumerator TypingInputMatchesWord()
    {
        yield return null; // Wait for one frame to allow Start() to complete

        MethodInfo charTyped = typeof(TypingInput).GetMethod("OnCharTyped", BindingFlags.NonPublic | BindingFlags.Instance);
        string target = wordManager.CurrentWord;
        int correctCount = 0;
        int mistakeCount = 0;
        bool completed = false;

        typingInput.onCorrectLetter += () => correctCount++;
        typingInput.onMistake += () => mistakeCount++;
        typingInput.onWordCompleted += () => completed = true;

        //space is ignored
        charTyped.Invoke(typingInput, new object[] { ' ' });
        Assert.AreEqual(0, correctCount);

        //incorrect char triggers mistake
        char incorrectChar = target[0] == 'a' ? 'b' : 'a';
        charTyped.Invoke(typingInput, new object[] { incorrectChar });
        Assert.AreEqual(1, mistakeCount);
        Assert.AreEqual(0, typingInput.LettersTyped);

        //typing word correctly marks complete and moves on
        for (int i = 0; i < target.Length; i++)
        {
            charTyped.Invoke(typingInput, new object[] { target[i] });
        }
        Assert.IsTrue(completed);
        Assert.AreEqual(target.Length, correctCount);
        Assert.AreEqual(0, typingInput.LettersTyped); //resets for the next word
    }

    // SaveProgress / RestoreProgress put letter progress back (what the extra life uses)
    [UnityTest]
    public IEnumerator SaveLetterProgress()
    {
       yield return null; // Wait for one frame to allow Start() to complete

       MethodInfo charTyped = typeof(TypingInput).GetMethod("OnCharTyped", BindingFlags.NonPublic | BindingFlags.Instance);
       
       string target = wordManager.CurrentWord;
       charTyped.Invoke(typingInput, new object[] { target[0] });
       Assert.AreEqual(1, typingInput.LettersTyped);

       typingInput.SaveProgress();
       charTyped.Invoke(typingInput, new object[] { target[1] });
       Assert.AreEqual(2, typingInput.LettersTyped);

       typingInput.RestoreProgress();
       Assert.AreEqual(1, typingInput.LettersTyped);
    }

    // Typing on the game over screen does nothing: no progress, no events
    [UnityTest]
    public IEnumerator TypingIgnoredWhileGameOver()
    {
        yield return null; // Wait for one frame to allow Start() to complete

        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>(); // Awake sets GameManager.Instance
        try
        {
            gm.GameOver(); // no extra lives, so the run is over

            MethodInfo charTyped = typeof(TypingInput).GetMethod("OnCharTyped", BindingFlags.NonPublic | BindingFlags.Instance);
            int correctCount = 0;
            int mistakeCount = 0;
            typingInput.onCorrectLetter += () => correctCount++;
            typingInput.onMistake += () => mistakeCount++;

            string target = wordManager.CurrentWord;
            char wrongChar = target[0] == 'a' ? 'b' : 'a';
            charTyped.Invoke(typingInput, new object[] { target[0] }); // right letter
            charTyped.Invoke(typingInput, new object[] { wrongChar }); // wrong letter

            Assert.AreEqual(0, typingInput.LettersTyped);
            Assert.AreEqual(0, correctCount);
            Assert.AreEqual(0, mistakeCount);
        }
        finally
        {
            // GameManager.Instance, PlayerData and timeScale are static, so put them back for the other tests
            Object.DestroyImmediate(gmObj);
            typeof(GameManager).GetProperty("Instance").SetValue(null, null);
            PlayerData.Reset();
            Time.timeScale = 1f;
        }
    }
}