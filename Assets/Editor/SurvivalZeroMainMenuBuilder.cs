// Editor tool (SurvivalZero > Build Zombie Army Main Menu).
// Creates the MainMenu scene diorama, lighting, and menu UI.
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroMainMenuBuilder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";
    private const string MenuMaterialsFolder = "Assets/Materials/MainMenu";
    private const string DioramaRootName = "MainMenuDiorama";

    private static readonly Color TitleRed = new Color(0.86f, 0.11f, 0.09f, 1f);
    private static readonly Color AccentAmber = new Color(0.96f, 0.65f, 0.12f, 1f);
    private static readonly Color FogTeal = new Color(0.05f, 0.11f, 0.13f, 1f);

    // Runs the 'SurvivalZero/Build Zombie Army Main Menu' Editor menu action.
    [MenuItem("SurvivalZero/Build Zombie Army Main Menu")]
    public static void BuildMainMenu()
    {
        if (!File.Exists(MainMenuPath))
        {
            Debug.LogError($"MainMenu.unity not found at '{MainMenuPath}'.");
            return;
        }

        EnsureFolderPath(MenuMaterialsFolder);

        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        EnsureEventSystem();
        MainMenuController menu = EnsureMainMenuController();

        SetupMainMenuAtmosphereAndCamera();
        BuildMenuDiorama();
        BuildMainMenuUI(menu);

        EditorSceneManager.SaveScene(scene, MainMenuPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero: Zombie Army 4 style MainMenu built successfully.");
    }

    // Helper method to ensure event system.
    private static void EnsureEventSystem()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }
    }

    // Helper method to ensure main menu controller.
    private static MainMenuController EnsureMainMenuController()
    {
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

        return menu;
    }

    // Helper method to setup main menu atmosphere and camera.
    private static void SetupMainMenuAtmosphereAndCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        cam.transform.position = new Vector3(-0.6f, 1.35f, -4.6f);
        cam.transform.rotation = Quaternion.Euler(3.5f, 4f, -1.8f);
        cam.fieldOfView = 48f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = FogTeal;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = FogTeal;
        RenderSettings.fogDensity = 0.052f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.08f, 0.14f, 0.16f, 1f);

        Material skyMat = CreateOrUpdateSkyboxMaterial();
        if (skyMat != null)
        {
            RenderSettings.skybox = skyMat;
        }

        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
            {
                light.color = new Color(0.42f, 0.76f, 0.80f, 1f);
                light.intensity = 0.65f;
                light.transform.rotation = Quaternion.Euler(18f, -155f, 0f);
                light.shadows = LightShadows.Soft;
            }
        }
    }

    // Helper method to build menu diorama.
    private static void BuildMenuDiorama()
    {
        GameObject existing = GameObject.Find(DioramaRootName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject root = new GameObject(DioramaRootName);

        Material roadMat = CreateOrLoadUrpMat($"{MenuMaterialsFolder}/Mat_MenuRoad.mat", new Color(0.07f, 0.08f, 0.09f), 0.05f, 0.45f);
        Material groundMat = CreateOrLoadUrpMat($"{MenuMaterialsFolder}/Mat_MenuForestFloor.mat", new Color(0.06f, 0.08f, 0.06f), 0f, 0.12f);
        Material barkMat = CreateOrLoadUrpMat($"{MenuMaterialsFolder}/Mat_MenuDeadTree.mat", new Color(0.05f, 0.05f, 0.05f), 0f, 0.06f);
        Material carBodyMat = CreateOrLoadUrpMat($"{MenuMaterialsFolder}/Mat_MenuCarBody.mat", new Color(0.11f, 0.15f, 0.19f), 0.45f, 0.35f);
        Material tireMat = CreateOrLoadUrpMat($"{MenuMaterialsFolder}/Mat_MenuTire.mat", new Color(0.04f, 0.04f, 0.04f), 0.05f, 0.15f);
        Material headlightMat = CreateOrLoadEmissiveMat($"{MenuMaterialsFolder}/Mat_MenuHeadlight.mat", Color.white, new Color(0.95f, 0.96f, 0.88f) * 4.5f);

        // Ground & muddy road
        CreatePrimitiveProp("ForestFloor", PrimitiveType.Cube, root.transform,
            new Vector3(0f, -0.5f, 18f), Quaternion.identity, new Vector3(60f, 1f, 70f), groundMat);

        CreatePrimitiveProp("MuddyRoad", PrimitiveType.Cube, root.transform,
            new Vector3(-0.3f, -0.47f, 18f), Quaternion.Euler(0f, 3f, 0f), new Vector3(4.2f, 1f, 70f), roadMat);

        // Dramatic cyan moonlight backlight behind the road/zombie
        CreatePointLight("MoonlightGlow", root.transform, new Vector3(-0.2f, 3.8f, 13f), new Color(0.45f, 0.88f, 0.92f), 28f, 26f);
        CreatePointLight("ForegroundRimLight", root.transform, new Vector3(-1.4f, 2.6f, 2.2f), new Color(0.50f, 0.85f, 0.90f), 11f, 10f);

        // Twisted dead trees framing the scene
        CreateDeadTree(root.transform, new Vector3(-3.8f, 0f, 4.5f), 1.15f, -12f, barkMat);
        CreateDeadTree(root.transform, new Vector3(-5.2f, 0f, 11.5f), 1.35f, 8f, barkMat);
        CreateDeadTree(root.transform, new Vector3(-2.6f, 0f, 18f), 1.0f, -6f, barkMat);
        CreateDeadTree(root.transform, new Vector3(4.8f, 0f, 7.5f), 1.25f, 14f, barkMat);
        CreateDeadTree(root.transform, new Vector3(3.4f, 0f, 14.5f), 1.1f, -10f, barkMat);
        CreateDeadTree(root.transform, new Vector3(5.8f, 0f, 2.0f), 1.4f, 5f, barkMat);

        // Wrecked car/van on the right with glowing headlights
        BuildWreckedCarWithHeadlights(root.transform, new Vector3(4.2f, 0f, 3.6f), Quaternion.Euler(0f, -128f, 0f), carBodyMat, tireMat, headlightMat);

        // Foreground & distant zombies
        SpawnMenuZombie(root.transform, "ForegroundZombie", new Vector3(0.75f, 0f, -1.05f), Quaternion.Euler(0f, 162f, 0f), 1.05f);
        SpawnMenuZombie(root.transform, "MidgroundZombie", new Vector3(-1.15f, 0f, 5.8f), Quaternion.Euler(0f, 175f, 0f), 1f);
        SpawnMenuZombie(root.transform, "DistantZombie", new Vector3(0.35f, 0f, 11.2f), Quaternion.Euler(0f, -168f, 0f), 1f);
    }

    // Helper method to create dead tree.
    private static void CreateDeadTree(Transform parent, Vector3 pos, float scale, float leanZ, Material barkMat)
    {
        GameObject tree = new GameObject("DeadTree");
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;
        tree.transform.rotation = Quaternion.Euler(0f, pos.z * 27f, leanZ);
        tree.transform.localScale = Vector3.one * scale;

        CreatePrimitiveProp("Trunk", PrimitiveType.Cylinder, tree.transform,
            new Vector3(0f, 3.2f, 0f), Quaternion.identity, new Vector3(0.45f, 3.4f, 0.45f), barkMat);

        CreatePrimitiveProp("BranchA", PrimitiveType.Cylinder, tree.transform,
            new Vector3(-1.1f, 4.9f, 0.2f), Quaternion.Euler(10f, 0f, 48f), new Vector3(0.22f, 1.8f, 0.22f), barkMat);

        CreatePrimitiveProp("BranchB", PrimitiveType.Cylinder, tree.transform,
            new Vector3(1.0f, 5.3f, -0.3f), Quaternion.Euler(-12f, 0f, -42f), new Vector3(0.18f, 1.6f, 0.18f), barkMat);

        CreatePrimitiveProp("BranchC", PrimitiveType.Cylinder, tree.transform,
            new Vector3(0.3f, 6.2f, 0.5f), Quaternion.Euler(28f, 0f, -18f), new Vector3(0.13f, 1.3f, 0.13f), barkMat);
    }

    // Helper method to build wrecked car with headlights.
    private static void BuildWreckedCarWithHeadlights(
        Transform parent,
        Vector3 pos,
        Quaternion rot,
        Material bodyMat,
        Material tireMat,
        Material headlightMat)
    {
        GameObject car = new GameObject("WreckedCar");
        car.transform.SetParent(parent, false);
        car.transform.position = pos;
        car.transform.rotation = rot;

        CreatePrimitiveProp("Chassis", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.65f, 0f), Quaternion.identity, new Vector3(1.85f, 0.72f, 4.1f), bodyMat);

        CreatePrimitiveProp("Cabin", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 1.25f, -0.25f), Quaternion.identity, new Vector3(1.65f, 0.65f, 2.15f), bodyMat);

        Vector3[] wheelOffsets =
        {
            new Vector3(-0.92f, 0.34f, 1.25f),
            new Vector3(0.92f, 0.34f, 1.25f),
            new Vector3(-0.92f, 0.34f, -1.25f),
            new Vector3(0.92f, 0.34f, -1.25f)
        };

        for (int i = 0; i < wheelOffsets.Length; i++)
        {
            CreatePrimitiveProp($"Wheel_{i}", PrimitiveType.Cylinder, car.transform,
                wheelOffsets[i], Quaternion.Euler(0f, 0f, 90f), new Vector3(0.68f, 0.16f, 0.68f), tireMat);
        }

        Vector3[] lightOffsets =
        {
            new Vector3(-0.62f, 0.68f, 2.06f),
            new Vector3(0.62f, 0.68f, 2.06f)
        };

        for (int i = 0; i < lightOffsets.Length; i++)
        {
            GameObject bulb = CreatePrimitiveProp($"Headlight_{i}", PrimitiveType.Sphere, car.transform,
                lightOffsets[i], Quaternion.identity, new Vector3(0.22f, 0.18f, 0.12f), headlightMat);

            GameObject spotObj = new GameObject($"HeadlightSpot_{i}");
            spotObj.transform.SetParent(bulb.transform, false);
            spotObj.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            spotObj.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);

            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.95f, 0.96f, 0.86f, 1f);
            spot.intensity = 18f;
            spot.range = 16f;
            spot.spotAngle = 52f;
        }
    }

    // Helper method to spawn menu zombie.
    private static void SpawnMenuZombie(Transform parent, string name, Vector3 pos, Quaternion rot, float scale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Zombie prefab not found at '{ZombiePrefabPath}'.");
            return;
        }

        GameObject zombie = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (zombie == null)
        {
            return;
        }

        zombie.name = name;
        zombie.transform.position = pos;
        zombie.transform.rotation = rot;
        zombie.transform.localScale = Vector3.one * scale;

        StripGameplayComponents(zombie);
    }

    // Helper method to strip gameplay components.
    private static void StripGameplayComponents(GameObject obj)
    {
        RemoveIfPresent<ZombieController>(obj);
        RemoveIfPresent<ZombieAttack>(obj);
        RemoveIfPresent<ZombieHealth>(obj);
        RemoveIfPresent<ZombieAudio>(obj);
        RemoveIfPresent<NavMeshAgent>(obj);
        RemoveIfPresent<Collider>(obj);
        RemoveIfPresent<AudioSource>(obj);
    }

    private static void RemoveIfPresent<T>(GameObject obj) where T : Component
    {
        foreach (T comp in obj.GetComponentsInChildren<T>(true))
        {
            Object.DestroyImmediate(comp);
        }
    }

    // Helper method to build main menu ui.
    private static void BuildMainMenuUI(MainMenuController menu)
    {
        GameObject canvasObj = GameObject.Find("MainMenuCanvas");
        if (canvasObj == null)
        {
            canvasObj = new GameObject("MainMenuCanvas");
            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
        }
        else
        {
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
        }

        for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(canvasObj.transform.GetChild(i).gameObject);
        }

        Font font = GetBuiltinFont();
        Transform root = canvasObj.transform;

        // Left dark backdrop strip for crisp readability
        CreatePanel("LeftBackdrop", root, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(480f, 0f), new Color(0.02f, 0.03f, 0.04f, 0.52f));

        // Top-left title block (Zombie Army 4 style)
        CreateTitleBlock(root, font);

        // Left-side primary menu stack
        Button campaignBtn = CreateMenuRow("CampaignButton", root, font, "CAMPAIGN", new Vector2(72f, 110f), true);
        UnityEventTools.AddPersistentListener(campaignBtn.onClick, menu.PlayLatestUnlockedLevel);

        Button levelsBtn = CreateMenuRow("LevelSelectButton", root, font, "LEVEL SELECT", new Vector2(72f, 52f), false);
        UnityEventTools.AddPersistentListener(levelsBtn.onClick, menu.ToggleLevelSelectPanel);

        Button controlsBtn = CreateMenuRow("ControlsButton", root, font, "CONTROLS", new Vector2(72f, -6f), false);
        UnityEventTools.AddPersistentListener(controlsBtn.onClick, menu.ToggleControlsPanel);

        Button resetBtn = CreateMenuRow("ResetButton", root, font, "RESET PROGRESS", new Vector2(72f, -92f), false);
        UnityEventTools.AddPersistentListener(resetBtn.onClick, menu.ResetProgress);

        Button quitBtn = CreateMenuRow("QuitButton", root, font, "QUIT", new Vector2(72f, -150f), false);
        UnityEventTools.AddPersistentListener(quitBtn.onClick, menu.QuitGame);

        // Top-right survivor status card
        Text unlockedText = CreateTopRightStatusCard(root, font);

        // Bottom-left control hints
        Text hints = CreateUiText("BottomHints", root, font,
            "[CLICK / ENTER] SELECT      [ESC] CLOSE PANEL",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(72f, 34f), new Vector2(700f, 30f),
            16, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.75f, 0.78f, 0.80f, 0.85f));
        hints.raycastTarget = false;

        // Sub-panels (Level Select & Controls)
        GameObject levelPanel = CreateLevelSelectPanel(root, font, menu, out Button[] levelButtons, out Text[] levelLabels);
        GameObject controlsPanel = CreateControlsPanel(root, font, menu);

        // Wire MainMenuController serialized fields
        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("levelSelectPanel").objectReferenceValue = levelPanel;
        so.FindProperty("controlsPanel").objectReferenceValue = controlsPanel;
        so.FindProperty("unlockedStatusText").objectReferenceValue = unlockedText;

        SerializedProperty btnProp = so.FindProperty("levelButtons");
        btnProp.arraySize = LevelData.MaxLevel;
        for (int i = 0; i < LevelData.MaxLevel; i++)
        {
            btnProp.GetArrayElementAtIndex(i).objectReferenceValue = levelButtons[i];
        }

        SerializedProperty lblProp = so.FindProperty("levelLabels");
        lblProp.arraySize = LevelData.MaxLevel;
        for (int i = 0; i < LevelData.MaxLevel; i++)
        {
            lblProp.GetArrayElementAtIndex(i).objectReferenceValue = levelLabels[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Helper method to create title block.
    private static void CreateTitleBlock(Transform root, Font font)
    {
        Text line1 = CreateUiText("TitleLine1", root, font, "SURVIVAL",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(70f, -54f), new Vector2(520f, 92f),
            78, FontStyle.Bold, TextAnchor.MiddleLeft, TitleRed);
        line1.raycastTarget = false;

        Text line2 = CreateUiText("TitleLine2", root, font, "ZERO",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(72f, -132f), new Vector2(360f, 84f),
            72, FontStyle.Bold, TextAnchor.MiddleLeft, TitleRed);
        line2.raycastTarget = false;

        Text subtitle = CreateUiText("TitleSubtitle", root, font, "D E A D   Z O N E",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(76f, -206f), new Vector2(380f, 34f),
            22, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.92f, 0.93f, 0.94f, 0.95f));
        subtitle.raycastTarget = false;

        // Bold white slash accent to echo the "4" slash in the reference
        GameObject slash = CreatePanel("TitleAccentSlash", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(328f, -158f), new Vector2(8f, 92f), new Color(0.96f, 0.96f, 0.96f, 0.95f));
        slash.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
    }

    // Helper method to create menu row.
    private static Button CreateMenuRow(
        string name,
        Transform root,
        Font font,
        string labelText,
        Vector2 anchoredPos,
        bool startSelected)
    {
        GameObject rowObj = new GameObject(name);
        rowObj.transform.SetParent(root, false);

        RectTransform rt = rowObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(350f, 48f);

        Image bg = rowObj.AddComponent<Image>();
        bg.color = startSelected ? new Color(0.96f, 0.96f, 0.96f, 0.98f) : new Color(0.04f, 0.06f, 0.07f, 0.68f);

        Button btn = rowObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;

        // Small amber accent tab on the right edge
        GameObject tabObj = CreatePanel("AccentTab", rowObj.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0f), new Vector2(10f, 48f), AccentAmber);
        tabObj.SetActive(startSelected);

        Text label = CreateUiText("Label", rowObj.transform, font, labelText,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(18f, 0f), new Vector2(-24f, 0f),
            22, FontStyle.Bold, TextAnchor.MiddleLeft,
            startSelected ? new Color(0.08f, 0.09f, 0.10f, 1f) : new Color(0.92f, 0.94f, 0.95f, 1f));
        label.raycastTarget = false;

        MenuButtonHighlight highlight = rowObj.AddComponent<MenuButtonHighlight>();
        SerializedObject hSo = new SerializedObject(highlight);
        hSo.FindProperty("backgroundImage").objectReferenceValue = bg;
        hSo.FindProperty("labelText").objectReferenceValue = label;
        hSo.FindProperty("accentTab").objectReferenceValue = tabObj;
        hSo.FindProperty("startSelected").boolValue = startSelected;
        hSo.ApplyModifiedPropertiesWithoutUndo();

        return btn;
    }

    // Helper method to create top right status card.
    private static Text CreateTopRightStatusCard(Transform root, Font font)
    {
        GameObject card = CreatePanel("SurvivorStatusCard", root,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-48f, -44f), new Vector2(270f, 64f), new Color(0.03f, 0.05f, 0.06f, 0.72f));

        CreatePanel("CardAccent", card.transform,
            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(5f, 0f), AccentAmber);

        CreateUiText("SurvivorName", card.transform, font, "SURVIVOR",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-12f, -8f), new Vector2(-24f, 24f),
            16, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.92f, 0.94f, 0.95f, 1f));

        return CreateUiText("UnlockedStatusText", card.transform, font, "LVL 1 / 5",
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-12f, 8f), new Vector2(-24f, 24f),
            15, FontStyle.Bold, TextAnchor.MiddleRight, AccentAmber);
    }

    // Helper method to create level select panel.
    private static GameObject CreateLevelSelectPanel(
        Transform root,
        Font font,
        MainMenuController menu,
        out Button[] buttons,
        out Text[] labels)
    {
        GameObject panel = CreatePanel("LevelSelectPanel", root,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(160f, 0f), new Vector2(720f, 470f), new Color(0.03f, 0.05f, 0.06f, 0.92f));

        CreatePanel("HeaderBar", panel.transform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 52f), new Color(0.86f, 0.11f, 0.09f, 0.92f));

        CreateUiText("HeaderText", panel.transform, font, "SELECT MISSION",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(20f, -6f), new Vector2(-40f, 40f),
            24, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);

        buttons = new Button[LevelData.MaxLevel];
        labels = new Text[LevelData.MaxLevel];

        for (int i = 0; i < LevelData.MaxLevel; i++)
        {
            int levelNum = i + 1;
            float y = 132f - i * 64f;
            LevelConfig cfg = LevelData.Get(levelNum);
            string text = $"LEVEL {levelNum}  |  ZOMBIES: {cfg.maxZombies}  |  SPD: {cfg.zombieSpeed:0.#}  |  DMG: {cfg.zombieDamage}";

            Button btn = CreateSubPanelButton($"Level{levelNum}Button", panel.transform, font, text,
                new Vector2(0f, y), new Vector2(660f, 50f), out Text lbl);
            UnityEventTools.AddIntPersistentListener(btn.onClick, menu.SelectLevel, levelNum);

            buttons[i] = btn;
            labels[i] = lbl;
        }

        Button closeBtn = CreateSubPanelButton("CloseLevelsButton", panel.transform, font, "CLOSE",
            new Vector2(0f, -195f), new Vector2(200f, 42f), out _);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, menu.CloseSubPanels);

        panel.SetActive(false);
        return panel;
    }

    // Helper method to create controls panel.
    private static GameObject CreateControlsPanel(Transform root, Font font, MainMenuController menu)
    {
        GameObject panel = CreatePanel("ControlsPanel", root,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(160f, 0f), new Vector2(620f, 380f), new Color(0.03f, 0.05f, 0.06f, 0.92f));

        CreatePanel("HeaderBar", panel.transform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 52f), new Color(0.86f, 0.11f, 0.09f, 0.92f));

        CreateUiText("HeaderText", panel.transform, font, "CONTROLS & SURVIVAL",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(20f, -6f), new Vector2(-40f, 40f),
            24, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);

        string body =
            "WASD / ARROWS      MOVE\n" +
            "LEFT SHIFT               SPRINT\n" +
            "SPACE                        JUMP\n" +
            "LEFT CLICK                AXE ATTACK\n" +
            "MOUSE                       ORBIT CAMERA\n" +
            "ESC                            PAUSE GAME";

        CreateUiText("ControlsBody", panel.transform, font, body,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 8f), new Vector2(540f, 220f),
            20, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.90f, 0.92f, 0.93f, 1f));

        Button closeBtn = CreateSubPanelButton("CloseControlsButton", panel.transform, font, "CLOSE",
            new Vector2(0f, -148f), new Vector2(200f, 42f), out _);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, menu.CloseSubPanels);

        panel.SetActive(false);
        return panel;
    }

    // Helper method to create sub panel button.
    private static Button CreateSubPanelButton(
        string name,
        Transform parent,
        Font font,
        string text,
        Vector2 pos,
        Vector2 size,
        out Text label)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.11f, 0.14f, 0.16f, 0.95f);

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.11f, 0.14f, 0.16f, 0.95f);
        colors.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
        colors.pressedColor = AccentAmber;
        colors.disabledColor = new Color(0.06f, 0.07f, 0.08f, 0.55f);
        btn.colors = colors;

        label = CreateUiText("Label", btnObj.transform, font, text,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-24f, 0f),
            18, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        label.raycastTarget = false;

        return btn;
    }

    // Helper method to create panel.
    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        return go;
    }

    // Helper method to create ui text.
    private static Text CreateUiText(
        string name,
        Transform parent,
        Font font,
        string content,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        int fontSize,
        FontStyle fontStyle,
        TextAnchor alignment,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    // Helper method to create primitive prop.
    private static GameObject CreatePrimitiveProp(
        string name,
        PrimitiveType type,
        Transform parent,
        Vector3 localPos,
        Quaternion localRot,
        Vector3 localScale,
        Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        if (mat != null)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        return go;
    }

    // Helper method to create point light.
    private static void CreatePointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    // Helper method to create or update skybox material.
    private static Material CreateOrUpdateSkyboxMaterial()
    {
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader == null)
        {
            return null;
        }

        string path = $"{MenuMaterialsFolder}/Mat_MainMenuSky.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(skyShader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_SkyTint", new Color(0.05f, 0.14f, 0.16f, 1f));
        mat.SetColor("_GroundColor", new Color(0.02f, 0.04f, 0.04f, 1f));
        mat.SetFloat("_Exposure", 0.55f);
        mat.SetFloat("_AtmosphereThickness", 0.65f);
        mat.SetFloat("_SunSize", 0.02f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to create or load urp mat.
    private static Material CreateOrLoadUrpMat(string path, Color color, float metallic, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to create or load emissive mat.
    private static Material CreateOrLoadEmissiveMat(string path, Color baseColor, Color emissionColor)
    {
        Material mat = CreateOrLoadUrpMat(path, baseColor, 0f, 0.8f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissionColor);
        EditorUtility.SetDirty(mat);
        return mat;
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

    // Helper method to ensure folder path.
    private static void EnsureFolderPath(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }
}
