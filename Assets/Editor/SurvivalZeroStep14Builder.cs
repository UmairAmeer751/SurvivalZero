// Editor tool (SurvivalZero > Build Step 14).
// Sets up 5-level selection, progress saving, and HeartRespawner.
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep14Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level01Path = "Assets/Scenes/Level01.unity";

    // Runs the 'SurvivalZero/Build Step 14' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 14")]
    public static void BuildStep14()
    {
        if (!File.Exists(MainMenuPath) || !File.Exists(Level01Path))
        {
            Debug.LogError("MainMenu.unity or Level01.unity not found.");
            return;
        }

        UpdateMainMenuScene();
        UpdateLevel01Scene();

        EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 14 complete: 5 levels, progress unlock, heart respawner, and menus configured.");
    }

    // Helper method to update main menu scene.
    private static void UpdateMainMenuScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        GameObject controllerObj = GameObject.Find("MainMenuController");
        if (controllerObj == null)
        {
            controllerObj = new GameObject("MainMenuController");
        }
        MainMenuController menu = controllerObj.GetComponent<MainMenuController>();
        if (menu == null)
        {
            menu = controllerObj.AddComponent<MainMenuController>();
        }

        GameObject canvasObj = GameObject.Find("MainMenuCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("MainMenuCanvas not found in MainMenu.");
            return;
        }

        for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(canvasObj.transform.GetChild(i).gameObject);
        }

        Font font = GetBuiltinFont();
        CreateText("TitleText", canvasObj.transform, font, "SURVIVAL ZERO", new Vector2(0f, 250f), new Vector2(600f, 60f), 42);

        Button[] buttons = new Button[LevelData.MaxLevel];
        Text[] labels = new Text[LevelData.MaxLevel];

        for (int i = 0; i < LevelData.MaxLevel; i++)
        {
            int levelNum = i + 1;
            float y = 155f - i * 64f;
            LevelConfig cfg = LevelData.Get(levelNum);
            string text = $"Level {levelNum}  |  Zombies: {cfg.maxZombies}  |  Spawn: {cfg.spawnInterval:0.#}s  |  Speed: {cfg.zombieSpeed:0.#}  |  Dmg: {cfg.zombieDamage}";

            Button btn = CreateButton($"Level{levelNum}Button", canvasObj.transform, font, text, new Vector2(0f, y), new Vector2(640f, 52f), 20, new Color(0.18f, 0.48f, 0.78f, 1f), out Text label);
            UnityEventTools.AddIntPersistentListener(btn.onClick, menu.SelectLevel, levelNum);

            buttons[i] = btn;
            labels[i] = label;
        }

        Button resetBtn = CreateButton("ResetProgressButton", canvasObj.transform, font, "Reset Progress", new Vector2(-130f, -195f), new Vector2(220f, 46f), 20, new Color(0.70f, 0.28f, 0.22f, 1f), out _);
        UnityEventTools.AddPersistentListener(resetBtn.onClick, menu.ResetProgress);

        Button quitBtn = CreateButton("QuitButton", canvasObj.transform, font, "Quit", new Vector2(130f, -195f), new Vector2(220f, 46f), 20, new Color(0.28f, 0.30f, 0.34f, 1f), out _);
        UnityEventTools.AddPersistentListener(quitBtn.onClick, menu.QuitGame);

        SerializedObject so = new SerializedObject(menu);
        SerializedProperty btnProp = so.FindProperty("levelButtons");
        btnProp.arraySize = LevelData.MaxLevel;
        for (int i = 0; i < LevelData.MaxLevel; i++)
        {
            btnProp.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
        }

        SerializedProperty lblProp = so.FindProperty("levelLabels");
        lblProp.arraySize = LevelData.MaxLevel;
        for (int i = 0; i < LevelData.MaxLevel; i++)
        {
            lblProp.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    // Helper method to update level01 scene.
    private static void UpdateLevel01Scene()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject respawnerObj = GameObject.Find("HeartRespawner");
        if (respawnerObj == null)
        {
            respawnerObj = new GameObject("HeartRespawner");
        }
        if (respawnerObj.GetComponent<HeartRespawner>() == null)
        {
            respawnerObj.AddComponent<HeartRespawner>();
        }

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (gm == null || canvasObj == null)
        {
            Debug.LogError("GameManager or HUDCanvas not found in Level01.");
            return;
        }

        Font font = GetBuiltinFont();

        Transform topRightHud = canvasObj.transform.Find("TopRightHUD");
        Text levelText = null;
        if (topRightHud != null)
        {
            Transform existingLevel = topRightHud.Find("LevelText");
            if (existingLevel != null)
            {
                Object.DestroyImmediate(existingLevel.gameObject);
            }

            RectTransform hudRect = topRightHud.GetComponent<RectTransform>();
            hudRect.sizeDelta = new Vector2(260f, 160f);

            levelText = CreateTopRightText("LevelText", topRightHud, font, "Level: 1", new Vector2(0f, -36f), 26);
            RepositionChild(topRightHud, "CoinsText", new Vector2(0f, -72f));
            RepositionChild(topRightHud, "ScoreText", new Vector2(0f, -108f));
        }

        Transform endPanel = canvasObj.transform.Find("EndPanel");
        GameObject nextLevelBtnObj = null;
        if (endPanel != null)
        {
            for (int i = endPanel.childCount - 1; i >= 0; i--)
            {
                Transform child = endPanel.GetChild(i);
                if (child.name != "EndTitleText")
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            RectTransform panelRect = endPanel.GetComponent<RectTransform>();
            panelRect.sizeDelta = new Vector2(400f, 300f);

            Transform titleTr = endPanel.Find("EndTitleText");
            if (titleTr != null)
            {
                titleTr.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 95f);
            }

            Button nextBtn = CreateButton("NextLevelButton", endPanel, font, "Next Level", new Vector2(0f, 25f), new Vector2(220f, 44f), 22, new Color(0.20f, 0.72f, 0.34f, 1f), out _);
            UnityEventTools.AddPersistentListener(nextBtn.onClick, gm.NextLevel);
            nextLevelBtnObj = nextBtn.gameObject;

            Button retryBtn = CreateButton("RetryButton", endPanel, font, "Retry", new Vector2(0f, -32f), new Vector2(220f, 44f), 22, new Color(0.20f, 0.55f, 0.85f, 1f), out _);
            UnityEventTools.AddPersistentListener(retryBtn.onClick, gm.RestartGame);

            Button menuBtn = CreateButton("LevelMenuButton", endPanel, font, "Level Menu", new Vector2(0f, -89f), new Vector2(220f, 44f), 22, new Color(0.35f, 0.38f, 0.42f, 1f), out _);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, gm.GoToLevelMenu);
        }

        SerializedObject so = new SerializedObject(gm);
        if (levelText != null)
        {
            so.FindProperty("levelText").objectReferenceValue = levelText;
        }
        if (nextLevelBtnObj != null)
        {
            so.FindProperty("nextLevelButton").objectReferenceValue = nextLevelBtnObj;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to reposition child.
    private static void RepositionChild(Transform parent, string childName, Vector2 anchoredPos)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            child.GetComponent<RectTransform>().anchoredPosition = anchoredPos;
        }
    }

    // Helper method to create top right text.
    private static Text CreateTopRightText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(260f, 36f);

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleRight;
        txt.color = Color.white;
        return txt;
    }

    // Helper method to create text.
    private static Text CreateText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, Vector2 size, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        return txt;
    }

    // Helper method to create button.
    private static Button CreateButton(string name, Transform parent, Font font, string labelText, Vector2 anchoredPos, Vector2 size, int fontSize, Color bgColor, out Text label)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = btnObj.AddComponent<Button>();

        label = CreateText(name + "_Text", btnObj.transform, font, labelText, Vector2.zero, size - new Vector2(16f, 8f), fontSize);
        return btn;
    }

    // Helper method to get builtin font.
    private static Font GetBuiltinFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
        return font;
    }
}
