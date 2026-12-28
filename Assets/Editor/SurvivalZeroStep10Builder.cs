// Editor tool (SurvivalZero > Build Step 10).
// Builds the top-right HUD with health bar, coins, and score text.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep10Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";

    // Runs the 'SurvivalZero/Build Step 10' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 10")]
    public static void BuildStep10()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("HUDCanvas not found in Level01.");
            return;
        }

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = canvasObj.AddComponent<CanvasScaler>();
        }
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        DestroyChildIfExists(canvasObj.transform, "HealthText");
        DestroyChildIfExists(canvasObj.transform, "SuppliesText");
        DestroyChildIfExists(canvasObj.transform, "ScoreText");
        DestroyChildIfExists(canvasObj.transform, "TopRightHUD");

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (uiSprite == null)
        {
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        }

        GameObject hudRoot = new GameObject("TopRightHUD");
        hudRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform hudRect = hudRoot.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(1f, 1f);
        hudRect.anchorMax = new Vector2(1f, 1f);
        hudRect.pivot = new Vector2(1f, 1f);
        hudRect.anchoredPosition = new Vector2(-20f, -20f);
        hudRect.sizeDelta = new Vector2(260f, 120f);

        GameObject bgObj = new GameObject("HealthBarBG");
        bgObj.transform.SetParent(hudRoot.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(1f, 1f);
        bgRect.anchorMax = new Vector2(1f, 1f);
        bgRect.pivot = new Vector2(1f, 1f);
        bgRect.anchoredPosition = Vector2.zero;
        bgRect.sizeDelta = new Vector2(240f, 28f);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = uiSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.12f, 0.12f, 0.14f, 0.90f);

        GameObject fillObj = new GameObject("HealthBarFill");
        fillObj.transform.SetParent(bgObj.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = uiSprite;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;
        fillImg.color = new Color(0.20f, 0.80f, 0.28f, 1f);

        Text coinsText = CreateRightAlignedText("CoinsText", hudRoot.transform, font, "Coins: 0 / 5", new Vector2(0f, -38f), 28);
        Text scoreText = CreateRightAlignedText("ScoreText", hudRoot.transform, font, "Score: 0", new Vector2(0f, -74f), 28);

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("healthFillImage").objectReferenceValue = fillImg;
            so.FindProperty("healthText").objectReferenceValue = null;
            so.FindProperty("suppliesText").objectReferenceValue = coinsText;
            so.FindProperty("scoreText").objectReferenceValue = scoreText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 10 complete: Top-right HUD with Health Bar, Coins, and Score saved.");
    }

    // Helper method to create right aligned text.
    private static Text CreateRightAlignedText(string name, Transform parent, Font font, string content, Vector2 anchoredPos, int fontSize)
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

    // Helper method to destroy child if exists.
    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            Object.DestroyImmediate(child.gameObject);
        }
    }
}
