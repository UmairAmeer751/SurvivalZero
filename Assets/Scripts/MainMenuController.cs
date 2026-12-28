// Controls the Main Menu buttons, level selection, sub-panels, and progress reset.
// Used in the MainMenu scene.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private Text[] levelLabels;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private Text unlockedStatusText;

    // Closes sub-panels and updates level button states when the menu opens.
    private void Start()
    {
        CloseSubPanels();
        RefreshLevelButtons();
    }

    // Closes open sub-panels when the Escape key is pressed.
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseSubPanels();
        }
    }

    // Starts the game from Level 1.
    public void PlayGame()
    {
        SelectLevel(1);
    }

    // Starts the highest level the player has unlocked.
    public void PlayLatestUnlockedLevel()
    {
        SelectLevel(LevelData.GetUnlockedLevel());
    }

    // Loads Level01 for the chosen level number if it is unlocked.
    public void SelectLevel(int level)
    {
        if (level > LevelData.GetUnlockedLevel())
        {
            return;
        }

        LevelData.CurrentLevel = level;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Level01");
    }

    // Shows or hides the level selection panel.
    public void ToggleLevelSelectPanel()
    {
        if (levelSelectPanel == null)
        {
            return;
        }

        bool nextState = !levelSelectPanel.activeSelf;
        CloseSubPanels();
        levelSelectPanel.SetActive(nextState);
        RefreshLevelButtons();
    }

    // Shows or hides the controls help panel.
    public void ToggleControlsPanel()
    {
        if (controlsPanel == null)
        {
            return;
        }

        bool nextState = !controlsPanel.activeSelf;
        CloseSubPanels();
        controlsPanel.SetActive(nextState);
    }

    // Hides both the level select and controls panels.
    public void CloseSubPanels()
    {
        if (levelSelectPanel != null)
        {
            levelSelectPanel.SetActive(false);
        }

        if (controlsPanel != null)
        {
            controlsPanel.SetActive(false);
        }
    }

    // Clears saved level progress and refreshes the level buttons.
    public void ResetProgress()
    {
        LevelData.ResetProgress();
        RefreshLevelButtons();
    }

    // Exits the application.
    public void QuitGame()
    {
        Application.Quit();
    }

    // Updates level button interactability and unlocked status text.
    private void RefreshLevelButtons()
    {
        int unlocked = LevelData.GetUnlockedLevel();

        if (unlockedStatusText != null)
        {
            unlockedStatusText.text = $"LVL {unlocked} / {LevelData.MaxLevel}";
        }

        if (levelButtons == null)
        {
            return;
        }

        for (int i = 0; i < levelButtons.Length; i++)
        {
            int levelNum = i + 1;
            bool isUnlocked = levelNum <= unlocked;

            if (levelButtons[i] != null)
            {
                levelButtons[i].interactable = isUnlocked;
            }

            if (levelLabels != null && i < levelLabels.Length && levelLabels[i] != null)
            {
                levelLabels[i].text = $"Level {levelNum}";
            }
        }
    }
}
