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

    private void Start()
    {
        CloseSubPanels();
        RefreshLevelButtons();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseSubPanels();
        }
    }

    public void PlayGame()
    {
        SelectLevel(1);
    }

    public void PlayLatestUnlockedLevel()
    {
        SelectLevel(LevelData.GetUnlockedLevel());
    }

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

    public void ResetProgress()
    {
        LevelData.ResetProgress();
        RefreshLevelButtons();
    }

    public void QuitGame()
    {
        Application.Quit();
    }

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
                LevelConfig cfg = LevelData.Get(levelNum);
                string status = isUnlocked ? "" : " [LOCKED]";
                levelLabels[i].text = $"LEVEL {levelNum}{status}  |  ZOMBIES: {cfg.maxZombies}  |  SPD: {cfg.zombieSpeed:0.#}  |  DMG: {cfg.zombieDamage}";
            }
        }
    }
}
