// Editor helper that always starts Unity Play Mode from MainMenu.
// Also ensures MainMenu.unity is at index 0 in EditorBuildSettings.scenes.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class SurvivalZeroPlayStartMainMenu
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    // Runs automatically when Unity loads or recompiles scripts.
    static SurvivalZeroPlayStartMainMenu()
    {
        ApplyPlayStartScene();
        EnsureMainMenuIndexZero();
    }

    // Sets EditorSceneManager.playModeStartScene to MainMenu.unity.
    private static void ApplyPlayStartScene()
    {
        SceneAsset mainMenu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
        if (mainMenu != null && EditorSceneManager.playModeStartScene != mainMenu)
        {
            EditorSceneManager.playModeStartScene = mainMenu;
        }
    }

    // Moves or adds MainMenu.unity to index 0 (enabled) in Build Settings.
    private static void EnsureMainMenuIndexZero()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath) == null)
        {
            return;
        }

        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        if (current.Length > 0 && current[0].path == MainMenuPath && current[0].enabled)
        {
            return;
        }

        var updated = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuPath, true)
        };

        foreach (EditorBuildSettingsScene scene in current)
        {
            if (scene.path != MainMenuPath)
            {
                updated.Add(scene);
            }
        }

        EditorBuildSettings.scenes = updated.ToArray();
    }
}
