using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    public void GoToScene(string sceneName)
    {
        Time.timeScale = 1f; // game over leaves time frozen
        SceneManager.LoadScene(sceneName);
    }
}
