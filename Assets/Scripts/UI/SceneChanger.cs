using UnityEngine;
using UnityEngine.SceneManagement;

// Scene buttons: Main Menu -> Shop, Game -> Shop, Shop -> Main Menu.
// Loads by name, so renaming a scene would break these buttons.
public class SceneChanger : MonoBehaviour
{
    // Called by a button's On Click () with the scene name
    public void GoToScene(string sceneName)
    {
        Time.timeScale = 1f; // game over leaves time frozen
        SceneManager.LoadScene(sceneName);
    }
}
