// Manages score, collected coins, HUD updates, and Win/Game Over screens.
// Used as a Singleton in Level01.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Goals")]
    [SerializeField] private int totalSupplies = 5;
    [SerializeField] private float deathMenuDelay = 2.2f;

    [Header("UI")]
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Text healthText;
    [SerializeField] private Text levelText;
    [SerializeField] private Text suppliesText;
    [SerializeField] private Text scoreText;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private Text endTitleText;
    [SerializeField] private GameObject nextLevelButton;

    private PlayerHealth playerHealth;

    public int Score { get; private set; }
    public int SuppliesCollected { get; private set; }
    public bool IsGameOver { get; private set; }

    // Sets up the single GameManager instance and resets time scale to normal.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
    }

    // Subscribes to the player death event.
    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += HandlePlayerDied;
    }

    // Unsubscribes from the player death event.
    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= HandlePlayerDied;
    }

    // Finds the player health, hides the end panel, and refreshes HUD text.
    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }

        if (endPanel != null)
        {
            endPanel.SetActive(false);
        }

        UpdateUI();
    }

    // Keeps the health bar and HUD values updated every frame.
    private void Update()
    {
        UpdateUI();
    }

    // Adds one coin and bonus score when the player picks up a supply.
    public void AddSupply(int scoreBonus)
    {
        if (IsGameOver)
        {
            return;
        }

        SuppliesCollected++;
        Score += scoreBonus;
        UpdateUI();
    }

    // Adds points to the player's score, such as for killing a zombie.
    public void AddScore(int amount)
    {
        if (IsGameOver || amount <= 0)
        {
            return;
        }

        Score += amount;
        UpdateUI();
    }

    // Ends the level with a win if all required coins are collected.
    public void TryWin()
    {
        if (IsGameOver || SuppliesCollected < totalSupplies)
        {
            return;
        }

        EndGame(true);
    }

    // Reloads the current level from the start.
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Advances to the next level number and reloads the scene.
    public void NextLevel()
    {
        if (LevelData.CurrentLevel < LevelData.MaxLevel)
        {
            LevelData.CurrentLevel++;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Returns to the MainMenu scene.
    public void GoToLevelMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // Starts the short delay before showing the Game Over panel on death.
    private void HandlePlayerDied()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        StartCoroutine(ShowDeathMenuAfterDelay());
    }

    // Waits briefly so the player death animation plays before Game Over appears.
    private System.Collections.IEnumerator ShowDeathMenuAfterDelay()
    {
        yield return new WaitForSeconds(deathMenuDelay);
        EndGame(false);
    }

    // Pauses the game, unlocks the next level if won, and shows the end panel.
    private void EndGame(bool won)
    {
        IsGameOver = true;
        Time.timeScale = 0f;

        if (won)
        {
            LevelData.UnlockNextLevel();
        }

        if (endPanel != null)
        {
            endPanel.SetActive(true);
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.SetActive(won && LevelData.CurrentLevel < LevelData.MaxLevel);
        }

        if (endTitleText != null)
        {
            endTitleText.text = won ? $"LEVEL {LevelData.CurrentLevel} COMPLETE!" : "GAME OVER";
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UpdateUI();
    }

    // Updates the health bar fill, health text, level, coins, and score UI.
    private void UpdateUI()
    {
        if (healthFillImage != null && playerHealth != null && playerHealth.MaxHealth > 0)
        {
            float targetFill = (float)playerHealth.CurrentHealth / playerHealth.MaxHealth;
            healthFillImage.fillAmount = Mathf.MoveTowards(healthFillImage.fillAmount, targetFill, 2.5f * Time.unscaledDeltaTime);

            Color healthyColor = new Color(0.18f, 0.80f, 0.44f, 1f);
            Color warnColor = new Color(0.95f, 0.61f, 0.07f, 1f);
            Color criticalColor = new Color(0.90f, 0.22f, 0.18f, 1f);
            healthFillImage.color = targetFill > 0.6f
                ? healthyColor
                : (targetFill > 0.3f ? warnColor : criticalColor);
        }

        if (healthText != null && playerHealth != null)
        {
            healthText.text = $"{playerHealth.CurrentHealth} / {playerHealth.MaxHealth}";
        }

        if (levelText != null)
        {
            levelText.text = $"Level: {LevelData.CurrentLevel}";
        }

        if (suppliesText != null)
        {
            suppliesText.text = $"Coins: {SuppliesCollected} / {totalSupplies}";
        }

        if (scoreText != null)
        {
            scoreText.text = $"Score: {Score}";
        }
    }
}
