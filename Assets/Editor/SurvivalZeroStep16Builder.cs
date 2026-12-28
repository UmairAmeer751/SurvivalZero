// Editor tool (SurvivalZero > Build Step 16).
// Applies the zombie apocalypse theme and rebakes the NavMesh in Level01.
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep16Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string TownMatFolder = "Assets/Materials/Town";
    private const string ApocMatFolder = "Assets/Materials/Apocalypse";
    private const string ApocRootName = "ApocalypseDecorations";

    // Runs the 'SurvivalZero/Build Step 16' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 16")]
    public static void BuildStep16()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Apocalypse");

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject existing = GameObject.Find(ApocRootName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject apocRoot = new GameObject(ApocRootName);
        apocRoot.isStatic = true;

        ApplyApocalypseLightingAndSky();
        ApplyFadedDirtyMaterials();
        KeepStandoutItemsBright();

        Material plankMat = CreateUrpMat($"{ApocMatFolder}/Mat_BoardPlank.mat", new Color(0.24f, 0.16f, 0.10f), 0.1f);
        Material rubbleMat = CreateUrpMat($"{ApocMatFolder}/Mat_Rubble.mat", new Color(0.28f, 0.27f, 0.25f), 0.08f);
        Material charredMat = CreateUrpMat($"{ApocMatFolder}/Mat_CharredWood.mat", new Color(0.14f, 0.11f, 0.09f), 0.05f);
        Material fireCoreMat = CreateEmissiveUrpMat($"{ApocMatFolder}/Mat_FireCore.mat", new Color(1.0f, 0.42f, 0.08f), new Color(1.0f, 0.35f, 0.05f) * 2.2f);
        Material barricadeMat = CreateUrpMat($"{ApocMatFolder}/Mat_BarricadeMetal.mat", new Color(0.26f, 0.22f, 0.19f), 0.35f);

        BoardUpWindows(apocRoot.transform, plankMat);
        WreckAndTiltCars();
        ConvertTreesToDeadTrees(apocRoot.transform, charredMat);
        BreakFences(apocRoot.transform, plankMat);
        BuildBarricadesAndRubble(apocRoot.transform, plankMat, rubbleMat, barricadeMat);
        BuildFlickeringFires(apocRoot.transform, charredMat, fireCoreMat);

        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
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

        Debug.Log("SurvivalZero Step 16 complete: Zombie apocalypse theme applied and NavMesh rebaked.");
    }

    // Helper method to apply apocalypse lighting and sky.
    private static void ApplyApocalypseLightingAndSky()
    {
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            string skyPath = $"{ApocMatFolder}/Mat_ApocalypseSky.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, skyPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }

            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.24f, 0.31f, 0.26f));
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.11f, 0.13f, 0.10f));
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 1.25f);
            if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.04f);
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.78f);
            EditorUtility.SetDirty(skyMat);
            RenderSettings.skybox = skyMat;
        }
        else if (Camera.main != null)
        {
            RenderSettings.skybox = null;
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color(0.20f, 0.25f, 0.22f);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.32f, 0.38f, 0.34f);
        RenderSettings.ambientEquatorColor = new Color(0.26f, 0.28f, 0.24f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.14f, 0.12f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.25f, 0.29f, 0.25f);
        RenderSettings.fogDensity = 0.013f;

        Light sun = FindDirectionalLight();
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(22f, -35f, 0f);
            sun.color = new Color(1.0f, 0.62f, 0.32f);
            sun.intensity = 1.15f;
            EditorUtility.SetDirty(sun);
        }
    }

    // Helper method to find directional light.
    private static Light FindDirectionalLight()
    {
        GameObject obj = GameObject.Find("Directional Light");
        if (obj != null && obj.TryGetComponent(out Light dirLight))
        {
            return dirLight;
        }

        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
            {
                return light;
            }
        }
        return null;
    }

    // Helper method to apply faded dirty materials.
    private static void ApplyFadedDirtyMaterials()
    {
        SetMaterialColor($"{TownMatFolder}/Mat_Road.mat", new Color(0.13f, 0.13f, 0.14f));
        SetMaterialColor($"{TownMatFolder}/Mat_LaneLine.mat", new Color(0.42f, 0.38f, 0.20f));
        SetMaterialColor($"{TownMatFolder}/Mat_GrassPatch.mat", new Color(0.19f, 0.23f, 0.14f));
        SetMaterialColor($"{TownMatFolder}/Mat_Wood.mat", new Color(0.22f, 0.16f, 0.11f));
        SetMaterialColor($"{TownMatFolder}/Mat_Leaves.mat", new Color(0.18f, 0.20f, 0.13f));
        SetMaterialColor($"{TownMatFolder}/Mat_RoofRed.mat", new Color(0.36f, 0.18f, 0.16f));
        SetMaterialColor($"{TownMatFolder}/Mat_RoofBlue.mat", new Color(0.18f, 0.23f, 0.30f));
        SetMaterialColor($"{TownMatFolder}/Mat_RoofOrange.mat", new Color(0.40f, 0.26f, 0.16f));
        SetMaterialColor($"{TownMatFolder}/Mat_Door.mat", new Color(0.20f, 0.13f, 0.09f));
        SetMaterialColor($"{TownMatFolder}/Mat_Window.mat", new Color(0.10f, 0.12f, 0.13f));
        SetMaterialColor($"{TownMatFolder}/Mat_LampPole.mat", new Color(0.16f, 0.17f, 0.18f));
        SetMaterialColor($"{TownMatFolder}/Mat_LampGlow.mat", new Color(0.28f, 0.25f, 0.18f));
        SetMaterialColor($"{TownMatFolder}/Mat_Crate.mat", new Color(0.32f, 0.24f, 0.16f));
        SetMaterialColor($"{TownMatFolder}/Mat_Barrel.mat", new Color(0.24f, 0.27f, 0.25f));

        SetMaterialColor($"{TownMatFolder}/Mat_HouseCream.mat", new Color(0.45f, 0.42f, 0.35f));
        SetMaterialColor($"{TownMatFolder}/Mat_HouseMint.mat", new Color(0.33f, 0.39f, 0.35f));
        SetMaterialColor($"{TownMatFolder}/Mat_HouseCoral.mat", new Color(0.43f, 0.29f, 0.26f));
        SetMaterialColor($"{TownMatFolder}/Mat_HouseSky.mat", new Color(0.32f, 0.37f, 0.41f));

        SetMaterialColor($"{TownMatFolder}/Mat_CarRed.mat", new Color(0.36f, 0.16f, 0.15f));
        SetMaterialColor($"{TownMatFolder}/Mat_CarYellow.mat", new Color(0.44f, 0.36f, 0.16f));
        SetMaterialColor($"{TownMatFolder}/Mat_CarTeal.mat", new Color(0.16f, 0.30f, 0.29f));

        SetMaterialColor("Assets/Materials/Mat_Ground.mat", new Color(0.18f, 0.20f, 0.15f));
        SetMaterialColor("Assets/Materials/Mat_Wall.mat", new Color(0.25f, 0.25f, 0.23f));
        SetMaterialColor("Assets/Materials/Mat_Building.mat", new Color(0.35f, 0.35f, 0.33f));
        SetMaterialColor("Assets/Materials/Mat_Ramp.mat", new Color(0.28f, 0.26f, 0.22f));
    }

    // Helper method to keep standout items bright.
    private static void KeepStandoutItemsBright()
    {
        SetEmissiveMaterial("Assets/Materials/Mat_HeartRed.mat", new Color(0.95f, 0.12f, 0.16f), new Color(0.45f, 0.04f, 0.05f));
        SetEmissiveMaterial("Assets/Materials/Mat_GoldCoin.mat", new Color(1.0f, 0.82f, 0.18f), new Color(0.45f, 0.34f, 0.04f));
        SetEmissiveMaterial("Assets/Materials/Mat_ExitGate.mat", new Color(0.15f, 0.95f, 0.95f), new Color(0.12f, 0.72f, 0.72f));
    }

    // Helper method to board up windows.
    private static void BoardUpWindows(Transform apocRoot, Material plankMat)
    {
        GameObject town = GameObject.Find("TownDecorations");
        if (town == null)
        {
            return;
        }

        GameObject boardsGroup = new GameObject("BoardedWindows");
        boardsGroup.isStatic = true;
        boardsGroup.transform.SetParent(apocRoot, true);

        int count = 0;
        foreach (Transform tr in town.GetComponentsInChildren<Transform>(true))
        {
            if (tr.name != "Window_L" && tr.name != "Window_R")
            {
                continue;
            }

            Vector3 scale = tr.lossyScale;
            bool xFacing = scale.x < scale.z;
            Vector3 outward = xFacing
                ? (tr.position.x < tr.parent.position.x ? Vector3.left : Vector3.right)
                : (tr.position.z < tr.parent.position.z ? Vector3.back : Vector3.forward);

            // Use the building's face normal by checking parent's Door direction if available, or world sign toward road.
            Transform door = tr.parent.Find("Door");
            if (door != null)
            {
                Vector3 delta = door.position - tr.parent.position;
                delta.y = 0f;
                if (xFacing)
                {
                    outward = delta.x >= 0f ? Vector3.right : Vector3.left;
                }
                else
                {
                    outward = delta.z >= 0f ? Vector3.forward : Vector3.back;
                }
            }

            Vector3 basePos = tr.position + outward * 0.07f;
            Vector3 plankScale = xFacing ? new Vector3(0.06f, 0.16f, 1.35f) : new Vector3(1.35f, 0.16f, 0.06f);
            float tiltAxisAngle = xFacing ? 22f : -22f;

            CreateStaticBox($"PlankA_{count}", boardsGroup.transform, basePos + new Vector3(0f, 0.22f, 0f),
                plankScale, Quaternion.Euler(xFacing ? 14f : 0f, 0f, xFacing ? 0f : 14f), plankMat, false);

            CreateStaticBox($"PlankB_{count}", boardsGroup.transform, basePos + new Vector3(0f, -0.18f, 0f),
                plankScale, Quaternion.Euler(xFacing ? -tiltAxisAngle : 0f, 0f, xFacing ? 0f : -tiltAxisAngle), plankMat, false);

            count++;
        }
    }

    // Helper method to wreck and tilt cars.
    private static void WreckAndTiltCars()
    {
        SetCarTransform("Car_01", new Vector3(-4.4f, 0.18f, 12f), new Vector3(8f, 14f, -18f));
        SetCarTransform("Car_02", new Vector3(4.5f, 0.14f, -15f), new Vector3(-10f, 162f, 14f));
        SetCarTransform("Car_03", new Vector3(19f, 0.20f, 4.8f), new Vector3(12f, -72f, -16f));
    }

    // Helper method to set car transform.
    private static void SetCarTransform(string carName, Vector3 pos, Vector3 euler)
    {
        GameObject car = GameObject.Find(carName);
        if (car != null)
        {
            car.transform.position = pos;
            car.transform.rotation = Quaternion.Euler(euler);
            EditorUtility.SetDirty(car.transform);
        }
    }

    // Helper method to convert trees to dead trees.
    private static void ConvertTreesToDeadTrees(Transform apocRoot, Material charredMat)
    {
        GameObject town = GameObject.Find("TownDecorations");
        if (town == null)
        {
            return;
        }

        GameObject deadBranchesGroup = new GameObject("DeadTreeBranches");
        deadBranchesGroup.isStatic = true;
        deadBranchesGroup.transform.SetParent(apocRoot, true);

        int idx = 0;
        foreach (Transform child in town.transform)
        {
            if (!child.name.StartsWith("Tree_"))
            {
                continue;
            }

            Transform low = child.Find("Canopy_Low");
            if (low != null) low.gameObject.SetActive(false);

            Transform top = child.Find("Canopy_Top");
            if (top != null) top.gameObject.SetActive(false);

            Transform trunk = child.Find("Trunk");
            if (trunk == null)
            {
                continue;
            }

            if (trunk.TryGetComponent(out MeshRenderer mr))
            {
                mr.sharedMaterial = charredMat;
            }

            Vector3 baseTop = trunk.position + new Vector3(0f, 1.0f, 0f);
            CreateStaticBox($"BranchA_{idx}", deadBranchesGroup.transform, baseTop + new Vector3(0.45f, 0.45f, 0.1f),
                new Vector3(0.16f, 1.3f, 0.16f), Quaternion.Euler(15f, 0f, -42f), charredMat, false);
            CreateStaticBox($"BranchB_{idx}", deadBranchesGroup.transform, baseTop + new Vector3(-0.4f, 0.6f, -0.15f),
                new Vector3(0.14f, 1.15f, 0.14f), Quaternion.Euler(-18f, 0f, 38f), charredMat, false);
            CreateStaticBox($"BranchC_{idx}", deadBranchesGroup.transform, baseTop + new Vector3(0.05f, 0.75f, 0.4f),
                new Vector3(0.12f, 0.95f, 0.12f), Quaternion.Euler(40f, 15f, 10f), charredMat, false);
            idx++;
        }
    }

    // Helper method to break fences.
    private static void BreakFences(Transform apocRoot, Material plankMat)
    {
        TiltFencePiece("Fence_NW", "Post_2", new Vector3(0f, 0f, 24f));
        TiltFencePiece("Fence_NW", "RailTop_1", new Vector3(12f, 0f, -22f));
        TiltFencePiece("Fence_NW", "RailBot_2", new Vector3(0f, 0f, 18f));

        TiltFencePiece("Fence_SE", "Post_1", new Vector3(-18f, 0f, -20f));
        TiltFencePiece("Fence_SE", "RailTop_2", new Vector3(8f, 0f, 25f));

        // Fallen broken fence planks on the ground near the fences
        CreateStaticBox("BrokenFencePlank_1", apocRoot, new Vector3(-16.5f, 0.06f, 17.3f),
            new Vector3(1.8f, 0.10f, 0.16f), Quaternion.Euler(0f, 28f, 0f), plankMat, false);
        CreateStaticBox("BrokenFencePlank_2", apocRoot, new Vector3(21.0f, 0.06f, -16.4f),
            new Vector3(1.7f, 0.10f, 0.16f), Quaternion.Euler(0f, -35f, 0f), plankMat, false);
    }

    // Helper method to tilt fence piece.
    private static void TiltFencePiece(string fenceName, string pieceName, Vector3 euler)
    {
        GameObject fence = GameObject.Find(fenceName);
        if (fence == null) return;
        Transform piece = fence.transform.Find(pieceName);
        if (piece != null)
        {
            piece.localRotation = Quaternion.Euler(euler);
            EditorUtility.SetDirty(piece);
        }
    }

    // Helper method to build barricades and rubble.
    private static void BuildBarricadesAndRubble(Transform apocRoot, Material plankMat, Material rubbleMat, Material metalMat)
    {
        // Roadside barricades placed off the main path so roads, ramp, pickups, and gate remain reachable
        CreateBarricade("Barricade_NW", apocRoot, new Vector3(-7.5f, 0f, 10.5f), 25f, plankMat, metalMat);
        CreateBarricade("Barricade_SE", apocRoot, new Vector3(7.2f, 0f, -16.5f), -20f, plankMat, metalMat);
        CreateBarricade("Barricade_NE", apocRoot, new Vector3(14.5f, 0f, 8.0f), 10f, plankMat, metalMat);

        // Rubble clusters near building corners and outer walls
        CreateRubblePile("Rubble_01", apocRoot, new Vector3(-9.5f, 0f, 8.5f), rubbleMat);
        CreateRubblePile("Rubble_02", apocRoot, new Vector3(10.5f, 0f, 11.5f), rubbleMat);
        CreateRubblePile("Rubble_03", apocRoot, new Vector3(-12.5f, 0f, -10.5f), rubbleMat);
        CreateRubblePile("Rubble_04", apocRoot, new Vector3(20.5f, 0f, -8.5f), rubbleMat);
    }

    // Helper method to create barricade.
    private static void CreateBarricade(string name, Transform parent, Vector3 pos, float yRot, Material plankMat, Material metalMat)
    {
        GameObject group = new GameObject(name);
        group.isStatic = true;
        group.transform.SetParent(parent, true);
        group.transform.position = pos;
        group.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

        CreateStaticBox("Block_L", group.transform, pos + group.transform.TransformDirection(new Vector3(-1.1f, 0.35f, 0f)),
            new Vector3(0.7f, 0.7f, 0.7f), Quaternion.Euler(0f, yRot, 0f), metalMat, true);
        CreateStaticBox("Block_R", group.transform, pos + group.transform.TransformDirection(new Vector3(1.1f, 0.35f, 0f)),
            new Vector3(0.7f, 0.7f, 0.7f), Quaternion.Euler(0f, yRot, 0f), metalMat, true);
        CreateStaticBox("CrossPlank_Top", group.transform, pos + group.transform.TransformDirection(new Vector3(0f, 0.85f, 0f)),
            new Vector3(3.0f, 0.22f, 0.14f), Quaternion.Euler(0f, yRot, 6f), plankMat, true);
        CreateStaticBox("CrossPlank_Mid", group.transform, pos + group.transform.TransformDirection(new Vector3(0f, 0.45f, 0.12f)),
            new Vector3(2.8f, 0.20f, 0.14f), Quaternion.Euler(0f, yRot, -4f), plankMat, false);
    }

    // Helper method to create rubble pile.
    private static void CreateRubblePile(string name, Transform parent, Vector3 pos, Material rubbleMat)
    {
        GameObject pile = new GameObject(name);
        pile.isStatic = true;
        pile.transform.SetParent(parent, true);

        CreateStaticBox("Chunk_1", pile.transform, pos + new Vector3(0f, 0.22f, 0f),
            new Vector3(0.9f, 0.44f, 0.75f), Quaternion.Euler(8f, 18f, -12f), rubbleMat, true);
        CreateStaticBox("Chunk_2", pile.transform, pos + new Vector3(0.65f, 0.15f, 0.3f),
            new Vector3(0.55f, 0.30f, 0.50f), Quaternion.Euler(-14f, 42f, 9f), rubbleMat, false);
        CreateStaticBox("Chunk_3", pile.transform, pos + new Vector3(-0.55f, 0.14f, -0.25f),
            new Vector3(0.50f, 0.28f, 0.45f), Quaternion.Euler(12f, -25f, 15f), rubbleMat, false);
    }

    // Helper method to build flickering fires.
    private static void BuildFlickeringFires(Transform apocRoot, Material charredMat, Material fireCoreMat)
    {
        Vector3[] firePositions =
        {
            new Vector3(-5.2f, 0f, 13.8f),
            new Vector3(5.6f, 0f, -13.4f),
            new Vector3(20.2f, 0f, 13.5f),
            new Vector3(-11.0f, 0f, -11.5f)
        };

        for (int i = 0; i < firePositions.Length; i++)
        {
            Vector3 p = firePositions[i];
            GameObject fireObj = new GameObject($"FirePit_{i + 1}");
            fireObj.transform.SetParent(apocRoot, true);
            fireObj.transform.position = p;

            CreateStaticBox("CharredLog_A", fireObj.transform, p + new Vector3(0f, 0.08f, 0f),
                new Vector3(0.85f, 0.14f, 0.18f), Quaternion.Euler(0f, 25f, 8f), charredMat, false);
            CreateStaticBox("CharredLog_B", fireObj.transform, p + new Vector3(0f, 0.10f, 0f),
                new Vector3(0.85f, 0.14f, 0.18f), Quaternion.Euler(0f, -35f, -6f), charredMat, false);

            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "FlameCore";
            flame.isStatic = true;
            flame.transform.SetParent(fireObj.transform, true);
            flame.transform.position = p + new Vector3(0f, 0.28f, 0f);
            flame.transform.localScale = new Vector3(0.38f, 0.55f, 0.38f);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.GetComponent<MeshRenderer>().sharedMaterial = fireCoreMat;

            GameObject lightObj = new GameObject("FlickerLight");
            lightObj.transform.SetParent(fireObj.transform, true);
            lightObj.transform.position = p + new Vector3(0f, 0.85f, 0f);
            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.48f, 0.14f);
            pointLight.range = 9.5f;
            pointLight.intensity = 2.6f;
            lightObj.AddComponent<FlickeringFireLight>();
        }
    }

    // Helper method to create static box.
    private static GameObject CreateStaticBox(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool withCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.isStatic = true;
        obj.transform.SetParent(parent, true);
        obj.transform.position = pos;
        obj.transform.rotation = rot;
        obj.transform.localScale = scale;
        if (!withCollider)
        {
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    // Helper method to set material color.
    private static void SetMaterialColor(string assetPath, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            return;
        }
        mat.color = color;
        EditorUtility.SetDirty(mat);
    }

    // Helper method to set emissive material.
    private static void SetEmissiveMaterial(string assetPath, Color baseColor, Color emissionColor)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            return;
        }
        mat.color = baseColor;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissionColor);
        EditorUtility.SetDirty(mat);
    }

    // Helper method to create urp mat.
    private static Material CreateUrpMat(string path, Color color, float smoothness)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.color = color;
            if (existing.HasProperty("_Smoothness")) existing.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Helper method to create emissive urp mat.
    private static Material CreateEmissiveUrpMat(string path, Color baseColor, Color emissionColor)
    {
        Material mat = CreateUrpMat(path, baseColor, 0.2f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissionColor);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to ensure folder.
    private static void EnsureFolder(string parent, string folderName)
    {
        string fullPath = $"{parent}/{folderName}";
        if (!AssetDatabase.IsValidFolder(fullPath))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
