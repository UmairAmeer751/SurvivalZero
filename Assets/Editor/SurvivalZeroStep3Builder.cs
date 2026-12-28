// Editor tool (SurvivalZero > Build Step 3).
// Creates MainMenu and PauseMenu scenes and adds scenes to Build Settings.
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep3Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PauseMenuPath = "Assets/Scenes/PauseMenu.unity";

    // Runs the 'SurvivalZero/Build Step 3' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 3")]
    public static void BuildStep3()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found. Run SurvivalZero > Build Step 1 and Build Step 2 first.");
            return;
        }

        BuildMainMenuScene();
        BuildPauseMenuScene();
        UpdateLevel01WithPauseController();
        UpdateBuildSettings();

        EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 3 built: MainMenu, PauseMenu, Level01 updated, Build Settings configured.");
    }

    // Helper method to build main menu scene.
    private static void BuildMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.12f, 0.16f);
        camObj.AddComponent<AudioListener>();

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        GameObject controllerObj = new GameObject("MainMenuController");
        MainMenuController menu = controllerObj.AddComponent<MainMenuController>();

        Canvas canvas = CreateCanvas("MainMenuCanvas", 0);
        Font font = GetBuiltinFont();

        CreateCenteredText("TitleText", canvas.transform, font, "SURVIVAL ZERO", new Vector2(0f, 90f), 42);
        CreateButton("PlayButton", canvas.transform, font, "Play", new Vector2(0f, 0f), menu.PlayGame);
        CreateButton("QuitButton", canvas.transform, font, "Quit", new Vector2(0f, -70f), menu.QuitGame);

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    // Helper method to build pause menu scene.
    private static void BuildPauseMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject controllerObj = new GameObject("PauseMenuController");
        PauseMenuController pauseMenu = controllerObj.AddComponent<PauseMenuController>();

        Canvas canvas = CreateCanvas("PauseCanvas", 10);
        Font font = GetBuiltinFont();

        GameObject overlay = new GameObject("OverlayPanel");
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform overlayRect = overlay.AddComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImg = overlay.AddComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 0.65f);

        CreateCenteredText("PausedText", overlay.transform, font, "PAUSED", new Vector2(0f, 80f), 38);
        CreateButton("ResumeButton", overlay.transform, font, "Resume", new Vector2(0f, 0f), pauseMenu.ResumeGame);
        CreateButton("MainMenuButton", overlay.transform, font, "Main Menu", new Vector2(0f, -70f), pauseMenu.ReturnToMainMenu);

        EditorSceneManager.SaveScene(scene, PauseMenuPath);
    }

    // Helper method to update level01 with pause controller.
    private static void UpdateLevel01WithPauseController()
    {
        Scene levelScene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("PauseController");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject pauseObj = new GameObject("PauseController");
        pauseObj.AddComponent<PauseController>();

        EditorSceneManager.SaveScene(levelScene, Level01Path);
    }

    // Helper method to update build settings.
    private static void UpdateBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(Level01Path, true),
            new EditorBuildSettingsScene(PauseMenuPath, true)
        };
    }

    // Helper method to create canvas.
    private static Canvas CreateCanvas(string name, int sortOrder)
    {
        GameObject canvasObj = new GameObject(name);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasObj.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    // Helper method to create centered text.
    private static void CreateCenteredText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(500f, 60f);

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
    }

    // Helper method to create button.
    private static void CreateButton(string name, Transform parent, Font font, string label, Vector2 anchoredPos, UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(220f, 50f);

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.20f, 0.55f, 0.85f, 1f);

        Button btn = btnObj.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(btn.onClick, onClick);

        CreateCenteredText(name + "_Text", btnObj.transform, font, label, Vector2.zero, 24);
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
