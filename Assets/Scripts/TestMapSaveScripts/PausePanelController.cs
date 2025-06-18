using UnityEngine;
using UnityEngine.SceneManagement;

public class PausePanelController : MonoBehaviour
{
    public GameObject panel;
    public TopHUDManager topHUDManager;

    public void TogglePause()
    {
        bool isPaused = !panel.activeSelf;
        panel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0 : 1;
    }

    public void ResumeGame()
    {
        panel.SetActive(false);
        Time.timeScale = 1;
        if (topHUDManager != null)
            topHUDManager.Resume();
    }

    public void RestartGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ExitToMenu()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("mainScene"); 
    }
}
