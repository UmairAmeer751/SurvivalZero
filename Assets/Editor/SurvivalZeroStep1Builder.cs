// Editor tool (SurvivalZero > Build Step 1).
// Sets up the base Level01 scene, ground, NavMesh, player, zombies, and pickups.
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep1Builder
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";

    // Runs the 'SurvivalZero/Build Step 1' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 1")]
    public static void BuildStep1()
    {
        EnsureFolder("Assets", "Scenes");
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets", "Prefabs");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material groundMat = CreateOrLoadMaterial("Mat_Ground", new Color(0.36f, 0.42f, 0.30f));
        Material wallMat = CreateOrLoadMaterial("Mat_Wall", new Color(0.28f, 0.30f, 0.33f));
        Material buildingMat = CreateOrLoadMaterial("Mat_Building", new Color(0.55f, 0.50f, 0.44f));
        Material rampMat = CreateOrLoadMaterial("Mat_Ramp", new Color(0.62f, 0.45f, 0.28f));
        Material playerMat = CreateOrLoadMaterial("Mat_Player", new Color(0.20f, 0.55f, 0.90f));
        Material zombieMat = CreateOrLoadMaterial("Mat_Zombie", new Color(0.30f, 0.72f, 0.32f));

        CreateLight();
        GameObject ground = CreateEnvironment(groundMat, wallMat, buildingMat, rampMat);

        NavMeshSurface surface = ground.AddComponent<NavMeshSurface>();
        surface.BuildNavMesh();

        GameObject player = CreatePlayer(playerMat);
        CreateCameraRig(player.transform);

        GameObject zombiePrefab = CreateZombiePrefab(zombieMat);
        CreateSpawnManager(zombiePrefab);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 1 built and saved to " + ScenePath);
    }

    // Helper method to create light.
    private static void CreateLight()
    {
        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    // Helper method to create environment.
    private static GameObject CreateEnvironment(Material groundMat, Material wallMat, Material buildingMat, Material rampMat)
    {
        GameObject ground = CreateStaticBox("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), groundMat);

        GameObject wallsRoot = new GameObject("BoundaryWalls");
        wallsRoot.isStatic = true;
        CreateStaticBox("Wall_North", new Vector3(0f, 2f, 30.5f), new Vector3(62f, 4f, 1f), wallMat, wallsRoot.transform);
        CreateStaticBox("Wall_South", new Vector3(0f, 2f, -30.5f), new Vector3(62f, 4f, 1f), wallMat, wallsRoot.transform);
        CreateStaticBox("Wall_East", new Vector3(30.5f, 2f, 0f), new Vector3(1f, 4f, 60f), wallMat, wallsRoot.transform);
        CreateStaticBox("Wall_West", new Vector3(-30.5f, 2f, 0f), new Vector3(1f, 4f, 60f), wallMat, wallsRoot.transform);

        GameObject buildingsRoot = new GameObject("Buildings");
        buildingsRoot.isStatic = true;
        CreateStaticBox("Building_01", new Vector3(-14f, 3f, 12f), new Vector3(8f, 6f, 8f), buildingMat, buildingsRoot.transform);
        CreateStaticBox("Building_02", new Vector3(15f, 4f, 14f), new Vector3(10f, 8f, 7f), buildingMat, buildingsRoot.transform);
        CreateStaticBox("Building_03", new Vector3(-16f, 2.5f, -14f), new Vector3(7f, 5f, 9f), buildingMat, buildingsRoot.transform);
        CreateStaticBox("Platform_RampTop", new Vector3(12f, 1.25f, -10f), new Vector3(6f, 2.5f, 6f), buildingMat, buildingsRoot.transform);

        GameObject ramp = CreateStaticBox("Ramp", new Vector3(12f, 1.1f, -3.2f), new Vector3(4f, 0.4f, 8f), rampMat);
        ramp.transform.rotation = Quaternion.Euler(18.5f, 0f, 0f);

        return ground;
    }

    // Helper method to create static box.
    private static GameObject CreateStaticBox(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.position = pos;
        box.transform.localScale = scale;
        box.isStatic = true;
        if (parent != null)
        {
            box.transform.SetParent(parent, true);
        }

        if (mat != null)
        {
            box.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        return box;
    }

    // Helper method to create player.
    private static GameObject CreatePlayer(Material playerMat)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 1f, 0f);

        CapsuleCollider defaultCollider = player.GetComponent<CapsuleCollider>();
        if (defaultCollider != null)
        {
            Object.DestroyImmediate(defaultCollider);
        }

        if (playerMat != null)
        {
            player.GetComponent<MeshRenderer>().sharedMaterial = playerMat;
        }

        player.AddComponent<CharacterController>();
        player.AddComponent<PlayerInput>();
        player.AddComponent<PlayerController>();

        return player;
    }

    // Helper method to create camera rig.
    private static void CreateCameraRig(Transform playerTransform)
    {
        GameObject mainCamObj = new GameObject("Main Camera");
        mainCamObj.tag = "MainCamera";
        mainCamObj.transform.position = new Vector3(0f, 3f, -7f);
        mainCamObj.AddComponent<Camera>();
        mainCamObj.AddComponent<AudioListener>();
        mainCamObj.AddComponent<CinemachineBrain>();

        GameObject orbitCamObj = new GameObject("OrbitCamera");
        CinemachineCamera cmCam = orbitCamObj.AddComponent<CinemachineCamera>();
        cmCam.Follow = playerTransform;
        cmCam.LookAt = playerTransform;

        CinemachineOrbitalFollow orbital = orbitCamObj.AddComponent<CinemachineOrbitalFollow>();
        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbital.Radius = 7f;
        orbital.VerticalAxis.Range = new Vector2(-10f, 65f);
        orbital.VerticalAxis.Value = 20f;

        CinemachineRotationComposer composer = orbitCamObj.AddComponent<CinemachineRotationComposer>();
        composer.TargetOffset = new Vector3(0f, 1.2f, 0f);

        orbitCamObj.AddComponent<OrbitCameraInput>();
    }

    // Helper method to create zombie prefab.
    private static GameObject CreateZombiePrefab(Material zombieMat)
    {
        GameObject zombie = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        zombie.name = "Zombie";
        if (zombieMat != null)
        {
            zombie.GetComponent<MeshRenderer>().sharedMaterial = zombieMat;
        }

        NavMeshAgent agent = zombie.AddComponent<NavMeshAgent>();
        agent.speed = 3.5f;
        agent.stoppingDistance = 1.2f;

        zombie.AddComponent<ZombieController>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(zombie, ZombiePrefabPath);
        Object.DestroyImmediate(zombie);
        return prefab;
    }

    // Helper method to create spawn manager.
    private static void CreateSpawnManager(GameObject zombiePrefab)
    {
        GameObject spawnerObj = new GameObject("SpawnManager");
        SpawnManager spawner = spawnerObj.AddComponent<SpawnManager>();

        SerializedObject so = new SerializedObject(spawner);
        so.FindProperty("zombiePrefab").objectReferenceValue = zombiePrefab;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Helper method to create or load material.
    private static Material CreateOrLoadMaterial(string name, Color color)
    {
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
