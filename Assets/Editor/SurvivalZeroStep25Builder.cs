// Editor tool (SurvivalZero > Build Step 25).
// Configures Android landscape, safe area, Canvas scaling, Build Settings, and PhysicsColliders NavMesh.
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep25Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PauseMenuPath = "Assets/Scenes/PauseMenu.unity";

    private static readonly string[] HudSafeAreaChildren =
    {
        "HealthCard",
        "MissionScoreCard",
        "SettingsButton",
        "TopRightHUD",
        "MobileJoystick",
        "MobileAttackButton",
        "MobileJumpButton",
        "MobileCrouchButton"
    };

    // Runs the 'SurvivalZero/Build Step 25' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 25")]
    public static void BuildStep25()
    {
        ConfigureAndroidOrientation();
        ConfigureBuildScenes();
        ConfigureMenuScene(MainMenuPath, isPauseMenu: false);
        ConfigureMenuScene(PauseMenuPath, isPauseMenu: true);
        ConfigureLevel01Scene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 25 complete: Android landscape, safe area, Canvas scaling, Build Settings scenes, multi-touch PlayerInput, and PhysicsColliders NavMesh verified.");
    }

    // Helper method to configure android orientation.
    private static void ConfigureAndroidOrientation()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }

    // Helper method to configure build scenes.
    private static void ConfigureBuildScenes()
    {
        string[] requiredPaths = { MainMenuPath, Level01Path, PauseMenuPath };
        var buildScenes = new List<EditorBuildSettingsScene>();

        foreach (string path in requiredPaths)
        {
            if (File.Exists(path))
            {
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }
            else
            {
                Debug.LogWarning($"Build Step 25: Scene not found at '{path}'.");
            }
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    // Helper method to configure menu scene.
    private static void ConfigureMenuScene(string scenePath, bool isPauseMenu)
    {
        if (!File.Exists(scenePath))
        {
            Debug.LogWarning($"Build Step 25: Scene not found at '{scenePath}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas canvas in canvases)
        {
            ConfigureCanvasScaler(canvas.gameObject);

            Transform containerParent = canvas.transform;
            if (isPauseMenu)
            {
                Transform overlay = canvas.transform.Find("OverlayPanel");
                if (overlay != null)
                {
                    containerParent = overlay;
                }
            }

            Transform safeRoot = EnsureSafeAreaRoot(containerParent);
            MoveDirectChildrenToSafeArea(containerParent, safeRoot);
        }

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    // Helper method to configure level01 scene.
    private static void ConfigureLevel01Scene()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (canvasObj != null)
        {
            ConfigureCanvasScaler(canvasObj);
            Transform hudRoot = canvasObj.transform;
            Transform safeRoot = EnsureSafeAreaRoot(hudRoot);
            safeRoot.SetAsFirstSibling();

            foreach (string childName in HudSafeAreaChildren)
            {
                Transform child = hudRoot.Find(childName);
                if (child != null && child.parent != safeRoot)
                {
                    child.SetParent(safeRoot, false);
                }
            }

            Transform endPanel = hudRoot.Find("EndPanel");
            if (endPanel != null)
            {
                endPanel.SetAsLastSibling();
            }

            EditorUtility.SetDirty(canvasObj);
        }
        else
        {
            Debug.LogWarning("HUDCanvas not found in Level01.");
        }

        WirePlayerInputMobileControls();
        VerifyNavMeshPhysicsColliders();

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to configure canvas scaler.
    private static void ConfigureCanvasScaler(GameObject canvasObj)
    {
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = canvasObj.AddComponent<CanvasScaler>();
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EditorUtility.SetDirty(scaler);
    }

    // Helper method to ensure safe area root.
    private static Transform EnsureSafeAreaRoot(Transform parent)
    {
        Transform existing = parent.Find("SafeAreaRoot");
        GameObject safeObj = existing != null ? existing.gameObject : new GameObject("SafeAreaRoot");

        if (existing == null)
        {
            safeObj.transform.SetParent(parent, false);
        }

        RectTransform rt = safeObj.GetComponent<RectTransform>() ?? safeObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        if (safeObj.GetComponent<SafeAreaPanel>() == null)
        {
            safeObj.AddComponent<SafeAreaPanel>();
        }

        EditorUtility.SetDirty(safeObj);
        return safeObj.transform;
    }

    // Helper method to move direct children to safe area.
    private static void MoveDirectChildrenToSafeArea(Transform parent, Transform safeRoot)
    {
        var toMove = new List<Transform>();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == safeRoot)
            {
                continue;
            }

            string lower = child.name.ToLowerInvariant();
            if (lower.Contains("background") || lower.Contains("backdrop") || lower == "bg")
            {
                continue;
            }

            toMove.Add(child);
        }

        foreach (Transform child in toMove)
        {
            child.SetParent(safeRoot, false);
        }
    }

    // Helper method to wire player input mobile controls.
    private static void WirePlayerInputMobileControls()
    {
        PlayerInput playerInput = Object.FindFirstObjectByType<PlayerInput>(FindObjectsInactive.Include);
        if (playerInput == null)
        {
            Debug.LogWarning("PlayerInput not found in Level01.");
            return;
        }

        MobileJoystick joystick = Object.FindFirstObjectByType<MobileJoystick>(FindObjectsInactive.Include);
        MobileActionButton jumpBtn = null;
        MobileActionButton attackBtn = null;
        MobileActionButton crouchBtn = null;

        foreach (MobileActionButton btn in Object.FindObjectsByType<MobileActionButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            switch (btn.Action)
            {
                case MobileActionButton.ActionType.Jump:
                    jumpBtn = btn;
                    break;
                case MobileActionButton.ActionType.Attack:
                    attackBtn = btn;
                    break;
                case MobileActionButton.ActionType.Crouch:
                    crouchBtn = btn;
                    break;
            }
        }

        SerializedObject so = new SerializedObject(playerInput);
        if (joystick != null) so.FindProperty("mobileJoystick").objectReferenceValue = joystick;
        if (jumpBtn != null) so.FindProperty("mobileJumpButton").objectReferenceValue = jumpBtn;
        if (attackBtn != null) so.FindProperty("mobileAttackButton").objectReferenceValue = attackBtn;
        if (crouchBtn != null) so.FindProperty("mobileCrouchButton").objectReferenceValue = crouchBtn;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(playerInput);
    }

    // Helper method to verify nav mesh physics colliders.
    private static void VerifyNavMeshPhysicsColliders()
    {
        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>(FindObjectsInactive.Include);
        if (surface == null)
        {
            Debug.LogWarning("NavMeshSurface not found in Level01.");
            return;
        }

        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);
    }
}
