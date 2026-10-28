using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    [SerializeField] WordManager wordManager;   
    [SerializeField] TMP_Text wordText;         
    [SerializeField] TMP_Text upcomingText;     
    [SerializeField] int upcomingCount = 5;     // how many next words to show

    void OnEnable()
    {
        wordManager.onNewWord += ShowWord;
    }

    void OnDisable()
    {
        wordManager.onNewWord -= ShowWord;
    }

    // Called by WordManager's onNewWord event.
    void ShowWord(string word)
    {
        wordText.text = word;

        string line = "";
        for (int i = 1; i <= upcomingCount; i++)
        {
            line += wordManager.PeekWord(i) + " ";
        }
        upcomingText.text = line;
    }
}