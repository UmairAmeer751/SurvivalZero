// Editor tool (SurvivalZero > Build Step 17).
// Smooths camera follow, adds the top-right gear button, and updates PauseMenu.
using System.IO;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep17Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PauseMenuPath = "Assets/Scenes/PauseMenu.unity";
    private const string GearIconPath = "Assets/UI/GearIcon.png";

    private static readonly Color CardBg = new Color(0.04f, 0.06f, 0.07f, 0.88f);
    private static readonly Color AccentAmber = new Color(0.96f, 0.65f, 0.12f, 1f);

    // Runs the 'SurvivalZero/Build Step 17' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 17")]
    public static void BuildStep17()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        if (!File.Exists(PauseMenuPath))
        {
            Debug.LogError($"PauseMenu.unity not found at '{PauseMenuPath}'.");
            return;
        }

        Sprite gearSprite = EnsureGearIconSprite();
        UpdatePauseMenuScene();
        UpdateLevel01Scene(gearSprite);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 17 complete: Camera follow smoothed (no auto-rotate), top-right gear Settings button added, and PauseMenu updated with Restart Level.");
    }

    // Helper method to update pause menu scene.
    private static void UpdatePauseMenuScene()
    {
        Scene pauseScene = EditorSceneManager.OpenScene(PauseMenuPath, OpenSceneMode.Single);

        PauseMenuController pauseMenu = Object.FindFirstObjectByType<PauseMenuController>();
        if (pauseMenu == null)
        {
            GameObject controllerObj = new GameObject("PauseMenuController");
            pauseMenu = controllerObj.AddComponent<PauseMenuController>();
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("PauseCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        Transform overlayTransform = canvas.transform.Find("OverlayPanel");
        GameObject overlay;
        if (overlayTransform != null)
        {
            overlay = overlayTransform.gameObject;
        }
        else
        {
            overlay = new GameObject("OverlayPanel");
            overlay.transform.SetParent(canvas.transform, false);
            RectTransform overlayRect = overlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            Image overlayImg = overlay.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.65f);
        }

        DestroyChildIfExists(overlay.transform, "PausedText");
        DestroyChildIfExists(overlay.transform, "ResumeButton");
        DestroyChildIfExists(overlay.transform, "RestartLevelButton");
        DestroyChildIfExists(overlay.transform, "MainMenuButton");

        Font font = GetBuiltinFont();
        CreateCenteredText("PausedText", overlay.transform, font, "PAUSED", new Vector2(0f, 110f), 38);
        CreateMenuButton("ResumeButton", overlay.transform, font, "Resume", new Vector2(0f, 30f), pauseMenu.ResumeGame);
        CreateMenuButton("RestartLevelButton", overlay.transform, font, "Restart Level", new Vector2(0f, -40f), pauseMenu.RestartLevel);
        CreateMenuButton("MainMenuButton", overlay.transform, font, "Main Menu", new Vector2(0f, -110f), pauseMenu.ReturnToMainMenu);

        EditorSceneManager.SaveScene(pauseScene, PauseMenuPath);
    }

    // Helper method to update level01 scene.
    private static void UpdateLevel01Scene(Sprite gearSprite)
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        // 1. Configure CinemachineOrbitalFollow so A/D strafing does not auto-rotate the camera
        CinemachineOrbitalFollow orbital = Object.FindFirstObjectByType<CinemachineOrbitalFollow>();
        if (orbital != null)
        {
            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            orbital.TrackerSettings.PositionDamping = new Vector3(0.35f, 0.35f, 0.35f);
            orbital.HorizontalAxis.Recentering.Enabled = false;
            orbital.VerticalAxis.Recentering.Enabled = false;
            EditorUtility.SetDirty(orbital.gameObject);
        }
        else
        {
            Debug.LogWarning("CinemachineOrbitalFollow not found in Level01.");
        }

        // 2. Ensure EventSystem and PauseController exist
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        PauseController pauseController = Object.FindFirstObjectByType<PauseController>();
        if (pauseController == null)
        {
            GameObject pauseObj = new GameObject("PauseController");
            pauseController = pauseObj.AddComponent<PauseController>();
        }

        // 3. Add top-right Gear Settings button and shift HUD card just below it
        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("HUDCanvas not found in Level01.");
            return;
        }

        Transform hudRoot = canvasObj.transform;
        DestroyChildIfExists(hudRoot, "SettingsButton");

        GameObject settingsBtnObj = new GameObject("SettingsButton");
        settingsBtnObj.transform.SetParent(hudRoot, false);
        RectTransform btnRect = settingsBtnObj.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(1f, 1f);
        btnRect.anchorMax = new Vector2(1f, 1f);
        btnRect.pivot = new Vector2(1f, 1f);
        btnRect.anchoredPosition = new Vector2(-28f, -20f);
        btnRect.sizeDelta = new Vector2(48f, 48f);

        Image btnBg = settingsBtnObj.AddComponent<Image>();
        btnBg.color = CardBg;

        Outline btnOutline = settingsBtnObj.AddComponent<Outline>();
        btnOutline.effectColor = new Color(AccentAmber.r, AccentAmber.g, AccentAmber.b, 0.7f);
        btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Button settingsBtn = settingsBtnObj.AddComponent<Button>();
        settingsBtn.targetGraphic = btnBg;
        Navigation nav = settingsBtn.navigation;
        nav.mode = Navigation.Mode.None;
        settingsBtn.navigation = nav;
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, pauseController.TogglePause);

        GameObject iconObj = new GameObject("GearIcon");
        iconObj.transform.SetParent(settingsBtnObj.transform, false);
        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.16f, 0.16f);
        iconRect.anchorMax = new Vector2(0.84f, 0.84f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = gearSprite;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.color = new Color(0.92f, 0.94f, 0.96f, 1f);

        // Shift top-right HUD card(s) just below the gear button
        Transform missionCard = hudRoot.Find("MissionScoreCard");
        if (missionCard != null)
        {
            RectTransform cardRect = missionCard.GetComponent<RectTransform>();
            if (cardRect != null)
            {
                cardRect.anchoredPosition = new Vector2(-28f, -78f);
                EditorUtility.SetDirty(missionCard.gameObject);
            }
        }

        Transform topRightHud = hudRoot.Find("TopRightHUD");
        if (topRightHud != null)
        {
            RectTransform hudCardRect = topRightHud.GetComponent<RectTransform>();
            if (hudCardRect != null)
            {
                hudCardRect.anchoredPosition = new Vector2(-28f, -78f);
                EditorUtility.SetDirty(topRightHud.gameObject);
            }
        }

        Transform endPanel = hudRoot.Find("EndPanel");
        if (endPanel != null)
        {
            endPanel.SetAsLastSibling();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to ensure gear icon sprite.
    private static Sprite EnsureGearIconSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
        {
            AssetDatabase.CreateFolder("Assets", "UI");
        }

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

        const int teeth = 8;
        const float outerR = 54f;
        const float baseR = 40f;
        const float holeR = 17f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float dist = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x);

                // Smooth gear teeth profile
                float wave = Mathf.Cos(angle * teeth);
                float toothFactor = Mathf.SmoothStep(-0.15f, 0.25f, wave);
                float rimR = Mathf.Lerp(baseR, outerR, toothFactor);

                float outerAlpha = Mathf.Clamp01((rimR - dist) * 0.9f + 0.5f);
                float innerAlpha = Mathf.Clamp01((dist - holeR) * 0.9f + 0.5f);
                float alpha = Mathf.Min(outerAlpha, innerAlpha);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        File.WriteAllBytes(GearIconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(GearIconPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(GearIconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(GearIconPath);
    }

    // Helper method to create centered text.
    private static void CreateCenteredText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(460f, 64f);

        Text text = obj.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
    }

    // Helper method to create menu button.
    private static void CreateMenuButton(
        string name,
        Transform parent,
        Font font,
        string label,
        Vector2 anchoredPos,
        UnityEngine.Events.UnityAction onClickAction)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(240f, 52f);

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        UnityEventTools.AddPersistentListener(btn.onClick, onClickAction);

        GameObject textObj = new GameObject(name + "_Text");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.font = font;
        text.text = label;
        text.fontSize = 24;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
    }

    // Helper method to destroy child if exists.
    private static void DestroyChildIfExists(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }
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
