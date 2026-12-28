// Editor tool (SurvivalZero > Upgrade Health & Score HUD / Add Mobile Controls).
// Builds the health/score HUD cards, mobile joystick, and Jump/Attack buttons.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroHudUpgrade
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";

    private static readonly Color CardBg = new Color(0.04f, 0.06f, 0.07f, 0.84f);
    private static readonly Color AccentRed = new Color(0.86f, 0.11f, 0.09f, 1f);
    private static readonly Color AccentAmber = new Color(0.96f, 0.65f, 0.12f, 1f);
    private static readonly Color BarTrackColor = new Color(0.10f, 0.12f, 0.14f, 0.95f);
    private static readonly Color CoinGold = new Color(1.0f, 0.82f, 0.32f, 1f);

    // Runs the 'SurvivalZero/Upgrade Health & Score HUD' Editor menu action.
    [MenuItem("SurvivalZero/Upgrade Health & Score HUD")]
    public static void UpgradeHud()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (gm == null || canvasObj == null)
        {
            Debug.LogError("GameManager or HUDCanvas not found in Level01.");
            return;
        }

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        DestroyIfExists(canvasObj.transform, "TopRightHUD");
        DestroyIfExists(canvasObj.transform, "HealthCard");
        DestroyIfExists(canvasObj.transform, "MissionScoreCard");
        DestroyIfExists(canvasObj.transform, "SuppliesText");
        DestroyIfExists(canvasObj.transform, "ScoreText");

        Font font = GetBuiltinFont();
        Transform root = canvasObj.transform;

        // Top-Left Tactical Health Card
        GameObject healthCard = CreatePanel("HealthCard", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(28f, -24f), new Vector2(360f, 82f), CardBg);

        CreatePanel("LeftAccent", healthCard.transform,
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(6f, 0f), AccentRed);

        CreateStyledText("HealthLabel", healthCard.transform, font, "SURVIVOR HP",
            new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -10f), new Vector2(180f, 26f),
            16, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.78f, 0.82f, 0.85f, 1f));

        Text healthText = CreateStyledText("HealthValueText", healthCard.transform, font, "100 / 100",
            new Vector2(0.4f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-14f, -10f), new Vector2(140f, 26f),
            18, FontStyle.Bold, TextAnchor.MiddleRight, Color.white);

        GameObject barTrack = CreatePanel("HealthBarTrack", healthCard.transform,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(3f, 14f), new Vector2(-34f, 22f), BarTrackColor);

        Outline trackOutline = barTrack.AddComponent<Outline>();
        trackOutline.effectColor = new Color(1f, 1f, 1f, 0.14f);
        trackOutline.effectDistance = new Vector2(1f, -1f);

        GameObject fillObj = CreatePanel("HealthFill", barTrack.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-4f, -4f), new Color(0.18f, 0.80f, 0.44f, 1f));

        Image fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = CreateWhiteSprite();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;

        // Top-Right Mission & Score Card
        GameObject scoreCard = CreatePanel("MissionScoreCard", root,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-28f, -24f), new Vector2(280f, 118f), CardBg);

        CreatePanel("RightAccent", scoreCard.transform,
            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(6f, 0f), AccentAmber);

        Text levelText = CreateStyledText("LevelText", scoreCard.transform, font, "Level: 1",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-8f, -10f), new Vector2(-28f, 30f),
            20, FontStyle.Bold, TextAnchor.MiddleRight, AccentAmber);

        CreatePanel("Divider", scoreCard.transform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-4f, -44f), new Vector2(-32f, 1.5f), new Color(1f, 1f, 1f, 0.14f));

        Text suppliesText = CreateStyledText("SuppliesText", scoreCard.transform, font, "Coins: 0 / 5",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-8f, -50f), new Vector2(-28f, 28f),
            20, FontStyle.Bold, TextAnchor.MiddleRight, CoinGold);

        Text scoreText = CreateStyledText("ScoreText", scoreCard.transform, font, "Score: 0",
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-8f, -82f), new Vector2(-28f, 28f),
            19, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.92f, 0.94f, 0.96f, 1f));

        // Keep EndPanel rendered on top
        Transform endPanel = root.Find("EndPanel");
        if (endPanel != null)
        {
            endPanel.SetAsLastSibling();
        }

        CreateMobileJoystick(root);
        CreateMobileActionButtons(root, font);

        // Wire GameManager serialized UI fields
        SerializedObject so = new SerializedObject(gm);
        so.FindProperty("healthFillImage").objectReferenceValue = fillImg;
        so.FindProperty("healthText").objectReferenceValue = healthText;
        so.FindProperty("levelText").objectReferenceValue = levelText;
        so.FindProperty("suppliesText").objectReferenceValue = suppliesText;
        so.FindProperty("scoreText").objectReferenceValue = scoreText;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero: Health and Score HUD upgraded.");
    }

    // Runs the 'SurvivalZero/Add Mobile Controls (Joystick + Jump/Attack)' Editor menu action.
    [MenuItem("SurvivalZero/Add Mobile Controls (Joystick + Jump/Attack)")]
    public static void AddMobileJoystickOnly()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("HUDCanvas not found in Level01.");
            return;
        }

        CreateMobileJoystick(canvasObj.transform);
        CreateMobileActionButtons(canvasObj.transform, GetBuiltinFont());
        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        Debug.Log("SurvivalZero: Mobile-only joystick, Jump, and Attack buttons added to HUDCanvas.");
    }

    // Helper method to create mobile action buttons.
    private static void CreateMobileActionButtons(Transform root, Font font)
    {
        DestroyIfExists(root, "MobileAttackButton");
        DestroyIfExists(root, "MobileJumpButton");

        MobileActionButton attackBtn = CreateRoundActionButton(
            "MobileAttackButton",
            root,
            font,
            "ATTACK",
            new Vector2(-130f, 145f),
            new Vector2(118f, 118f),
            new Color(0.86f, 0.11f, 0.09f, 0.85f),
            new Color(1f, 0.45f, 0.40f, 0.9f),
            18,
            MobileActionButton.ActionType.Attack);

        MobileActionButton jumpBtn = CreateRoundActionButton(
            "MobileJumpButton",
            root,
            font,
            "JUMP",
            new Vector2(-275f, 115f),
            new Vector2(92f, 92f),
            new Color(0.14f, 0.18f, 0.22f, 0.85f),
            AccentAmber,
            16,
            MobileActionButton.ActionType.Jump);

        PlayerInput playerInput = Object.FindFirstObjectByType<PlayerInput>();
        if (playerInput != null)
        {
            SerializedObject pSo = new SerializedObject(playerInput);
            pSo.FindProperty("mobileAttackButton").objectReferenceValue = attackBtn;
            pSo.FindProperty("mobileJumpButton").objectReferenceValue = jumpBtn;
            pSo.ApplyModifiedPropertiesWithoutUndo();
        }

        Transform endPanel = root.Find("EndPanel");
        if (endPanel != null)
        {
            endPanel.SetAsLastSibling();
        }
    }

    // Helper method to create round action button.
    private static MobileActionButton CreateRoundActionButton(
        string name,
        Transform root,
        Font font,
        string labelText,
        Vector2 anchoredPos,
        Vector2 size,
        Color fillColor,
        Color borderColor,
        int fontSize,
        MobileActionButton.ActionType actionType)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(root, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.sprite = CreateCircleSprite($"Tex_{name}.png", 128, Color.white, borderColor);
        img.color = fillColor;

        CreateStyledText("Label", btnObj.transform, font, labelText,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

        MobileActionButton actionBtn = btnObj.AddComponent<MobileActionButton>();
        SerializedObject so = new SerializedObject(actionBtn);
        so.FindProperty("actionType").enumValueIndex = (int)actionType;
        so.FindProperty("buttonImage").objectReferenceValue = img;
        so.ApplyModifiedPropertiesWithoutUndo();

        return actionBtn;
    }

    // Helper method to create mobile joystick.
    private static void CreateMobileJoystick(Transform root)
    {
        DestroyIfExists(root, "MobileJoystick");

        GameObject padObj = new GameObject("MobileJoystick");
        padObj.transform.SetParent(root, false);

        RectTransform padRt = padObj.AddComponent<RectTransform>();
        padRt.anchorMin = new Vector2(0f, 0f);
        padRt.anchorMax = new Vector2(0f, 0f);
        padRt.pivot = new Vector2(0.5f, 0.5f);
        padRt.anchoredPosition = new Vector2(150f, 150f);
        padRt.sizeDelta = new Vector2(190f, 190f);

        Image padImg = padObj.AddComponent<Image>();
        padImg.sprite = CreateCircleSprite("Tex_JoystickPad.png", 128, new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.40f));
        padImg.color = Color.white;

        // Inner run-threshold ring (68% of radius)
        GameObject thresholdObj = new GameObject("RunThresholdRing");
        thresholdObj.transform.SetParent(padObj.transform, false);
        RectTransform thresholdRt = thresholdObj.AddComponent<RectTransform>();
        thresholdRt.anchorMin = new Vector2(0.5f, 0.5f);
        thresholdRt.anchorMax = new Vector2(0.5f, 0.5f);
        thresholdRt.pivot = new Vector2(0.5f, 0.5f);
        thresholdRt.anchoredPosition = Vector2.zero;
        thresholdRt.sizeDelta = new Vector2(130f, 130f);

        Image thresholdImg = thresholdObj.AddComponent<Image>();
        thresholdImg.sprite = CreateCircleSprite("Tex_JoystickThreshold.png", 128, new Color(0f, 0f, 0f, 0f), new Color(0.96f, 0.65f, 0.12f, 0.35f));
        thresholdImg.raycastTarget = false;

        // Draggable knob
        GameObject handleObj = new GameObject("JoystickHandle");
        handleObj.transform.SetParent(padObj.transform, false);
        RectTransform handleRt = handleObj.AddComponent<RectTransform>();
        handleRt.anchorMin = new Vector2(0.5f, 0.5f);
        handleRt.anchorMax = new Vector2(0.5f, 0.5f);
        handleRt.pivot = new Vector2(0.5f, 0.5f);
        handleRt.anchoredPosition = Vector2.zero;
        handleRt.sizeDelta = new Vector2(68f, 68f);

        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.sprite = CreateCircleSprite("Tex_JoystickHandle.png", 64, Color.white, Color.white);
        handleImg.color = new Color(0.92f, 0.94f, 0.96f, 0.92f);
        handleImg.raycastTarget = false;

        MobileJoystick joystick = padObj.AddComponent<MobileJoystick>();
        SerializedObject jSo = new SerializedObject(joystick);
        jSo.FindProperty("backgroundRect").objectReferenceValue = padRt;
        jSo.FindProperty("handleRect").objectReferenceValue = handleRt;
        jSo.FindProperty("handleImage").objectReferenceValue = handleImg;
        jSo.ApplyModifiedPropertiesWithoutUndo();

        Transform endPanel = root.Find("EndPanel");
        if (endPanel != null)
        {
            endPanel.SetAsLastSibling();
        }
    }

    // Helper method to create circle sprite.
    private static Sprite CreateCircleSprite(string fileName, int size, Color fill, Color border)
    {
        const string uiTexFolder = "Assets/Textures/UI";
        if (!Directory.Exists(uiTexFolder))
        {
            Directory.CreateDirectory(uiTexFolder);
        }

        string assetPath = $"{uiTexFolder}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;
        float innerRadius = radius - 3f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (dist > radius)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else if (dist >= innerRadius)
                {
                    tex.SetPixel(x, y, border);
                }
                else
                {
                    tex.SetPixel(x, y, fill);
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    // Helper method to create white sprite.
    private static Sprite CreateWhiteSprite()
    {
        Texture2D tex = Texture2D.whiteTexture;
        return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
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

    // Helper method to create styled text.
    private static Text CreateStyledText(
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
        FontStyle style,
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
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        return text;
    }

    // Helper method to destroy if exists.
    private static void DestroyIfExists(Transform parent, string childName)
    {
        Transform existing = parent.Find(childName);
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
