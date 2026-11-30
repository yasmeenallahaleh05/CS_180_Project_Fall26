using UnityEngine;
using UnityEngine.SceneManagement;

// Play button on the main menu. On the Main Camera in the Main Menu scene.
public class MainMenu : MonoBehaviour
{
    // Loads build index 1, the Game scene, so the scene order in Build Settings matters
    public void PlayGame()
    {
        SceneManager.LoadSceneAsync(1);
    }
}
