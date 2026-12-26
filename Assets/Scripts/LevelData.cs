using UnityEngine;

public struct LevelConfig
{
    public int levelNumber;
    public int maxZombies;
    public float spawnInterval;
    public float zombieSpeed;
    public int zombieDamage;

    public LevelConfig(int levelNumber, int maxZombies, float spawnInterval, float zombieSpeed, int zombieDamage)
    {
        this.levelNumber = levelNumber;
        this.maxZombies = maxZombies;
        this.spawnInterval = spawnInterval;
        this.zombieSpeed = zombieSpeed;
        this.zombieDamage = zombieDamage;
    }
}

public static class LevelData
{
    public const int MaxLevel = 5;
    private const string UnlockedKey = "UnlockedLevel";

    public static int CurrentLevel { get; set; } = 1;

    private static readonly LevelConfig[] Configs =
    {
        new LevelConfig(1, 4, 4.0f, 2.5f, 8),
        new LevelConfig(2, 6, 3.5f, 2.8f, 10),
        new LevelConfig(3, 8, 3.0f, 3.1f, 12),
        new LevelConfig(4, 10, 2.5f, 3.4f, 14),
        new LevelConfig(5, 12, 2.0f, 3.7f, 16)
    };

    public static LevelConfig Get(int level)
    {
        int index = Mathf.Clamp(level, 1, MaxLevel) - 1;
        return Configs[index];
    }

    public static int GetUnlockedLevel()
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, MaxLevel);
    }

    public static void UnlockNextLevel()
    {
        int unlocked = GetUnlockedLevel();
        if (CurrentLevel >= unlocked && CurrentLevel < MaxLevel)
        {
            PlayerPrefs.SetInt(UnlockedKey, CurrentLevel + 1);
            PlayerPrefs.Save();
        }
    }

    public static void ResetProgress()
    {
        PlayerPrefs.SetInt(UnlockedKey, 1);
        PlayerPrefs.Save();
        CurrentLevel = 1;
    }
}
