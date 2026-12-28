// Editor tool (SurvivalZero > Build Step 18).
// Builds the ruined dusk street in MainMenu and destroyed buildings in Level01.
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep18Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";
    private const string MatFolder = "Assets/Materials/Step18";

    // Runs the 'SurvivalZero/Build Step 18' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 18")]
    public static void BuildStep18()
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
        EnsureFolder("Assets/Materials", "Step18");

        UpdateMainMenuScene();
        UpdateLevel01Scene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 18 complete: Ruined dusk street in MainMenu, grounded idle zombies, clean Level 1-5 labels, and destroyed buildings + NavMesh rebake in Level01.");
    }

    // -------------------------------------------------------------------------
    // 1. MAIN MENU: RUINED DUSK STREET, GROUNDED ZOMBIES, READABLE UI
    // -------------------------------------------------------------------------
    private static void UpdateMainMenuScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        DestroyIfExists("MenuDiorama");
        DestroyIfExists("MainMenuDioramaStep18");

        SetupDuskAtmosphereAndCamera();
        BuildRuinedStreetDiorama();
        PolishMainMenuUI();

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    // Helper method to setup dusk atmosphere and camera.
    private static void SetupDuskAtmosphereAndCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        cam.transform.position = new Vector3(-0.4f, 1.55f, -5.2f);
        cam.transform.rotation = Quaternion.Euler(4f, 2f, 0f);
        cam.fieldOfView = 50f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 130f;

        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            string skyPath = $"{MatFolder}/Mat_DuskSky.mat";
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

            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.42f, 0.22f, 0.24f));
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.07f, 0.05f, 0.06f));
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 1.65f);
            if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.05f);
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.68f);
            EditorUtility.SetDirty(skyMat);
            RenderSettings.skybox = skyMat;
            cam.clearFlags = CameraClearFlags.Skybox;
        }
        else
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.10f, 0.12f);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.26f, 0.17f, 0.22f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.13f, 0.14f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.06f, 0.06f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.18f, 0.12f, 0.14f);
        RenderSettings.fogDensity = 0.034f;

        Light dirLight = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                dirLight = l;
                break;
            }
        }

        if (dirLight == null)
        {
            GameObject lightObj = new GameObject("DuskDirectionalLight");
            dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }

        dirLight.color = new Color(0.95f, 0.52f, 0.28f);
        dirLight.intensity = 0.95f;
        dirLight.transform.rotation = Quaternion.Euler(14f, -150f, 0f);
        dirLight.shadows = LightShadows.Soft;
    }

    // Helper method to build ruined street diorama.
    private static void BuildRuinedStreetDiorama()
    {
        GameObject root = new GameObject("MainMenuDioramaStep18");

        Material asphaltMat = CreateUrpMat($"{MatFolder}/Mat_DuskAsphalt.mat", new Color(0.11f, 0.11f, 0.12f), 0.05f, 0.18f);
        Material groundMat = CreateUrpMat($"{MatFolder}/Mat_DuskDirt.mat", new Color(0.14f, 0.12f, 0.10f), 0.0f, 0.08f);
        Material curbMat = CreateUrpMat($"{MatFolder}/Mat_DuskCurb.mat", new Color(0.24f, 0.22f, 0.20f), 0.0f, 0.12f);
        Material stripeMat = CreateUrpMat($"{MatFolder}/Mat_DuskLaneLine.mat", new Color(0.45f, 0.38f, 0.16f), 0.0f, 0.15f);
        Material wallDarkMat = CreateUrpMat($"{MatFolder}/Mat_RuinedConcrete.mat", new Color(0.23f, 0.21f, 0.20f), 0.0f, 0.10f);
        Material brickMat = CreateUrpMat($"{MatFolder}/Mat_RuinedBrick.mat", new Color(0.29f, 0.18f, 0.15f), 0.0f, 0.10f);
        Material roofMat = CreateUrpMat($"{MatFolder}/Mat_RuinedRoof.mat", new Color(0.16f, 0.15f, 0.16f), 0.1f, 0.15f);
        Material darkWinMat = CreateUrpMat($"{MatFolder}/Mat_DarkWindow.mat", new Color(0.03f, 0.03f, 0.04f), 0.1f, 0.25f);
        Material plankMat = CreateUrpMat($"{MatFolder}/Mat_RuinedPlank.mat", new Color(0.22f, 0.15f, 0.09f), 0.0f, 0.10f);
        Material carMat1 = CreateUrpMat($"{MatFolder}/Mat_WreckedCarBlue.mat", new Color(0.15f, 0.20f, 0.24f), 0.35f, 0.25f);
        Material carMat2 = CreateUrpMat($"{MatFolder}/Mat_WreckedCarRust.mat", new Color(0.30f, 0.15f, 0.12f), 0.30f, 0.20f);
        Material tireMat = CreateUrpMat($"{MatFolder}/Mat_TireBlack.mat", new Color(0.04f, 0.04f, 0.04f), 0.0f, 0.15f);
        Material rubbleMat = CreateUrpMat($"{MatFolder}/Mat_DuskRubble.mat", new Color(0.25f, 0.23f, 0.21f), 0.0f, 0.08f);
        Material charredMat = CreateUrpMat($"{MatFolder}/Mat_DuskCharred.mat", new Color(0.10f, 0.08f, 0.07f), 0.0f, 0.05f);
        Material fireCoreMat = CreateEmissiveUrpMat($"{MatFolder}/Mat_DuskFireCore.mat", new Color(1.0f, 0.45f, 0.10f), new Color(1.0f, 0.38f, 0.06f) * 3.2f);
        Material headlightMat = CreateEmissiveUrpMat($"{MatFolder}/Mat_DuskHeadlight.mat", new Color(1.0f, 0.90f, 0.65f), new Color(1.0f, 0.85f, 0.55f) * 2.5f);

        // Ground, street, sidewalks, and broken lane lines
        CreateBox("GroundBase", root.transform, new Vector3(0f, -0.5f, 20f), Quaternion.identity, new Vector3(70f, 1f, 90f), groundMat);
        CreateBox("RuinedStreet", root.transform, new Vector3(0f, -0.47f, 20f), Quaternion.identity, new Vector3(8.6f, 1f, 90f), asphaltMat);
        CreateBox("Sidewalk_L", root.transform, new Vector3(-5.8f, -0.40f, 20f), Quaternion.identity, new Vector3(3.0f, 1f, 90f), curbMat);
        CreateBox("Sidewalk_R", root.transform, new Vector3(5.8f, -0.40f, 20f), Quaternion.identity, new Vector3(3.0f, 1f, 90f), curbMat);

        for (int i = 0; i < 10; i++)
        {
            float z = -2f + i * 4.5f;
            float yaw = (i % 3 - 1) * 1.5f;
            CreateBox($"LaneDash_{i}", root.transform, new Vector3(0f, 0.035f, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(0.22f, 0.02f, 2.1f), stripeMat);
        }

        // Broken buildings lining both sides of the street
        BuildRuinedStreetBuilding("RuinedBldg_L1", root.transform, new Vector3(-9.5f, 0f, 4f), new Vector3(6.5f, 7.2f, 8.0f), Vector3.right, wallDarkMat, roofMat, darkWinMat, plankMat, rubbleMat);
        BuildRuinedStreetBuilding("RuinedBldg_L2", root.transform, new Vector3(-9.8f, 0f, 14f), new Vector3(7.0f, 9.0f, 8.5f), Vector3.right, brickMat, roofMat, darkWinMat, plankMat, rubbleMat);
        BuildRuinedStreetBuilding("RuinedBldg_L3", root.transform, new Vector3(-9.4f, 0f, 24.5f), new Vector3(6.5f, 6.5f, 8.0f), Vector3.right, wallDarkMat, roofMat, darkWinMat, plankMat, rubbleMat);

        BuildRuinedStreetBuilding("RuinedBldg_R1", root.transform, new Vector3(9.5f, 0f, 5.5f), new Vector3(6.5f, 8.0f, 8.2f), Vector3.left, brickMat, roofMat, darkWinMat, plankMat, rubbleMat);
        BuildRuinedStreetBuilding("RuinedBldg_R2", root.transform, new Vector3(9.8f, 0f, 15.5f), new Vector3(7.0f, 6.8f, 8.5f), Vector3.left, wallDarkMat, roofMat, darkWinMat, plankMat, rubbleMat);
        BuildRuinedStreetBuilding("RuinedBldg_R3", root.transform, new Vector3(9.3f, 0f, 26f), new Vector3(6.5f, 8.5f, 8.0f), Vector3.left, brickMat, roofMat, darkWinMat, plankMat, rubbleMat);

        // Wrecked cars on the street
        BuildWreckedCar("WreckedCar_1", root.transform, new Vector3(2.5f, 0.03f, 4.2f), Quaternion.Euler(0f, -132f, 4f), carMat1, tireMat, darkWinMat, headlightMat, true);
        BuildWreckedCar("WreckedCar_2", root.transform, new Vector3(-2.6f, 0.03f, 13.5f), Quaternion.Euler(3f, 38f, -5f), carMat2, tireMat, darkWinMat, headlightMat, false);
        BuildWreckedCar("WreckedCar_3", root.transform, new Vector3(1.8f, 0.03f, 22.0f), Quaternion.Euler(-2f, 155f, 3f), carMat1, tireMat, darkWinMat, headlightMat, false);

        // Rubble piles & tilted streetlamps
        CreateRubbleCluster("StreetRubble_1", root.transform, new Vector3(-3.8f, 0.03f, 2.5f), rubbleMat, plankMat, 7);
        CreateRubbleCluster("StreetRubble_2", root.transform, new Vector3(3.9f, 0.03f, 9.8f), rubbleMat, plankMat, 8);
        CreateRubbleCluster("StreetRubble_3", root.transform, new Vector3(-1.8f, 0.03f, 18.2f), rubbleMat, plankMat, 6);
        CreateRubbleCluster("StreetRubble_4", root.transform, new Vector3(3.2f, 0.03f, 17.0f), rubbleMat, plankMat, 6);

        // Warm fire sources & point lights
        BuildMenuFire("StreetFire_1", root.transform, new Vector3(-3.4f, 0.03f, 6.2f), charredMat, fireCoreMat, new Color(1.0f, 0.45f, 0.12f), 16f, 15f);
        BuildMenuFire("StreetFire_2", root.transform, new Vector3(3.3f, 0.03f, 12.6f), charredMat, fireCoreMat, new Color(1.0f, 0.40f, 0.10f), 18f, 17f);
        BuildMenuFire("StreetFire_3", root.transform, new Vector3(-0.6f, 0.03f, 20.5f), charredMat, fireCoreMat, new Color(1.0f, 0.48f, 0.15f), 20f, 18f);

        // Subtle warm rim light near foreground zombie so silhouette pops against dusk fog
        CreatePointLight("ForegroundWarmRim", root.transform, new Vector3(-1.4f, 2.2f, 1.5f), new Color(1.0f, 0.58f, 0.28f), 7f, 9f);

        // Zombies standing fully on the street (groundY = 0.03f) in idle animation
        SpawnGroundedMenuZombie(root.transform, "ForegroundZombie", new Vector3(0.95f, 0.03f, -0.6f), Quaternion.Euler(0f, 165f, 0f), 1.02f);
        SpawnGroundedMenuZombie(root.transform, "MidgroundZombie_L", new Vector3(-1.15f, 0.03f, 5.2f), Quaternion.Euler(0f, 175f, 0f), 1.0f);
        SpawnGroundedMenuZombie(root.transform, "MidgroundZombie_R", new Vector3(0.55f, 0.03f, 9.6f), Quaternion.Euler(0f, -168f, 0f), 1.0f);
        SpawnGroundedMenuZombie(root.transform, "DistantZombie", new Vector3(-0.35f, 0.03f, 15.8f), Quaternion.Euler(0f, 180f, 0f), 1.0f);
    }

    // Helper method to build ruined street building.
    private static void BuildRuinedStreetBuilding(
        string name,
        Transform parent,
        Vector3 groundPos,
        Vector3 size,
        Vector3 streetDir,
        Material wallMat,
        Material roofMat,
        Material winMat,
        Material plankMat,
        Material rubbleMat)
    {
        GameObject bldg = new GameObject(name);
        bldg.transform.SetParent(parent, false);

        float halfX = size.x * 0.5f;
        float halfZ = size.z * 0.5f;
        float wallThick = 0.45f;

        // Street-facing facade broken into jagged segments + window gaps
        float faceX = groundPos.x + streetDir.x * (halfX - wallThick * 0.5f);

        // Left & right piers of facade with different broken heights
        CreateBox("FacadePier_A", bldg.transform,
            new Vector3(faceX, size.y * 0.42f, groundPos.z - halfZ * 0.58f),
            Quaternion.identity,
            new Vector3(wallThick, size.y * 0.84f, size.z * 0.34f), wallMat);

        CreateBox("FacadePier_B", bldg.transform,
            new Vector3(faceX, size.y * 0.50f, groundPos.z + halfZ * 0.55f),
            Quaternion.identity,
            new Vector3(wallThick, size.y, size.z * 0.38f), wallMat);

        // Lower wall sill and upper lintel leaving a dark breached opening in the middle
        CreateBox("FacadeSill", bldg.transform,
            new Vector3(faceX, 0.85f, groundPos.z),
            Quaternion.identity,
            new Vector3(wallThick, 1.7f, size.z * 0.36f), wallMat);

        CreateBox("FacadeLintel", bldg.transform,
            new Vector3(faceX, size.y * 0.72f, groundPos.z),
            Quaternion.Euler(0f, 0f, streetDir.x * 4f),
            new Vector3(wallThick, 1.2f, size.z * 0.36f), wallMat);

        // Dark interior backing & boarded planks
        CreateBox("InteriorShadow", bldg.transform,
            new Vector3(groundPos.x, size.y * 0.40f, groundPos.z),
            Quaternion.identity,
            new Vector3(size.x * 0.75f, size.y * 0.80f, size.z * 0.80f), winMat);

        CreateBox("BoardedPlank_1", bldg.transform,
            new Vector3(faceX + streetDir.x * 0.26f, 2.3f, groundPos.z),
            Quaternion.Euler(14f, 0f, 0f),
            new Vector3(0.08f, 0.24f, size.z * 0.38f), plankMat);

        CreateBox("BoardedPlank_2", bldg.transform,
            new Vector3(faceX + streetDir.x * 0.26f, 3.0f, groundPos.z),
            Quaternion.Euler(-11f, 0f, 0f),
            new Vector3(0.08f, 0.24f, size.z * 0.36f), plankMat);

        // Side walls (stepped/jagged)
        CreateBox("SideWall_S", bldg.transform,
            new Vector3(groundPos.x, size.y * 0.45f, groundPos.z - halfZ + wallThick * 0.5f),
            Quaternion.identity,
            new Vector3(size.x, size.y * 0.90f, wallThick), wallMat);

        CreateBox("SideWall_N", bldg.transform,
            new Vector3(groundPos.x, size.y * 0.38f, groundPos.z + halfZ - wallThick * 0.5f),
            Quaternion.identity,
            new Vector3(size.x, size.y * 0.76f, wallThick), wallMat);

        // Collapsed/tilted partial roof
        CreateBox("BrokenRoof_A", bldg.transform,
            new Vector3(groundPos.x - streetDir.x * 0.4f, size.y * 0.88f, groundPos.z + halfZ * 0.35f),
            Quaternion.Euler(-6f, 0f, streetDir.x * 16f),
            new Vector3(size.x * 0.85f, 0.35f, size.z * 0.52f), roofMat);

        CreateBox("BrokenRoof_B", bldg.transform,
            new Vector3(groundPos.x, size.y * 0.78f, groundPos.z - halfZ * 0.38f),
            Quaternion.Euler(8f, 0f, -streetDir.x * 12f),
            new Vector3(size.x * 0.70f, 0.32f, size.z * 0.42f), roofMat);

        // Base rubble spill toward the sidewalk
        CreateRubbleCluster(name + "_Rubble", bldg.transform,
            new Vector3(faceX + streetDir.x * 0.9f, 0.10f, groundPos.z), rubbleMat, plankMat, 5);
    }

    // Helper method to build wrecked car.
    private static void BuildWreckedCar(
        string name,
        Transform parent,
        Vector3 pos,
        Quaternion rot,
        Material bodyMat,
        Material tireMat,
        Material winMat,
        Material headlightMat,
        bool withHeadlightGlow)
    {
        GameObject car = new GameObject(name);
        car.transform.SetParent(parent, false);
        car.transform.position = pos;
        car.transform.rotation = rot;

        CreateBox("Chassis", car.transform, new Vector3(0f, 0.52f, 0f), Quaternion.identity, new Vector3(1.85f, 0.70f, 3.8f), bodyMat);
        CreateBox("Cabin", car.transform, new Vector3(0f, 1.05f, -0.25f), Quaternion.Euler(0f, 0f, 4f), new Vector3(1.58f, 0.55f, 1.9f), bodyMat);
        CreateBox("Windshield", car.transform, new Vector3(0f, 1.02f, 0.72f), Quaternion.Euler(-24f, 0f, 0f), new Vector3(1.42f, 0.45f, 0.08f), winMat);

        Vector3[] wheelOffsets =
        {
            new Vector3(-0.92f, 0.28f, 1.15f),
            new Vector3(0.92f, 0.28f, 1.15f),
            new Vector3(-0.92f, 0.28f, -1.15f),
            new Vector3(0.92f, 0.28f, -1.15f)
        };

        for (int i = 0; i < wheelOffsets.Length; i++)
        {
            CreateCylinder($"Wheel_{i}", car.transform, wheelOffsets[i], Quaternion.Euler(0f, 0f, 90f), new Vector3(0.56f, 0.16f, 0.56f), tireMat);
        }

        if (withHeadlightGlow)
        {
            CreateBox("Headlight_L", car.transform, new Vector3(-0.62f, 0.55f, 1.92f), Quaternion.identity, new Vector3(0.24f, 0.16f, 0.08f), headlightMat);
            CreatePointLight("HeadlightSpot", car.transform, new Vector3(-0.62f, 0.55f, 2.2f), new Color(1.0f, 0.82f, 0.50f), 8f, 10f);
        }
    }

    // Helper method to create rubble cluster.
    private static void CreateRubbleCluster(string name, Transform parent, Vector3 pos, Material rubbleMat, Material plankMat, int count)
    {
        GameObject cluster = new GameObject(name);
        cluster.transform.SetParent(parent, false);
        cluster.transform.position = pos;

        for (int i = 0; i < count; i++)
        {
            float angle = i * 1.37f;
            float r = 0.25f + (i % 3) * 0.45f;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * r, 0.16f + (i % 2) * 0.12f, Mathf.Sin(angle) * r);
            Vector3 scale = new Vector3(0.45f + (i % 3) * 0.25f, 0.28f + (i % 2) * 0.18f, 0.42f + ((i + 1) % 3) * 0.22f);
            Quaternion rot = Quaternion.Euler(i * 19f, i * 47f, i * 13f);
            Material mat = (i % 4 == 3) ? plankMat : rubbleMat;
            CreateBox($"Chunk_{i}", cluster.transform, offset, rot, scale, mat);
        }
    }

    // Helper method to build menu fire.
    private static void BuildMenuFire(string name, Transform parent, Vector3 pos, Material charredMat, Material fireCoreMat, Color lightColor, float intensity, float range)
    {
        GameObject fire = new GameObject(name);
        fire.transform.SetParent(parent, false);
        fire.transform.position = pos;

        CreateCylinder("Log_1", fire.transform, new Vector3(-0.12f, 0.12f, 0f), Quaternion.Euler(15f, 25f, 75f), new Vector3(0.16f, 0.45f, 0.16f), charredMat);
        CreateCylinder("Log_2", fire.transform, new Vector3(0.12f, 0.12f, 0.08f), Quaternion.Euler(-15f, -35f, 78f), new Vector3(0.16f, 0.45f, 0.16f), charredMat);
        CreateBox("EmberCore", fire.transform, new Vector3(0f, 0.22f, 0f), Quaternion.Euler(12f, 30f, 18f), new Vector3(0.32f, 0.36f, 0.32f), fireCoreMat);

        CreatePointLight("FireLight", fire.transform, new Vector3(0f, 0.9f, 0f), lightColor, intensity, range);
    }

    // Helper method to spawn grounded menu zombie.
    private static void SpawnGroundedMenuZombie(Transform parent, string name, Vector3 groundPos, Quaternion rot, float scale)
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
        zombie.transform.rotation = rot;
        zombie.transform.localScale = Vector3.one * scale;

        // Strip gameplay scripts/colliders/navmesh so only Visual + Animator (Idle) remain
        RemoveIfPresent<ZombieController>(zombie);
        RemoveIfPresent<ZombieAttack>(zombie);
        RemoveIfPresent<ZombieHealth>(zombie);
        RemoveIfPresent<ZombieAudio>(zombie);
        RemoveIfPresent<NavMeshAgent>(zombie);
        RemoveIfPresent<Collider>(zombie);
        RemoveIfPresent<AudioSource>(zombie);

        MeshRenderer rootMr = zombie.GetComponent<MeshRenderer>();
        if (rootMr != null)
        {
            rootMr.enabled = false;
        }

        // Visual child in Zombie.prefab is offset by localPosition.y = -1f; compensate so feet stand on groundPos.y
        Transform visual = zombie.transform.Find("Visual");
        float yOffset = visual != null ? -visual.localPosition.y * scale : 1f * scale;
        zombie.transform.position = new Vector3(groundPos.x, groundPos.y + yOffset, groundPos.z);
    }

    // Helper method to polish main menu ui.
    private static void PolishMainMenuUI()
    {
        GameObject canvasObj = GameObject.Find("MainMenuCanvas");
        if (canvasObj == null)
        {
            Debug.LogWarning("MainMenuCanvas not found in MainMenu.");
            return;
        }

        Transform root = canvasObj.transform;

        // Remove the stray white slash beside the title
        DestroyChildIfExists(root, "TitleAccentSlash");

        // Darken behind the title & buttons so text is crisp and readable
        Transform backdrop = root.Find("LeftBackdrop");
        if (backdrop != null)
        {
            Image bg = backdrop.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.02f, 0.02f, 0.03f, 0.85f);
                EditorUtility.SetDirty(bg);
            }

            RectTransform rt = backdrop.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(520f, 0f);
            }
        }

        // Ensure Level Select buttons display only "Level 1" to "Level 5"
        for (int i = 1; i <= LevelData.MaxLevel; i++)
        {
            Transform btnTr = FindDeepChild(root, $"Level{i}Button");
            if (btnTr != null)
            {
                Text lbl = btnTr.GetComponentInChildren<Text>(true);
                if (lbl != null)
                {
                    lbl.text = $"Level {i}";
                    EditorUtility.SetDirty(lbl);
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // 2. LEVEL 01: DESTROYED BUILDINGS + NAVMESH REBAKE
    // -------------------------------------------------------------------------
    private static void UpdateLevel01Scene()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        DestroyIfExists("DestroyedBuildingsStep18");
        GameObject destroyedRoot = new GameObject("DestroyedBuildingsStep18");
        destroyedRoot.isStatic = true;

        Material wallMat = CreateUrpMat($"{MatFolder}/Mat_L1RuinedWall.mat", new Color(0.28f, 0.27f, 0.25f), 0.0f, 0.10f);
        Material interiorMat = CreateUrpMat($"{MatFolder}/Mat_L1DarkInterior.mat", new Color(0.06f, 0.06f, 0.07f), 0.0f, 0.12f);
        Material roofMat = CreateUrpMat($"{MatFolder}/Mat_L1BrokenRoof.mat", new Color(0.20f, 0.16f, 0.14f), 0.1f, 0.15f);
        Material plankMat = CreateUrpMat($"{MatFolder}/Mat_L1BoardPlank.mat", new Color(0.23f, 0.15f, 0.09f), 0.0f, 0.10f);
        Material rubbleMat = CreateUrpMat($"{MatFolder}/Mat_L1Rubble.mat", new Color(0.26f, 0.25f, 0.23f), 0.0f, 0.08f);

        string[] targetBuildings =
        {
            "House_NW", "House_NE", "House_SW", "House_SE",
            "Building_01", "Building_02", "Building_03", "Building_04"
        };

        // Hide intact upgraded overlays if EnvironmentUpgrade exists so destroyed shells are visible
        GameObject envUpgrade = GameObject.Find("EnvironmentUpgrade");
        if (envUpgrade != null)
        {
            foreach (string bName in targetBuildings)
            {
                Transform upg = envUpgrade.transform.Find(bName + "_Upgraded");
                if (upg != null)
                {
                    upg.gameObject.SetActive(false);
                }
            }
        }

        int rebuiltCount = 0;
        foreach (string bName in targetBuildings)
        {
            GameObject bObj = GameObject.Find(bName);
            if (bObj == null)
            {
                continue;
            }

            Vector3 center = bObj.transform.position;
            Vector3 size = bObj.transform.localScale;
            if (size.x < 1f || size.z < 1f)
            {
                continue;
            }

            // Disable intact solid box visuals & collider; our destroyed shell keeps the exact same footprint
            MeshRenderer mr = bObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
            Collider col = bObj.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            for (int c = 0; c < bObj.transform.childCount; c++)
            {
                bObj.transform.GetChild(c).gameObject.SetActive(false);
            }

            Vector3 groundPos = new Vector3(center.x, 0f, center.z);
            Vector3 frontDir = Mathf.Abs(center.z) >= Mathf.Abs(center.x)
                ? (center.z >= 0f ? Vector3.back : Vector3.forward)
                : (center.x >= 0f ? Vector3.left : Vector3.right);

            BuildDestroyedLevelBuilding(bName + "_Destroyed", destroyedRoot.transform, groundPos, size, frontDir, wallMat, interiorMat, roofMat, plankMat, rubbleMat);
            rebuiltCount++;
        }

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
        Debug.Log($"Level01 updated: {rebuiltCount} buildings converted to destroyed ruins and NavMesh rebaked.");
    }

    // Helper method to build destroyed level building.
    private static void BuildDestroyedLevelBuilding(
        string name,
        Transform parent,
        Vector3 groundPos,
        Vector3 size,
        Vector3 frontDir,
        Material wallMat,
        Material interiorMat,
        Material roofMat,
        Material plankMat,
        Material rubbleMat)
    {
        GameObject root = new GameObject(name);
        root.isStatic = true;
        root.transform.SetParent(parent, false);

        float wallThick = 0.50f;
        bool frontAlongZ = Mathf.Abs(frontDir.z) > 0.5f;
        float width = frontAlongZ ? size.x : size.z;
        float depth = frontAlongZ ? size.z : size.x;
        float height = size.y;

        Vector3 rightAxis = frontAlongZ ? Vector3.right : Vector3.forward;
        Vector3 backDir = -frontDir;

        // Solid NavMesh-carving footprint collider matching original building bounds so pickups/spawns/gate stay identical
        GameObject footprint = new GameObject("FootprintCollider");
        footprint.isStatic = true;
        footprint.transform.SetParent(root.transform, false);
        footprint.transform.position = groundPos + new Vector3(0f, height * 0.45f, 0f);
        BoxCollider footCol = footprint.AddComponent<BoxCollider>();
        footCol.size = new Vector3(size.x, height * 0.9f, size.z);

        // Dark recessed interior core (slightly smaller than outer walls so wall holes reveal dark interior)
        CreateStaticBox("DarkInterior", root.transform,
            groundPos + new Vector3(0f, height * 0.36f, 0f),
            Quaternion.identity,
            new Vector3(Mathf.Max(1f, size.x - 1.1f), height * 0.72f, Mathf.Max(1f, size.z - 1.1f)),
            interiorMat, false);

        // Front wall: left/right jagged piers, sill + broken lintel creating a breached hole + boarded window
        Vector3 frontCenter = groundPos + frontDir * (depth * 0.5f - wallThick * 0.5f);
        Vector3 pierScale = frontAlongZ
            ? new Vector3(width * 0.32f, height * 0.92f, wallThick)
            : new Vector3(wallThick, height * 0.92f, width * 0.32f);

        CreateStaticBox("FrontPier_L", root.transform,
            frontCenter - rightAxis * (width * 0.34f) + new Vector3(0f, height * 0.46f, 0f),
            Quaternion.identity, pierScale, wallMat, true);

        Vector3 pierRScale = frontAlongZ
            ? new Vector3(width * 0.30f, height * 0.74f, wallThick)
            : new Vector3(wallThick, height * 0.74f, width * 0.30f);

        CreateStaticBox("FrontPier_R", root.transform,
            frontCenter + rightAxis * (width * 0.35f) + new Vector3(0f, height * 0.37f, 0f),
            Quaternion.identity, pierRScale, wallMat, true);

        // Lower sill (breach gap above it)
        Vector3 sillScale = frontAlongZ
            ? new Vector3(width * 0.38f, 1.15f, wallThick)
            : new Vector3(wallThick, 1.15f, width * 0.38f);
        CreateStaticBox("FrontSill", root.transform,
            frontCenter + new Vector3(0f, 0.575f, 0f),
            Quaternion.identity, sillScale, wallMat, true);

        // Boarded planks across the breached window/hole
        Vector3 plankScale = frontAlongZ
            ? new Vector3(width * 0.42f, 0.22f, 0.08f)
            : new Vector3(0.08f, 0.22f, width * 0.42f);
        CreateStaticBox("BoardPlank_1", root.transform,
            frontCenter + frontDir * (wallThick * 0.55f) + new Vector3(0f, 1.85f, 0f),
            Quaternion.Euler(0f, 0f, frontAlongZ ? 12f : 0f), plankScale, plankMat, false);
        CreateStaticBox("BoardPlank_2", root.transform,
            frontCenter + frontDir * (wallThick * 0.55f) + new Vector3(0f, 2.45f, 0f),
            Quaternion.Euler(0f, 0f, frontAlongZ ? -9f : 0f), plankScale, plankMat, false);

        // Back wall (jagged stepped heights)
        Vector3 backCenter = groundPos + backDir * (depth * 0.5f - wallThick * 0.5f);
        Vector3 backLScale = frontAlongZ
            ? new Vector3(width * 0.55f, height * 0.85f, wallThick)
            : new Vector3(wallThick, height * 0.85f, width * 0.55f);
        CreateStaticBox("BackWall_A", root.transform,
            backCenter - rightAxis * (width * 0.22f) + new Vector3(0f, height * 0.425f, 0f),
            Quaternion.identity, backLScale, wallMat, true);

        Vector3 backRScale = frontAlongZ
            ? new Vector3(width * 0.45f, height * 0.58f, wallThick)
            : new Vector3(wallThick, height * 0.58f, width * 0.45f);
        CreateStaticBox("BackWall_B", root.transform,
            backCenter + rightAxis * (width * 0.27f) + new Vector3(0f, height * 0.29f, 0f),
            Quaternion.identity, backRScale, wallMat, true);

        // Side walls with jagged top step
        Vector3 sideScale = frontAlongZ
            ? new Vector3(wallThick, height * 0.80f, depth)
            : new Vector3(depth, height * 0.80f, wallThick);
        CreateStaticBox("SideWall_L", root.transform,
            groundPos - rightAxis * (width * 0.5f - wallThick * 0.5f) + new Vector3(0f, height * 0.40f, 0f),
            Quaternion.identity, sideScale, wallMat, true);

        Vector3 sideRScale = frontAlongZ
            ? new Vector3(wallThick, height * 0.68f, depth * 0.82f)
            : new Vector3(depth * 0.82f, height * 0.68f, wallThick);
        CreateStaticBox("SideWall_R", root.transform,
            groundPos + rightAxis * (width * 0.5f - wallThick * 0.5f) - frontDir * (depth * 0.09f) + new Vector3(0f, height * 0.34f, 0f),
            Quaternion.identity, sideRScale, wallMat, true);

        // Broken & collapsed roof slabs
        Vector3 roofAScale = frontAlongZ
            ? new Vector3(width * 0.58f, 0.32f, depth * 0.56f)
            : new Vector3(depth * 0.56f, 0.32f, width * 0.58f);
        CreateStaticBox("BrokenRoof_A", root.transform,
            groundPos - rightAxis * (width * 0.18f) + new Vector3(0f, height * 0.86f, 0f),
            Quaternion.Euler(8f, 0f, -14f), roofAScale, roofMat, false);

        Vector3 roofBScale = frontAlongZ
            ? new Vector3(width * 0.44f, 0.28f, depth * 0.48f)
            : new Vector3(depth * 0.48f, 0.28f, width * 0.44f);
        CreateStaticBox("BrokenRoof_B", root.transform,
            groundPos + rightAxis * (width * 0.22f) + new Vector3(0f, height * 0.72f, 0f),
            Quaternion.Euler(-10f, 0f, 18f), roofBScale, roofMat, false);

        // Rubble tucked right along the building's front base (inside/at edge so walkways stay clear)
        Vector3 rubbleBase = frontCenter + frontDir * 0.35f;
        for (int i = 0; i < 4; i++)
        {
            float t = (i - 1.5f) * (width * 0.20f);
            Vector3 rPos = rubbleBase + rightAxis * t + new Vector3(0f, 0.18f + (i % 2) * 0.10f, 0f);
            Vector3 rScale = new Vector3(0.55f + (i % 2) * 0.25f, 0.32f, 0.50f);
            CreateStaticBox($"WallRubble_{i}", root.transform, rPos, Quaternion.Euler(i * 15f, i * 35f, i * 11f), rScale, rubbleMat, false);
        }
    }

    // -------------------------------------------------------------------------
    // SHARED HELPERS
    // -------------------------------------------------------------------------
    private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create static box.
    private static GameObject CreateStaticBox(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = scale;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create cylinder.
    private static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create point light.
    private static void CreatePointLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        Light light = obj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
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

    private static void RemoveIfPresent<T>(GameObject obj) where T : Component
    {
        foreach (T comp in obj.GetComponentsInChildren<T>(true))
        {
            Object.DestroyImmediate(comp);
        }
    }

    // Helper method to find deep child.
    private static Transform FindDeepChild(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindDeepChild(parent.GetChild(i), name);
            if (result != null) return result;
        }
        return null;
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

    // Helper method to destroy child if exists.
    private static void DestroyChildIfExists(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
        {
            Object.DestroyImmediate(child.gameObject);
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
