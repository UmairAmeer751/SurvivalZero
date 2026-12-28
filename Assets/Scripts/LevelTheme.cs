// Applies the visual theme (sky, sun, fog, tints, props, area banner) for each level.
// Used in Level01 based on LevelData.CurrentLevel.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class LevelTheme : MonoBehaviour
{
    [Header("Level Prop Groups (Index 0 = Level 1 .. Index 4 = Level 5)")]
    [SerializeField] private GameObject[] levelPropGroups = new GameObject[5];

    [Header("Scene References (Auto-found if empty)")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private GameObject destroyedBuildingsRoot;

    private struct ThemeDefinition
    {
        public string areaName;
        public Color skyTint;
        public Color skyGround;
        public float skyExposure;
        public Color sunColor;
        public float sunIntensity;
        public Vector3 sunEuler;
        public Color ambientSky;
        public Color ambientEquator;
        public Color ambientGround;
        public Color fogColor;
        public float fogDensity;
        public Color groundTint;
        public Color buildingTint;
    }

    private static readonly ThemeDefinition[] Themes =
    {
        // L1: Town at day
        new ThemeDefinition
        {
            areaName = "TOWN AT DAY",
            skyTint = new Color(0.45f, 0.72f, 0.95f),
            skyGround = new Color(0.25f, 0.30f, 0.22f),
            skyExposure = 1.15f,
            sunColor = new Color(1.0f, 0.96f, 0.88f),
            sunIntensity = 1.35f,
            sunEuler = new Vector3(48f, -35f, 0f),
            ambientSky = new Color(0.55f, 0.68f, 0.80f),
            ambientEquator = new Color(0.42f, 0.48f, 0.44f),
            ambientGround = new Color(0.24f, 0.26f, 0.20f),
            fogColor = new Color(0.70f, 0.82f, 0.92f),
            fogDensity = 0.005f,
            groundTint = new Color(0.30f, 0.36f, 0.26f),
            buildingTint = new Color(0.58f, 0.56f, 0.52f)
        },
        // L2: Sunset suburbs
        new ThemeDefinition
        {
            areaName = "SUNSET SUBURBS",
            skyTint = new Color(0.85f, 0.42f, 0.22f),
            skyGround = new Color(0.18f, 0.12f, 0.10f),
            skyExposure = 0.95f,
            sunColor = new Color(1.0f, 0.55f, 0.22f),
            sunIntensity = 1.20f,
            sunEuler = new Vector3(16f, -45f, 0f),
            ambientSky = new Color(0.48f, 0.30f, 0.22f),
            ambientEquator = new Color(0.36f, 0.24f, 0.18f),
            ambientGround = new Color(0.18f, 0.13f, 0.10f),
            fogColor = new Color(0.62f, 0.36f, 0.22f),
            fogDensity = 0.011f,
            groundTint = new Color(0.28f, 0.24f, 0.20f),
            buildingTint = new Color(0.52f, 0.42f, 0.36f)
        },
        // L3: Toxic zone
        new ThemeDefinition
        {
            areaName = "TOXIC ZONE",
            skyTint = new Color(0.22f, 0.42f, 0.20f),
            skyGround = new Color(0.08f, 0.14f, 0.08f),
            skyExposure = 0.78f,
            sunColor = new Color(0.68f, 0.88f, 0.55f),
            sunIntensity = 0.95f,
            sunEuler = new Vector3(32f, -30f, 0f),
            ambientSky = new Color(0.24f, 0.38f, 0.22f),
            ambientEquator = new Color(0.18f, 0.28f, 0.16f),
            ambientGround = new Color(0.10f, 0.14f, 0.09f),
            fogColor = new Color(0.18f, 0.34f, 0.16f),
            fogDensity = 0.022f,
            groundTint = new Color(0.18f, 0.24f, 0.16f),
            buildingTint = new Color(0.32f, 0.38f, 0.30f)
        },
        // L4: Snowy ruins
        new ThemeDefinition
        {
            areaName = "SNOWY RUINS",
            skyTint = new Color(0.74f, 0.82f, 0.90f),
            skyGround = new Color(0.55f, 0.60f, 0.65f),
            skyExposure = 1.05f,
            sunColor = new Color(0.88f, 0.94f, 1.0f),
            sunIntensity = 1.15f,
            sunEuler = new Vector3(38f, -25f, 0f),
            ambientSky = new Color(0.62f, 0.70f, 0.78f),
            ambientEquator = new Color(0.52f, 0.58f, 0.64f),
            ambientGround = new Color(0.42f, 0.46f, 0.50f),
            fogColor = new Color(0.76f, 0.82f, 0.88f),
            fogDensity = 0.016f,
            groundTint = new Color(0.82f, 0.86f, 0.90f),
            buildingTint = new Color(0.62f, 0.66f, 0.72f)
        },
        // L5: Burning city at night
        new ThemeDefinition
        {
            areaName = "BURNING CITY",
            skyTint = new Color(0.55f, 0.10f, 0.08f),
            skyGround = new Color(0.08f, 0.02f, 0.02f),
            skyExposure = 0.55f,
            sunColor = new Color(0.75f, 0.25f, 0.22f),
            sunIntensity = 0.60f,
            sunEuler = new Vector3(20f, -140f, 0f),
            ambientSky = new Color(0.24f, 0.09f, 0.08f),
            ambientEquator = new Color(0.18f, 0.07f, 0.06f),
            ambientGround = new Color(0.10f, 0.04f, 0.04f),
            fogColor = new Color(0.22f, 0.06f, 0.05f),
            fogDensity = 0.020f,
            groundTint = new Color(0.14f, 0.12f, 0.12f),
            buildingTint = new Color(0.24f, 0.18f, 0.18f)
        }
    };

    // Picks the current level's theme, applies lighting and props, and shows the area banner.
    private void Start()
    {
        int levelIndex = Mathf.Clamp(LevelData.CurrentLevel, 1, Themes.Length) - 1;
        ThemeDefinition theme = Themes[levelIndex];

        ApplySkyAndAtmosphere(theme);
        ApplyGroundAndBuildingColors(theme);
        ActivatePropGroup(levelIndex);
        StartCoroutine(ShowAreaNameRoutine(theme.areaName));
    }

    // Updates the skybox, directional sun light, ambient light, and fog settings.
    private void ApplySkyAndAtmosphere(ThemeDefinition theme)
    {
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material runtimeSky = RenderSettings.skybox != null && RenderSettings.skybox.shader == skyShader
                ? new Material(RenderSettings.skybox)
                : new Material(skyShader);

            if (runtimeSky.HasProperty("_SkyTint")) runtimeSky.SetColor("_SkyTint", theme.skyTint);
            if (runtimeSky.HasProperty("_GroundColor")) runtimeSky.SetColor("_GroundColor", theme.skyGround);
            if (runtimeSky.HasProperty("_Exposure")) runtimeSky.SetFloat("_Exposure", theme.skyExposure);
            RenderSettings.skybox = runtimeSky;
        }

        if (directionalLight == null)
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    directionalLight = l;
                    break;
                }
            }
        }

        if (directionalLight != null)
        {
            directionalLight.color = theme.sunColor;
            directionalLight.intensity = theme.sunIntensity;
            directionalLight.transform.rotation = Quaternion.Euler(theme.sunEuler);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = theme.ambientSky;
        RenderSettings.ambientEquatorColor = theme.ambientEquator;
        RenderSettings.ambientGroundColor = theme.ambientGround;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = theme.fogColor;
        RenderSettings.fogDensity = theme.fogDensity;
    }

    // Tints ground and building materials to match the level's atmosphere.
    private void ApplyGroundAndBuildingColors(ThemeDefinition theme)
    {
        List<Renderer> groundRenderers = new List<Renderer>();
        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            groundRenderers.AddRange(ground.GetComponentsInChildren<Renderer>(true));
        }

        GameObject town = GameObject.Find("TownDecorations");
        if (town != null)
        {
            foreach (Transform tr in town.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.Contains("Road") || tr.name.Contains("Ground") || tr.name.Contains("Grass"))
                {
                    Renderer r = tr.GetComponent<Renderer>();
                    if (r != null) groundRenderers.Add(r);
                }
            }
        }

        TintRenderers(groundRenderers, theme.groundTint);

        List<Renderer> buildingRenderers = new List<Renderer>();
        if (destroyedBuildingsRoot == null)
        {
            destroyedBuildingsRoot = GameObject.Find("DestroyedBuildingsStep18");
        }

        if (destroyedBuildingsRoot != null)
        {
            foreach (Renderer r in destroyedBuildingsRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.name.Contains("DarkInterior") && !r.gameObject.name.Contains("BoardPlank"))
                {
                    buildingRenderers.Add(r);
                }
            }
        }

        GameObject layoutsRoot = GameObject.Find("LevelLayoutsStep20");
        if (layoutsRoot != null)
        {
            foreach (Renderer r in layoutsRoot.GetComponentsInChildren<Renderer>(false))
            {
                string n = r.gameObject.name;
                if (n.Contains("Wall") || n.Contains("House") || n.Contains("Tower") || n.Contains("Building") || n.Contains("Maze"))
                {
                    buildingRenderers.Add(r);
                }
            }
        }

        string[] wallNames = { "Wall_North", "Wall_South", "Wall_East", "Wall_West", "House_NW", "House_NE", "House_SW", "House_SE" };
        foreach (string wName in wallNames)
        {
            GameObject obj = GameObject.Find(wName);
            if (obj != null)
            {
                Renderer r = obj.GetComponent<Renderer>();
                if (r != null && r.enabled)
                {
                    buildingRenderers.Add(r);
                }
            }
        }

        TintRenderers(buildingRenderers, theme.buildingTint);
    }

    // Applies a color tint to the _BaseColor or _Color property of each renderer.
    private static void TintRenderers(List<Renderer> renderers, Color tint)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material mat = r.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        }
    }

    // Enables only the edge prop group belonging to the active level.
    private void ActivatePropGroup(int activeIndex)
    {
        if (levelPropGroups == null) return;

        for (int i = 0; i < levelPropGroups.Length; i++)
        {
            if (levelPropGroups[i] != null)
            {
                levelPropGroups[i].SetActive(i == activeIndex);
            }
        }
    }

    // Shows the area name banner at the top of the screen for 3 seconds, then fades it out.
    private IEnumerator ShowAreaNameRoutine(string areaName)
    {
        GameObject canvasObj = new GameObject("AreaBannerCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        CanvasGroup cg = canvasObj.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;
        cg.alpha = 1f;

        GameObject panel = new GameObject("AreaBannerPanel");
        panel.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -28f);
        panelRect.sizeDelta = new Vector2(420f, 52f);

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.05f, 0.07f, 0.78f);
        bg.raycastTarget = false;

        GameObject textObj = new GameObject("AreaBannerText");
        textObj.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.font = font;
        text.text = areaName;
        text.fontSize = 24;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.96f, 0.88f, 0.70f, 1f);
        text.raycastTarget = false;

        yield return new WaitForSeconds(3f);

        float fadeTime = 0.5f;
        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Clamp01(1f - elapsed / fadeTime);
            yield return null;
        }

        Destroy(canvasObj);
    }
}
