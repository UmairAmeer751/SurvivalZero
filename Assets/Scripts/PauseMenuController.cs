// Handles the Resume, Restart Level, and Main Menu buttons inside PauseMenu.
// Used in the PauseMenu scene.
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    // Resumes normal time and unloads the additive PauseMenu scene.
    public void ResumeGame()
    {
        Time.timeScale = 1f;
        SceneManager.UnloadSceneAsync("PauseMenu");
    }

    // Resumes normal time and reloads the current level scene.
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Resumes normal time and returns to the MainMenu scene.
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
