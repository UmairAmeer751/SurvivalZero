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

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += HandlePlayerDied;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= HandlePlayerDied;
    }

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

    private void Update()
    {
        UpdateUI();
    }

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

    public void AddScore(int amount)
    {
        if (IsGameOver || amount <= 0)
        {
            return;
        }

        Score += amount;
        UpdateUI();
    }

    public void TryWin()
    {
        if (IsGameOver || SuppliesCollected < totalSupplies)
        {
            return;
        }

        EndGame(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NextLevel()
    {
        if (LevelData.CurrentLevel < LevelData.MaxLevel)
        {
            LevelData.CurrentLevel++;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToLevelMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void HandlePlayerDied()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        StartCoroutine(ShowDeathMenuAfterDelay());
    }

    private System.Collections.IEnumerator ShowDeathMenuAfterDelay()
    {
        yield return new WaitForSeconds(deathMenuDelay);
        EndGame(false);
    }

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
