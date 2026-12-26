using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private Text[] levelLabels;

    private void Start()
    {
        RefreshLevelButtons();
    }

    public void PlayGame()
    {
        SelectLevel(1);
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
        if (levelButtons == null)
        {
            return;
        }

        int unlocked = LevelData.GetUnlockedLevel();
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
                levelLabels[i].text = $"Level {levelNum}{status}  |  Zombies: {cfg.maxZombies}  |  Spawn: {cfg.spawnInterval:0.#}s  |  Speed: {cfg.zombieSpeed:0.#}  |  Dmg: {cfg.zombieDamage}";
            }
        }
    }
}
