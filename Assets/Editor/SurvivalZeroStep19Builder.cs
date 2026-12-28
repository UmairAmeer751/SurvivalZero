// Editor tool (SurvivalZero > Build Step 19).
// Removes buried MainMenu zombies and adds 5-level theme prop groups in Level01.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep19Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string MatFolder = "Assets/Materials/Step19";

    // Runs the 'SurvivalZero/Build Step 19' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 19")]
    public static void BuildStep19()
    {
        if (!File.Exists(MainMenuPath))
        {
            Debug.LogError($"MainMenu.unity not found at '{MainMenuPath}'.");
            return;
        }

        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Step19");

        int removedZombies = CleanBuriedMainMenuZombies();
        SetupLevel01Themes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SurvivalZero Step 19 complete: Removed {removedZombies} buried MainMenu zombie(s), and configured 5-level LevelTheme + edge prop groups in Level01.");
    }

    // -------------------------------------------------------------------------
    // 1. MAIN MENU: REMOVE ANY ZOMBIE PARTLY BELOW GROUND
    // -------------------------------------------------------------------------
    private static int CleanBuriedMainMenuZombies()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        List<GameObject> candidates = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name.IndexOf("Zombie", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                // Only collect top-most zombie root objects (skip nested children of a zombie)
                bool hasZombieParent = false;
                Transform p = go.transform.parent;
                while (p != null)
                {
                    if (p.name.IndexOf("Zombie", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hasZombieParent = true;
                        break;
                    }
                    p = p.parent;
                }

                if (!hasZombieParent)
                {
                    candidates.Add(go);
                }
            }
        }

        int removed = 0;
        foreach (GameObject zombie in candidates)
        {
            if (zombie == null) continue;

            bool hasBounds = false;
            float minY = float.MaxValue;

            foreach (Renderer r in zombie.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                if (!hasBounds)
                {
                    minY = r.bounds.min.y;
                    hasBounds = true;
                }
                else
                {
                    minY = Mathf.Min(minY, r.bounds.min.y);
                }
            }

            Transform visual = zombie.transform.Find("Visual");
            float visualY = visual != null ? visual.position.y : zombie.transform.position.y;

            bool isBelowGround = hasBounds ? (minY < -0.05f) : (visualY < -0.05f);
            if (isBelowGround)
            {
                Object.DestroyImmediate(zombie);
                removed++;
            }
        }

        EditorSceneManager.SaveScene(scene, MainMenuPath);
        return removed;
    }

    // -------------------------------------------------------------------------
    // 2. LEVEL 01: 5-LEVEL THEME PROP GROUPS (NO COLLIDERS, EDGES ONLY)
    // -------------------------------------------------------------------------
    private static void SetupLevel01Themes()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        DestroyIfExists("LevelThemesStep19");
        foreach (LevelTheme oldTheme in Object.FindObjectsByType<LevelTheme>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(oldTheme);
        }

        GameObject root = new GameObject("LevelThemesStep19");
        LevelTheme levelTheme = root.AddComponent<LevelTheme>();

        GameObject[] groups = new GameObject[5];
        groups[0] = BuildL1TownDayProps(root.transform);
        groups[1] = BuildL2SunsetSuburbsProps(root.transform);
        groups[2] = BuildL3ToxicZoneProps(root.transform);
        groups[3] = BuildL4SnowyRuinsProps(root.transform);
        groups[4] = BuildL5BurningCityProps(root.transform);

        for (int i = 0; i < groups.Length; i++)
        {
            groups[i].SetActive(i == 0);
        }

        Light dirLight = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                dirLight = l;
                break;
            }
        }

        SerializedObject so = new SerializedObject(levelTheme);
        SerializedProperty propGroups = so.FindProperty("levelPropGroups");
        propGroups.arraySize = 5;
        for (int i = 0; i < 5; i++)
        {
            propGroups.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
        }
        so.FindProperty("directionalLight").objectReferenceValue = dirLight;
        so.FindProperty("destroyedBuildingsRoot").objectReferenceValue = GameObject.Find("DestroyedBuildingsStep18");
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to build l1 town day props.
    private static GameObject BuildL1TownDayProps(Transform parent)
    {
        GameObject group = new GameObject("ThemeProps_L1_TownDay");
        group.transform.SetParent(parent, false);

        Material hedgeMat = CreateUrpMat($"{MatFolder}/Mat_T1GreenHedge.mat", new Color(0.16f, 0.44f, 0.18f), 0f, 0.12f);
        Material brightLeafMat = CreateUrpMat($"{MatFolder}/Mat_T1LeafBright.mat", new Color(0.24f, 0.54f, 0.20f), 0f, 0.15f);

        Vector3[] edgeSpots =
        {
            new Vector3(-25f, 0.45f, 12f), new Vector3(-25f, 0.45f, -10f),
            new Vector3(25f, 0.45f, 12f), new Vector3(25f, 0.45f, -10f),
            new Vector3(-12f, 0.45f, 25f), new Vector3(12f, 0.45f, 25f),
            new Vector3(-12f, 0.45f, -25f), new Vector3(12f, 0.45f, -25f)
        };

        for (int i = 0; i < edgeSpots.Length; i++)
        {
            Vector3 p = edgeSpots[i];
            CreateNoCol(PrimitiveType.Sphere, $"GreenBush_{i}", group.transform, p, Quaternion.identity, new Vector3(1.8f, 1.1f, 1.8f), hedgeMat);
            CreateNoCol(PrimitiveType.Sphere, $"GreenBushTop_{i}", group.transform, p + new Vector3(0.4f, 0.5f, 0.2f), Quaternion.identity, new Vector3(1.1f, 0.8f, 1.1f), brightLeafMat);
        }

        return group;
    }

    // Helper method to build l2 sunset suburbs props.
    private static GameObject BuildL2SunsetSuburbsProps(Transform parent)
    {
        GameObject group = new GameObject("ThemeProps_L2_SunsetSuburbs");
        group.transform.SetParent(parent, false);

        Material carMat = CreateUrpMat($"{MatFolder}/Mat_T2WreckedCar.mat", new Color(0.42f, 0.20f, 0.14f), 0.35f, 0.25f);
        Material tireMat = CreateUrpMat($"{MatFolder}/Mat_T2Tire.mat", new Color(0.05f, 0.05f, 0.05f), 0f, 0.15f);
        Material leafOrange = CreateUrpMat($"{MatFolder}/Mat_T2LeafOrange.mat", new Color(0.72f, 0.32f, 0.10f), 0f, 0.10f);
        Material leafGold = CreateUrpMat($"{MatFolder}/Mat_T2LeafGold.mat", new Color(0.78f, 0.50f, 0.14f), 0f, 0.10f);

        // Wrecked cars parked along outer edges
        CreateEdgeCar("SunsetWreckCar_W", group.transform, new Vector3(-24.5f, 0f, 2f), Quaternion.Euler(0f, 12f, 4f), carMat, tireMat);
        CreateEdgeCar("SunsetWreckCar_E", group.transform, new Vector3(24.5f, 0f, -2f), Quaternion.Euler(0f, -168f, -4f), carMat, tireMat);

        // Fallen leaves along edges
        Vector3[] leafSpots =
        {
            new Vector3(-23f, 0.03f, 14f), new Vector3(-22f, 0.03f, -14f),
            new Vector3(23f, 0.03f, 14f), new Vector3(22f, 0.03f, -14f),
            new Vector3(-14f, 0.03f, 24f), new Vector3(14f, 0.03f, 24f),
            new Vector3(-14f, 0.03f, -24f), new Vector3(14f, 0.03f, -24f)
        };

        for (int i = 0; i < leafSpots.Length; i++)
        {
            Material mat = (i % 2 == 0) ? leafOrange : leafGold;
            CreateNoCol(PrimitiveType.Cube, $"FallenLeaves_{i}", group.transform, leafSpots[i], Quaternion.Euler(0f, i * 33f, 0f), new Vector3(2.2f, 0.04f, 1.8f), mat);
        }

        return group;
    }

    // Helper method to build l3 toxic zone props.
    private static GameObject BuildL3ToxicZoneProps(Transform parent)
    {
        GameObject group = new GameObject("ThemeProps_L3_ToxicZone");
        group.transform.SetParent(parent, false);

        Material barrelMat = CreateUrpMat($"{MatFolder}/Mat_T3ToxicBarrel.mat", new Color(0.22f, 0.36f, 0.14f), 0.3f, 0.3f);
        Material puddleMat = CreateEmissiveUrpMat($"{MatFolder}/Mat_T3ToxicPuddle.mat", new Color(0.20f, 0.85f, 0.18f), new Color(0.25f, 1.0f, 0.20f) * 2.4f);

        Vector3[] toxicSpots =
        {
            new Vector3(-24.5f, 0f, 10f), new Vector3(-24.5f, 0f, -10f),
            new Vector3(24.5f, 0f, 10f), new Vector3(24.5f, 0f, -10f),
            new Vector3(-10f, 0f, 24.5f), new Vector3(10f, 0f, 24.5f),
            new Vector3(-10f, 0f, -24.5f), new Vector3(10f, 0f, -24.5f)
        };

        for (int i = 0; i < toxicSpots.Length; i++)
        {
            Vector3 p = toxicSpots[i];
            CreateNoCol(PrimitiveType.Cylinder, $"ToxicBarrel_{i}", group.transform, p + new Vector3(0f, 0.55f, 0f), Quaternion.identity, new Vector3(0.65f, 0.55f, 0.65f), barrelMat);
            CreateNoCol(PrimitiveType.Cylinder, $"ToxicPuddle_{i}", group.transform, p + new Vector3(0.7f, 0.02f, 0.4f), Quaternion.identity, new Vector3(2.1f, 0.02f, 2.1f), puddleMat);
        }

        return group;
    }

    // Helper method to build l4 snowy ruins props.
    private static GameObject BuildL4SnowyRuinsProps(Transform parent)
    {
        GameObject group = new GameObject("ThemeProps_L4_SnowyRuins");
        group.transform.SetParent(parent, false);

        Material snowMat = CreateUrpMat($"{MatFolder}/Mat_T4SnowPile.mat", new Color(0.90f, 0.94f, 0.98f), 0f, 0.25f);

        Vector3[] snowSpots =
        {
            new Vector3(-25f, 0.1f, 14f), new Vector3(-25f, 0.1f, 0f), new Vector3(-25f, 0.1f, -14f),
            new Vector3(25f, 0.1f, 14f), new Vector3(25f, 0.1f, 0f), new Vector3(25f, 0.1f, -14f),
            new Vector3(-14f, 0.1f, 25f), new Vector3(14f, 0.1f, 25f),
            new Vector3(-14f, 0.1f, -25f), new Vector3(14f, 0.1f, -25f)
        };

        for (int i = 0; i < snowSpots.Length; i++)
        {
            CreateNoCol(PrimitiveType.Sphere, $"SnowPile_{i}", group.transform, snowSpots[i], Quaternion.identity, new Vector3(3.2f, 0.85f, 2.8f), snowMat);
        }

        return group;
    }

    // Helper method to build l5 burning city props.
    private static GameObject BuildL5BurningCityProps(Transform parent)
    {
        GameObject group = new GameObject("ThemeProps_L5_BurningCity");
        group.transform.SetParent(parent, false);

        Material charredMat = CreateUrpMat($"{MatFolder}/Mat_T5Charred.mat", new Color(0.10f, 0.08f, 0.07f), 0f, 0.05f);
        Material plankMat = CreateUrpMat($"{MatFolder}/Mat_T5Barricade.mat", new Color(0.24f, 0.15f, 0.09f), 0.1f, 0.12f);
        Material fireCoreMat = CreateEmissiveUrpMat($"{MatFolder}/Mat_T5FireCore.mat", new Color(1.0f, 0.40f, 0.08f), new Color(1.0f, 0.35f, 0.05f) * 3.0f);

        Vector3[] fireSpots =
        {
            new Vector3(-24.5f, 0f, 12f), new Vector3(24.5f, 0f, -12f),
            new Vector3(-12f, 0f, 24.5f), new Vector3(12f, 0f, -24.5f)
        };

        for (int i = 0; i < fireSpots.Length; i++)
        {
            Vector3 p = fireSpots[i];
            CreateNoCol(PrimitiveType.Cylinder, $"FireLog_{i}", group.transform, p + new Vector3(0f, 0.14f, 0f), Quaternion.Euler(15f, i * 40f, 75f), new Vector3(0.18f, 0.55f, 0.18f), charredMat);
            CreateNoCol(PrimitiveType.Cube, $"FireCore_{i}", group.transform, p + new Vector3(0f, 0.30f, 0f), Quaternion.Euler(15f, i * 25f, 20f), new Vector3(0.45f, 0.50f, 0.45f), fireCoreMat);

            GameObject lightObj = new GameObject($"CityFireLight_{i}");
            lightObj.transform.SetParent(group.transform, false);
            lightObj.transform.position = p + new Vector3(0f, 1.1f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.42f, 0.10f);
            light.intensity = 16f;
            light.range = 16f;
        }

        Vector3[] barricadeSpots =
        {
            new Vector3(-24.5f, 0.45f, -6f), new Vector3(24.5f, 0.45f, 6f),
            new Vector3(12f, 0.45f, 24.5f), new Vector3(-12f, 0.45f, -24.5f)
        };

        for (int i = 0; i < barricadeSpots.Length; i++)
        {
            float yRot = (i < 2) ? 90f : 0f;
            CreateNoCol(PrimitiveType.Cube, $"EdgeBarricade_{i}", group.transform, barricadeSpots[i], Quaternion.Euler(0f, yRot, 0f), new Vector3(2.8f, 0.9f, 0.35f), plankMat);
        }

        return group;
    }

    // Helper method to create edge car.
    private static void CreateEdgeCar(string name, Transform parent, Vector3 pos, Quaternion rot, Material bodyMat, Material tireMat)
    {
        GameObject car = new GameObject(name);
        car.transform.SetParent(parent, false);
        car.transform.position = pos;
        car.transform.rotation = rot;

        CreateNoCol(PrimitiveType.Cube, "Chassis", car.transform, new Vector3(0f, 0.5f, 0f), Quaternion.identity, new Vector3(1.8f, 0.65f, 3.6f), bodyMat);
        CreateNoCol(PrimitiveType.Cube, "Cabin", car.transform, new Vector3(0f, 1.0f, -0.2f), Quaternion.identity, new Vector3(1.5f, 0.55f, 1.8f), bodyMat);
        CreateNoCol(PrimitiveType.Cylinder, "Wheel_FL", car.transform, new Vector3(-0.9f, 0.28f, 1.1f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.55f, 0.15f, 0.55f), tireMat);
        CreateNoCol(PrimitiveType.Cylinder, "Wheel_FR", car.transform, new Vector3(0.9f, 0.28f, 1.1f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.55f, 0.15f, 0.55f), tireMat);
    }

    // Helper method to create no col.
    private static GameObject CreateNoCol(PrimitiveType type, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create urp mat.
    private static Material CreateUrpMat(string path, Color color, float metallic, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (shader != null)
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to create emissive urp mat.
    private static Material CreateEmissiveUrpMat(string path, Color baseColor, Color emissionColor)
    {
        Material mat = CreateUrpMat(path, baseColor, 0f, 0.4f);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to destroy if exists.
    private static void DestroyIfExists(string name)
    {
        GameObject obj = GameObject.Find(name);
        if (obj != null)
        {
            Object.DestroyImmediate(obj);
        }
    }

    // Helper method to ensure folder.
    private static void EnsureFolder(string parent, string folderName)
    {
        string full = $"{parent}/{folderName}";
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
