// Toggles the PauseMenu scene additively when pressing P or tapping the Gear button.
// Used on the PauseController object in Level01.
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseController : MonoBehaviour
{
    // Checks for the P key each frame to toggle pause.
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            TogglePause();
        }
    }

    // Pauses and loads PauseMenu additively, or unloads it and resumes gameplay.
    public void TogglePause()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            return;
        }

        Scene pauseScene = SceneManager.GetSceneByName("PauseMenu");
        if (!pauseScene.isLoaded)
        {
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("PauseMenu", LoadSceneMode.Additive);
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.UnloadSceneAsync("PauseMenu");
        }
    }
}
