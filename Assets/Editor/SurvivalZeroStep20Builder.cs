// Editor tool (SurvivalZero > Build Step 20).
// Builds 5 distinct level layouts, runtime NavMesh rebuild, and L4/L5 hazards.
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep20Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";
    private const string MatFolder = "Assets/Materials/Step20";

    // Runs the 'SurvivalZero/Build Step 20' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 20")]
    public static void BuildStep20()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Step20");

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        DisableLegacyStaticBuildings();

        DestroyIfExists("LevelLayoutsStep20");
        foreach (LevelLayoutManager oldMgr in Object.FindObjectsByType<LevelLayoutManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(oldMgr);
        }

        GameObject root = new GameObject("LevelLayoutsStep20");
        LevelLayoutManager manager = root.AddComponent<LevelLayoutManager>();

        GameObject[] groups = new GameObject[5];
        groups[0] = BuildL1SmallHouses(root.transform);
        groups[1] = BuildL2Suburbs(root.transform);
        groups[2] = BuildL3Factory(root.transform);
        groups[3] = BuildL4RuinedTowers(root.transform);
        groups[4] = BuildL5BarricadedMaze(root.transform);

        for (int i = 0; i < groups.Length; i++)
        {
            groups[i].SetActive(i == 0);
        }

        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
        GameObject zombiePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefabPath);

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty groupsProp = so.FindProperty("layoutGroups");
        groupsProp.arraySize = 5;
        for (int i = 0; i < 5; i++)
        {
            groupsProp.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
        }
        so.FindProperty("navMeshSurface").objectReferenceValue = surface;
        so.FindProperty("zombiePrefab").objectReferenceValue = zombiePrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (surface != null)
        {
            surface.BuildNavMesh();
        }
        else
        {
            Debug.LogWarning("NavMeshSurface not found in Level01.");
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 20 complete: 5 distinct level layouts, runtime NavMesh rebuild, L4 ice/tough zombies, and L5 fire hazards/runners configured.");
    }

    // Helper method to disable legacy static buildings.
    private static void DisableLegacyStaticBuildings()
    {
        string[] legacyRoots = { "DestroyedBuildingsStep18", "EnvironmentUpgrade" };
        foreach (string rName in legacyRoots)
        {
            GameObject go = GameObject.Find(rName);
            if (go != null) go.SetActive(false);
        }

        string[] legacyBuildings =
        {
            "House_NW", "House_NE", "House_SW", "House_SE",
            "Building_01", "Building_02", "Building_03", "Building_04"
        };
        foreach (string bName in legacyBuildings)
        {
            GameObject go = GameObject.Find(bName);
            if (go != null) go.SetActive(false);
        }
    }

    // L1: Small Houses
    private static GameObject BuildL1SmallHouses(Transform parent)
    {
        GameObject group = new GameObject("Layout_L1_SmallHouses");
        group.transform.SetParent(parent, false);

        Material wallMat = CreateUrpMat($"{MatFolder}/Mat_L1HouseWall.mat", new Color(0.55f, 0.52f, 0.46f), 0f, 0.12f);
        Material roofMat = CreateUrpMat($"{MatFolder}/Mat_L1HouseRoof.mat", new Color(0.42f, 0.22f, 0.18f), 0f, 0.15f);

        Vector3[] positions =
        {
            new Vector3(-13f, 0f, 13f),
            new Vector3(13f, 0f, 13f),
            new Vector3(-13f, 0f, -13f),
            new Vector3(13f, 0f, -13f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 p = positions[i];
            CreateBox($"SmallHouse_{i}_Walls", group.transform, p + new Vector3(0f, 2.0f, 0f), Quaternion.identity, new Vector3(5.5f, 4.0f, 5.5f), wallMat, true);
            CreateBox($"SmallHouse_{i}_RoofBase", group.transform, p + new Vector3(0f, 4.35f, 0f), Quaternion.identity, new Vector3(6.2f, 0.7f, 6.2f), roofMat, false);
            CreateBox($"SmallHouse_{i}_RoofTop", group.transform, p + new Vector3(0f, 4.95f, 0f), Quaternion.identity, new Vector3(4.0f, 0.5f, 4.0f), roofMat, false);
        }

        return group;
    }

    // L2: Suburbs with Fences
    private static GameObject BuildL2Suburbs(Transform parent)
    {
        GameObject group = new GameObject("Layout_L2_Suburbs");
        group.transform.SetParent(parent, false);

        Material wallMat = CreateUrpMat($"{MatFolder}/Mat_L2SuburbWall.mat", new Color(0.48f, 0.44f, 0.40f), 0f, 0.12f);
        Material roofMat = CreateUrpMat($"{MatFolder}/Mat_L2SuburbRoof.mat", new Color(0.24f, 0.28f, 0.34f), 0f, 0.15f);
        Material fenceMat = CreateUrpMat($"{MatFolder}/Mat_L2Fence.mat", new Color(0.32f, 0.22f, 0.14f), 0f, 0.10f);

        Vector3[] yards =
        {
            new Vector3(-14f, 0f, 10f),
            new Vector3(14f, 0f, 10f),
            new Vector3(-14f, 0f, -10f),
            new Vector3(14f, 0f, -10f)
        };

        for (int i = 0; i < yards.Length; i++)
        {
            Vector3 p = yards[i];
            float signX = p.x < 0f ? -1f : 1f;
            CreateBox($"SuburbHouse_{i}_Walls", group.transform, p + new Vector3(signX * 2f, 2.1f, 0f), Quaternion.identity, new Vector3(5.0f, 4.2f, 6.0f), wallMat, true);
            CreateBox($"SuburbHouse_{i}_Roof", group.transform, p + new Vector3(signX * 2f, 4.5f, 0f), Quaternion.identity, new Vector3(5.6f, 0.6f, 6.6f), roofMat, false);

            // Fenced front yard with an open gate gap
            float fenceX = p.x - signX * 2.5f;
            CreateBox($"SuburbFence_{i}_A", group.transform, new Vector3(fenceX, 0.65f, p.z + 2.5f), Quaternion.identity, new Vector3(0.3f, 1.3f, 3.0f), fenceMat, true);
            CreateBox($"SuburbFence_{i}_B", group.transform, new Vector3(fenceX, 0.65f, p.z - 2.5f), Quaternion.identity, new Vector3(0.3f, 1.3f, 3.0f), fenceMat, true);
            CreateBox($"SuburbFence_{i}_Side", group.transform, new Vector3(p.x, 0.65f, p.z + 4.0f), Quaternion.identity, new Vector3(5.0f, 1.3f, 0.3f), fenceMat, true);
        }

        return group;
    }

    // L3: Factory with Pipes and Tanks
    private static GameObject BuildL3Factory(Transform parent)
    {
        GameObject group = new GameObject("Layout_L3_Factory");
        group.transform.SetParent(parent, false);

        Material wallMat = CreateUrpMat($"{MatFolder}/Mat_L3FactoryWall.mat", new Color(0.30f, 0.34f, 0.32f), 0.25f, 0.25f);
        Material tankMat = CreateUrpMat($"{MatFolder}/Mat_L3Tank.mat", new Color(0.38f, 0.42f, 0.38f), 0.45f, 0.35f);
        Material pipeMat = CreateUrpMat($"{MatFolder}/Mat_L3Pipe.mat", new Color(0.45f, 0.34f, 0.18f), 0.50f, 0.30f);

        // Two long factory bays
        CreateBox("FactoryHall_W", group.transform, new Vector3(-16f, 3.0f, 0f), Quaternion.identity, new Vector3(6.5f, 6.0f, 14f), wallMat, true);
        CreateBox("FactoryHall_E", group.transform, new Vector3(16f, 3.0f, 0f), Quaternion.identity, new Vector3(6.5f, 6.0f, 14f), wallMat, true);

        // Industrial storage tanks
        Vector3[] tankSpots =
        {
            new Vector3(-8f, 2.2f, 12f),
            new Vector3(8f, 2.2f, 12f),
            new Vector3(-8f, 2.2f, -12f),
            new Vector3(8f, 2.2f, -12f)
        };

        for (int i = 0; i < tankSpots.Length; i++)
        {
            CreateCylinder($"FactoryTank_{i}", group.transform, tankSpots[i], Quaternion.identity, new Vector3(3.4f, 2.2f, 3.4f), tankMat, true);
        }

        // Overhead pipes connecting factory bays and tanks (no colliders needed overhead)
        CreateCylinder("OverheadPipe_N", group.transform, new Vector3(0f, 4.6f, 12f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.65f, 8.5f, 0.65f), pipeMat, false);
        CreateCylinder("OverheadPipe_S", group.transform, new Vector3(0f, 4.6f, -12f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.65f, 8.5f, 0.65f), pipeMat, false);
        CreateCylinder("GroundPipe_W", group.transform, new Vector3(-12f, 0.45f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.55f, 6.0f, 0.55f), pipeMat, true);
        CreateCylinder("GroundPipe_E", group.transform, new Vector3(12f, 0.45f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.55f, 6.0f, 0.55f), pipeMat, true);

        return group;
    }

    // L4: Ruined Towers, Narrow Streets & Ice-Blocked Shortcuts
    private static GameObject BuildL4RuinedTowers(Transform parent)
    {
        GameObject group = new GameObject("Layout_L4_RuinedTowers");
        group.transform.SetParent(parent, false);

        Material towerMat = CreateUrpMat($"{MatFolder}/Mat_L4Tower.mat", new Color(0.54f, 0.58f, 0.64f), 0f, 0.14f);
        Material iceMat = CreateUrpMat($"{MatFolder}/Mat_L4IceBlock.mat", new Color(0.62f, 0.88f, 0.98f), 0.1f, 0.75f);

        Vector3[] towerPositions =
        {
            new Vector3(-10f, 4.5f, 10f),
            new Vector3(10f, 4.0f, 10f),
            new Vector3(-10f, 4.0f, -10f),
            new Vector3(10f, 4.5f, -10f),
            new Vector3(0f, 3.8f, 0f)
        };

        Vector3[] towerScales =
        {
            new Vector3(6.5f, 9.0f, 6.5f),
            new Vector3(6.5f, 8.0f, 6.5f),
            new Vector3(6.5f, 8.0f, 6.5f),
            new Vector3(6.5f, 9.0f, 6.5f),
            new Vector3(5.5f, 7.6f, 5.5f)
        };

        for (int i = 0; i < towerPositions.Length; i++)
        {
            CreateBox($"RuinedTower_{i}", group.transform, towerPositions[i], Quaternion.identity, towerScales[i], towerMat, true);
        }

        // Ice-blocked shortcuts between central tower and side towers
        CreateBox("IceBlock_Shortcut_W", group.transform, new Vector3(-5.0f, 1.4f, 0f), Quaternion.identity, new Vector3(4.5f, 2.8f, 1.4f), iceMat, true);
        CreateBox("IceBlock_Shortcut_N", group.transform, new Vector3(0f, 1.4f, 6.5f), Quaternion.identity, new Vector3(1.4f, 2.8f, 6.5f), iceMat, true);

        return group;
    }

    // L5: Barricaded Maze with a Ramp & Fire Patches
    private static GameObject BuildL5BarricadedMaze(Transform parent)
    {
        GameObject group = new GameObject("Layout_L5_BarricadedMaze");
        group.transform.SetParent(parent, false);

        Material mazeWallMat = CreateUrpMat($"{MatFolder}/Mat_L5MazeWall.mat", new Color(0.24f, 0.18f, 0.18f), 0.1f, 0.12f);
        Material rampMat = CreateUrpMat($"{MatFolder}/Mat_L5Ramp.mat", new Color(0.30f, 0.24f, 0.20f), 0.15f, 0.15f);
        Material firePatchMat = CreateEmissiveUrpMat($"{MatFolder}/Mat_L5FirePatch.mat", new Color(1.0f, 0.35f, 0.05f), new Color(1.0f, 0.30f, 0.04f) * 3.0f);

        // Interlocking maze barricades (leaving clear lanes around center & sides)
        CreateBox("MazeWall_1", group.transform, new Vector3(-10f, 1.5f, 6f), Quaternion.identity, new Vector3(1.2f, 3.0f, 12f), mazeWallMat, true);
        CreateBox("MazeWall_2", group.transform, new Vector3(10f, 1.5f, -6f), Quaternion.identity, new Vector3(1.2f, 3.0f, 12f), mazeWallMat, true);
        CreateBox("MazeWall_3", group.transform, new Vector3(-4f, 1.5f, -8f), Quaternion.identity, new Vector3(10f, 3.0f, 1.2f), mazeWallMat, true);
        CreateBox("MazeWall_4", group.transform, new Vector3(4f, 1.5f, 8f), Quaternion.identity, new Vector3(10f, 3.0f, 1.2f), mazeWallMat, true);

        // Walkable ramp + raised platform + down-ramp at z = 14 (coin sits on platform at (0, 2.2, 14))
        CreateBox("MazePlatform", group.transform, new Vector3(0f, 0.6f, 14f), Quaternion.identity, new Vector3(5.0f, 1.2f, 4.0f), rampMat, true);
        CreateBox("MazeRamp_W", group.transform, new Vector3(-4.2f, 0.55f, 14f), Quaternion.Euler(0f, 0f, 18f), new Vector3(4.0f, 0.3f, 3.6f), rampMat, true);
        CreateBox("MazeRamp_E", group.transform, new Vector3(4.2f, 0.55f, 14f), Quaternion.Euler(0f, 0f, -18f), new Vector3(4.0f, 0.3f, 3.6f), rampMat, true);

        // Damaging fire patches (trigger colliders, walkable around)
        Vector3[] firePositions =
        {
            new Vector3(-5f, 0.04f, 2f),
            new Vector3(5f, 0.04f, -2f),
            new Vector3(-14f, 0.04f, -6f),
            new Vector3(14f, 0.04f, 6f)
        };

        for (int i = 0; i < firePositions.Length; i++)
        {
            GameObject patch = CreateCylinder($"FirePatch_{i}", group.transform, firePositions[i], Quaternion.identity, new Vector3(2.4f, 0.04f, 2.4f), firePatchMat, false);
            BoxCollider trig = patch.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(0.9f, 25f, 0.9f);
            trig.center = new Vector3(0f, 12f, 0f);
            patch.AddComponent<HazardFirePatch>();

            GameObject lightObj = new GameObject($"FirePatchLight_{i}");
            lightObj.transform.SetParent(patch.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.38f, 0.08f);
            light.intensity = 10f;
            light.range = 10f;
        }

        return group;
    }

    // Helper method to create box.
    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = scale;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create cylinder.
    private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = scale;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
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
