// Editor tool (SurvivalZero > Build Step 2).
// Sets up basic HUD, camera, and core gameplay references in Level01.
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep2Builder
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";

    // Runs the 'SurvivalZero/Build Step 2' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 2")]
    public static void BuildStep2()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Level01.unity not found. Run SurvivalZero > Build Step 1 first.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        DestroyIfExists("GameManager");
        DestroyIfExists("Step2_Pickups");
        DestroyIfExists("ExitGate");
        DestroyIfExists("HUDCanvas");
        DestroyIfExists("EventSystem");

        SetupPlayerHealth();
        SetupZombieAttackOnPrefab();

        Material supplyMat = CreateOrLoadMaterial("Mat_Supply", new Color(0.95f, 0.80f, 0.15f));
        Material medkitMat = CreateOrLoadMaterial("Mat_Medkit", new Color(0.85f, 0.20f, 0.20f));
        Material exitMat = CreateOrLoadMaterial("Mat_ExitGate", new Color(0.15f, 0.85f, 0.85f));

        CreatePickups(supplyMat, medkitMat);
        CreateExitGate(exitMat);

        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();

        CreateHUD(gm);
        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 2 added and saved to " + ScenePath);
    }

    // Helper method to setup player health.
    private static void SetupPlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = GameObject.Find("Player");
        }

        if (player != null && player.GetComponent<PlayerHealth>() == null)
        {
            player.AddComponent<PlayerHealth>();
        }
    }

    // Helper method to setup zombie attack on prefab.
    private static void SetupZombieAttackOnPrefab()
    {
        if (!File.Exists(ZombiePrefabPath))
        {
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);
        if (root.GetComponent<ZombieAttack>() == null)
        {
            root.AddComponent<ZombieAttack>();
            PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Helper method to create pickups.
    private static void CreatePickups(Material supplyMat, Material medkitMat)
    {
        GameObject root = new GameObject("Step2_Pickups");

        Vector3[] supplyPositions =
        {
            new Vector3(-6f, 0.5f, 6f),
            new Vector3(8f, 0.5f, 7f),
            new Vector3(-8f, 0.5f, -8f),
            new Vector3(12f, 3.0f, -10f),
            new Vector3(0f, 0.5f, 16f)
        };

        for (int i = 0; i < supplyPositions.Length; i++)
        {
            GameObject supply = GameObject.CreatePrimitive(PrimitiveType.Cube);
            supply.name = $"Supply_{i + 1}";
            supply.transform.SetParent(root.transform);
            supply.transform.position = supplyPositions[i];
            supply.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            supply.GetComponent<BoxCollider>().isTrigger = true;
            supply.GetComponent<MeshRenderer>().sharedMaterial = supplyMat;
            supply.AddComponent<SupplyPickup>();
        }

        Vector3[] medkitPositions =
        {
            new Vector3(5f, 0.4f, -3f),
            new Vector3(-12f, 0.4f, 2f)
        };

        for (int i = 0; i < medkitPositions.Length; i++)
        {
            GameObject medkit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            medkit.name = $"Medkit_{i + 1}";
            medkit.transform.SetParent(root.transform);
            medkit.transform.position = medkitPositions[i];
            medkit.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            medkit.GetComponent<BoxCollider>().isTrigger = true;
            medkit.GetComponent<MeshRenderer>().sharedMaterial = medkitMat;
            medkit.AddComponent<MedkitPickup>();
        }
    }

    // Helper method to create exit gate.
    private static void CreateExitGate(Material exitMat)
    {
        GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gate.name = "ExitGate";
        gate.transform.position = new Vector3(0f, 1.5f, 24f);
        gate.transform.localScale = new Vector3(4f, 3f, 2f);
        gate.GetComponent<BoxCollider>().isTrigger = true;
        gate.GetComponent<MeshRenderer>().sharedMaterial = exitMat;
        gate.AddComponent<ExitGate>();
    }

    // Helper method to create hud.
    private static void CreateHUD(GameManager gm)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        GameObject canvasObj = new GameObject("HUDCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasObj.AddComponent<GraphicRaycaster>();

        Text healthText = CreateText("HealthText", canvasObj.transform, font, "Health: 100", new Vector2(20f, -20f), TextAnchor.UpperLeft, 24);
        Text suppliesText = CreateText("SuppliesText", canvasObj.transform, font, "Supplies: 0 / 5", new Vector2(20f, -52f), TextAnchor.UpperLeft, 24);
        Text scoreText = CreateText("ScoreText", canvasObj.transform, font, "Score: 0", new Vector2(20f, -84f), TextAnchor.UpperLeft, 24);

        GameObject panelObj = new GameObject("EndPanel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(360f, 200f);
        Image panelImg = panelObj.AddComponent<Image>();
        panelImg.color = new Color(0f, 0f, 0f, 0.8f);

        Text endTitle = CreateCenteredText("EndTitleText", panelObj.transform, font, "GAME OVER", new Vector2(0f, 40f), 32);

        GameObject btnObj = new GameObject("RestartButton");
        btnObj.transform.SetParent(panelObj.transform, false);
        RectTransform btnRect = btnObj.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.5f);
        btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = new Vector2(0f, -35f);
        btnRect.sizeDelta = new Vector2(180f, 48f);

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 0.9f, 1f);
        Button btn = btnObj.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(btn.onClick, gm.RestartGame);

        CreateCenteredText("RestartText", btnObj.transform, font, "Restart", Vector2.zero, 22);

        panelObj.SetActive(false);

        SerializedObject so = new SerializedObject(gm);
        so.FindProperty("healthText").objectReferenceValue = healthText;
        so.FindProperty("suppliesText").objectReferenceValue = suppliesText;
        so.FindProperty("scoreText").objectReferenceValue = scoreText;
        so.FindProperty("endPanel").objectReferenceValue = panelObj;
        so.FindProperty("endTitleText").objectReferenceValue = endTitle;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Helper method to create text.
    private static Text CreateText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, TextAnchor alignment, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(300f, 34f);

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = alignment;
        txt.color = Color.white;
        return txt;
    }

    // Helper method to create centered text.
    private static Text CreateCenteredText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(320f, 50f);

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        return txt;
    }

    // Helper method to create event system.
    private static void CreateEventSystem()
    {
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();
    }

    // Helper method to create or load material.
    private static Material CreateOrLoadMaterial(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        string path = $"Assets/Materials/{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.color = color;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Helper method to destroy if exists.
    private static void DestroyIfExists(string objectName)
    {
        GameObject existing = GameObject.Find(objectName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }
    }
}
