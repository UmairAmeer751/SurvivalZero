// Editor tool (SurvivalZero > Build Step 8).
// Decorates Level01 with town roads, houses, trees, cars, lamps, and rebakes NavMesh.
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep8Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string TownMatFolder = "Assets/Materials/Town";

    // Runs the 'SurvivalZero/Build Step 8' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 8")]
    public static void BuildStep8()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Town");

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("TownDecorations");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject root = new GameObject("TownDecorations");
        root.isStatic = true;

        Material roadMat = CreateMat("Mat_Road", new Color(0.18f, 0.19f, 0.21f));
        Material lineMat = CreateMat("Mat_LaneLine", new Color(0.95f, 0.85f, 0.25f));
        Material grassMat = CreateMat("Mat_GrassPatch", new Color(0.26f, 0.56f, 0.24f));
        Material trunkMat = CreateMat("Mat_Wood", new Color(0.42f, 0.26f, 0.14f));
        Material leafMat = CreateMat("Mat_Leaves", new Color(0.18f, 0.58f, 0.22f));
        Material roofRedMat = CreateMat("Mat_RoofRed", new Color(0.75f, 0.22f, 0.18f));
        Material roofBlueMat = CreateMat("Mat_RoofBlue", new Color(0.20f, 0.36f, 0.68f));
        Material roofOrangeMat = CreateMat("Mat_RoofOrange", new Color(0.85f, 0.48f, 0.16f));
        Material doorMat = CreateMat("Mat_Door", new Color(0.32f, 0.18f, 0.10f));
        Material windowMat = CreateMat("Mat_Window", new Color(0.55f, 0.82f, 0.95f));
        Material lampPoleMat = CreateMat("Mat_LampPole", new Color(0.22f, 0.24f, 0.26f));
        Material lampGlowMat = CreateMat("Mat_LampGlow", new Color(1.0f, 0.92f, 0.55f));
        Material tireMat = CreateMat("Mat_Tire", new Color(0.10f, 0.10f, 0.12f));
        Material crateMat = CreateMat("Mat_Crate", new Color(0.64f, 0.44f, 0.22f));
        Material barrelMat = CreateMat("Mat_Barrel", new Color(0.22f, 0.48f, 0.72f));

        Material[] houseWallMats =
        {
            CreateMat("Mat_HouseCream", new Color(0.92f, 0.86f, 0.70f)),
            CreateMat("Mat_HouseMint", new Color(0.65f, 0.85f, 0.76f)),
            CreateMat("Mat_HouseCoral", new Color(0.90f, 0.58f, 0.50f)),
            CreateMat("Mat_HouseSky", new Color(0.62f, 0.76f, 0.90f))
        };

        Material[] carMats =
        {
            CreateMat("Mat_CarRed", new Color(0.85f, 0.20f, 0.20f)),
            CreateMat("Mat_CarYellow", new Color(0.95f, 0.78f, 0.18f)),
            CreateMat("Mat_CarTeal", new Color(0.16f, 0.68f, 0.68f))
        };

        BuildRoadsAndGrass(root.transform, roadMat, lineMat, grassMat);
        DressExistingBuildings(root.transform, roofRedMat, roofBlueMat, roofOrangeMat, doorMat, windowMat);
        BuildCornerHouses(root.transform, houseWallMats, roofRedMat, roofBlueMat, roofOrangeMat, doorMat, windowMat);
        BuildTrees(root.transform, trunkMat, leafMat);
        BuildParkedCars(root.transform, carMats, tireMat, windowMat);
        BuildStreetLamps(root.transform, lampPoleMat, lampGlowMat);
        BuildFences(root.transform, trunkMat);
        BuildCratesAndBarrels(root.transform, crateMat, barrelMat);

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

        Debug.Log("SurvivalZero Step 8 complete: Level01 decorated as a colorful small town and NavMesh rebaked.");
    }

    // Helper method to build roads and grass.
    private static void BuildRoadsAndGrass(Transform parent, Material roadMat, Material lineMat, Material grassMat)
    {
        CreateDecoBox("Grass_NW", parent, new Vector3(-16.5f, 0.005f, 17.5f), new Vector3(25f, 0.01f, 23f), grassMat, false);
        CreateDecoBox("Grass_NE", parent, new Vector3(16.5f, 0.005f, 17.5f), new Vector3(25f, 0.01f, 23f), grassMat, false);
        CreateDecoBox("Grass_SW", parent, new Vector3(-16.5f, 0.005f, -14.5f), new Vector3(25f, 0.01f, 29f), grassMat, false);
        CreateDecoBox("Grass_SE", parent, new Vector3(16.5f, 0.005f, -14.5f), new Vector3(25f, 0.01f, 29f), grassMat, false);

        CreateDecoBox("Road_NS", parent, new Vector3(0f, 0.012f, 0f), new Vector3(6f, 0.02f, 59f), roadMat, false);
        CreateDecoBox("Road_EW", parent, new Vector3(0f, 0.014f, 3f), new Vector3(59f, 0.02f, 5f), roadMat, false);

        for (float z = -26f; z <= 26f; z += 4f)
        {
            if (z > 0f && z < 6f)
            {
                continue;
            }
            CreateDecoBox($"Lane_NS_{z}", parent, new Vector3(0f, 0.025f, z), new Vector3(0.22f, 0.01f, 2f), lineMat, false);
        }

        for (float x = -26f; x <= 26f; x += 4f)
        {
            if (x > -3.5f && x < 3.5f)
            {
                continue;
            }
            CreateDecoBox($"Lane_EW_{x}", parent, new Vector3(x, 0.026f, 3f), new Vector3(2f, 0.01f, 0.22f), lineMat, false);
        }
    }

    // Helper method to dress existing buildings.
    private static void DressExistingBuildings(Transform parent, Material roof1, Material roof2, Material roof3, Material doorMat, Material winMat)
    {
        AddHouseDetails("Building_01_Details", parent, new Vector3(-14f, 0f, 12f), new Vector3(8f, 6f, 8f), roof1, doorMat, winMat, Vector3.right);
        AddHouseDetails("Building_02_Details", parent, new Vector3(15f, 0f, 14f), new Vector3(10f, 8f, 7f), roof2, doorMat, winMat, Vector3.back);
        AddHouseDetails("Building_03_Details", parent, new Vector3(-16f, 0f, -14f), new Vector3(7f, 5f, 9f), roof3, doorMat, winMat, Vector3.right);
    }

    // Helper method to build corner houses.
    private static void BuildCornerHouses(Transform parent, Material[] wallMats, Material roof1, Material roof2, Material roof3, Material doorMat, Material winMat)
    {
        CreateHouse("House_NW", parent, new Vector3(-23f, 0f, 23f), new Vector3(7f, 4.5f, 6f), wallMats[0], roof2, doorMat, winMat, Vector3.back);
        CreateHouse("House_NE", parent, new Vector3(23f, 0f, 23f), new Vector3(6.5f, 5f, 6.5f), wallMats[1], roof1, doorMat, winMat, Vector3.back);
        CreateHouse("House_SW", parent, new Vector3(-24f, 0f, -24f), new Vector3(6f, 4f, 6f), wallMats[2], roof3, doorMat, winMat, Vector3.forward);
        CreateHouse("House_SE", parent, new Vector3(23f, 0f, -22f), new Vector3(7f, 5f, 6f), wallMats[3], roof1, doorMat, winMat, Vector3.forward);
    }

    // Helper method to create house.
    private static void CreateHouse(string name, Transform parent, Vector3 groundPos, Vector3 size, Material wallMat, Material roofMat, Material doorMat, Material winMat, Vector3 frontDir)
    {
        GameObject house = CreateDecoBox(name, parent, groundPos + new Vector3(0f, size.y * 0.5f, 0f), size, wallMat, true);
        AddHouseDetails(name + "_Details", house.transform, groundPos, size, roofMat, doorMat, winMat, frontDir);
    }

    // Helper method to add house details.
    private static void AddHouseDetails(string name, Transform parent, Vector3 groundPos, Vector3 size, Material roofMat, Material doorMat, Material winMat, Vector3 frontDir)
    {
        GameObject details = new GameObject(name);
        details.isStatic = true;
        details.transform.SetParent(parent, true);

        CreateDecoBox("RoofBase", details.transform, groundPos + new Vector3(0f, size.y + 0.35f, 0f), new Vector3(size.x + 0.6f, 0.7f, size.z + 0.6f), roofMat, true);
        CreateDecoBox("RoofTop", details.transform, groundPos + new Vector3(0f, size.y + 0.95f, 0f), new Vector3(size.x * 0.65f, 0.6f, size.z * 0.65f), roofMat, true);

        float offset = (Mathf.Abs(frontDir.x) > 0.5f ? size.x : size.z) * 0.5f + 0.05f;
        Vector3 doorPos = groundPos + frontDir * offset + new Vector3(0f, 1.1f, 0f);
        Vector3 doorScale = Mathf.Abs(frontDir.x) > 0.5f ? new Vector3(0.12f, 2.2f, 1.2f) : new Vector3(1.2f, 2.2f, 0.12f);
        CreateDecoBox("Door", details.transform, doorPos, doorScale, doorMat, false);

        Vector3 sideAxis = Mathf.Abs(frontDir.x) > 0.5f ? Vector3.forward : Vector3.right;
        Vector3 winScale = Mathf.Abs(frontDir.x) > 0.5f ? new Vector3(0.12f, 1.0f, 1.1f) : new Vector3(1.1f, 1.0f, 0.12f);
        CreateDecoBox("Window_L", details.transform, groundPos + frontDir * offset + sideAxis * 1.8f + new Vector3(0f, 2.6f, 0f), winScale, winMat, false);
        CreateDecoBox("Window_R", details.transform, groundPos + frontDir * offset - sideAxis * 1.8f + new Vector3(0f, 2.6f, 0f), winScale, winMat, false);
    }

    // Helper method to build trees.
    private static void BuildTrees(Transform parent, Material trunkMat, Material leafMat)
    {
        Vector3[] treePositions =
        {
            new Vector3(-26f, 0f, 9f),
            new Vector3(-26f, 0f, -4f),
            new Vector3(26f, 0f, 9f),
            new Vector3(26f, 0f, -5f),
            new Vector3(-7f, 0f, 22f),
            new Vector3(8f, 0f, 22f),
            new Vector3(-7f, 0f, -22f),
            new Vector3(8f, 0f, -22f)
        };

        for (int i = 0; i < treePositions.Length; i++)
        {
            GameObject tree = new GameObject($"Tree_{i + 1}");
            tree.isStatic = true;
            tree.transform.SetParent(parent, true);

            Vector3 p = treePositions[i];
            CreateDecoCylinder("Trunk", tree.transform, p + new Vector3(0f, 1.2f, 0f), new Vector3(0.55f, 1.2f, 0.55f), trunkMat, true);
            CreateDecoSphere("Canopy_Low", tree.transform, p + new Vector3(0f, 3.0f, 0f), new Vector3(2.8f, 2.2f, 2.8f), leafMat, false);
            CreateDecoSphere("Canopy_Top", tree.transform, p + new Vector3(0f, 4.3f, 0f), new Vector3(1.9f, 1.7f, 1.9f), leafMat, false);
        }
    }

    // Helper method to build parked cars.
    private static void BuildParkedCars(Transform parent, Material[] carMats, Material tireMat, Material windowMat)
    {
        CreateCar("Car_01", parent, new Vector3(-4.4f, 0f, 12f), 0f, carMats[0], tireMat, windowMat);
        CreateCar("Car_02", parent, new Vector3(4.4f, 0f, -15f), 180f, carMats[1], tireMat, windowMat);
        CreateCar("Car_03", parent, new Vector3(19f, 0f, 4.8f), -90f, carMats[2], tireMat, windowMat);
    }

    // Helper method to create car.
    private static void CreateCar(string name, Transform parent, Vector3 pos, float yRot, Material bodyMat, Material tireMat, Material winMat)
    {
        GameObject car = new GameObject(name);
        car.isStatic = true;
        car.transform.SetParent(parent, true);
        car.transform.position = pos;
        car.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

        CreateDecoBox("Body", car.transform, pos + new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 0.7f, 3.8f), bodyMat, true, true);
        CreateDecoBox("Cabin", car.transform, pos + new Vector3(0f, 1.15f, -0.2f), new Vector3(1.6f, 0.55f, 2.0f), winMat, true, true);

        Vector3[] wheelOffsets =
        {
            new Vector3(-0.95f, 0.3f, 1.15f),
            new Vector3(0.95f, 0.3f, 1.15f),
            new Vector3(-0.95f, 0.3f, -1.15f),
            new Vector3(0.95f, 0.3f, -1.15f)
        };
        for (int i = 0; i < wheelOffsets.Length; i++)
        {
            GameObject wheel = CreateDecoCylinder($"Wheel_{i}", car.transform, pos + wheelOffsets[i], new Vector3(0.6f, 0.15f, 0.6f), tireMat, false, true);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        car.transform.position = pos;
        car.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
    }

    // Helper method to build street lamps.
    private static void BuildStreetLamps(Transform parent, Material poleMat, Material glowMat)
    {
        float[] zPoints = { -18f, -6f, 10f, 20f };
        for (int i = 0; i < zPoints.Length; i++)
        {
            float z = zPoints[i];
            CreateLamp($"Lamp_L_{i}", parent, new Vector3(-3.6f, 0f, z), 1f, poleMat, glowMat);
            CreateLamp($"Lamp_R_{i}", parent, new Vector3(3.6f, 0f, z), -1f, poleMat, glowMat);
        }
    }

    // Helper method to create lamp.
    private static void CreateLamp(string name, Transform parent, Vector3 pos, float inwardSign, Material poleMat, Material glowMat)
    {
        GameObject lamp = new GameObject(name);
        lamp.isStatic = true;
        lamp.transform.SetParent(parent, true);

        CreateDecoCylinder("Pole", lamp.transform, pos + new Vector3(0f, 2.2f, 0f), new Vector3(0.18f, 2.2f, 0.18f), poleMat, true);
        CreateDecoBox("Arm", lamp.transform, pos + new Vector3(inwardSign * 0.45f, 4.35f, 0f), new Vector3(1.0f, 0.12f, 0.12f), poleMat, false);
        CreateDecoBox("Bulb", lamp.transform, pos + new Vector3(inwardSign * 0.85f, 4.2f, 0f), new Vector3(0.35f, 0.2f, 0.35f), glowMat, false);
    }

    // Helper method to build fences.
    private static void BuildFences(Transform parent, Material woodMat)
    {
        BuildFenceRow("Fence_NW", parent, new Vector3(-20f, 0f, 18f), Vector3.right, 4, woodMat);
        BuildFenceRow("Fence_SE", parent, new Vector3(18f, 0f, -17f), Vector3.right, 4, woodMat);
    }

    // Helper method to build fence row.
    private static void BuildFenceRow(string name, Transform parent, Vector3 start, Vector3 dir, int segments, Material mat)
    {
        GameObject fence = new GameObject(name);
        fence.isStatic = true;
        fence.transform.SetParent(parent, true);

        for (int i = 0; i <= segments; i++)
        {
            CreateDecoBox($"Post_{i}", fence.transform, start + dir * (i * 2f) + new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 1.2f, 0.18f), mat, true);
            if (i < segments)
            {
                Vector3 mid = start + dir * (i * 2f + 1f);
                CreateDecoBox($"RailTop_{i}", fence.transform, mid + new Vector3(0f, 0.9f, 0f), new Vector3(2f, 0.12f, 0.1f), mat, true);
                CreateDecoBox($"RailBot_{i}", fence.transform, mid + new Vector3(0f, 0.45f, 0f), new Vector3(2f, 0.12f, 0.1f), mat, false);
            }
        }
    }

    // Helper method to build crates and barrels.
    private static void BuildCratesAndBarrels(Transform parent, Material crateMat, Material barrelMat)
    {
        CreateDecoBox("Crate_01", parent, new Vector3(-9.2f, 0.5f, 14f), Vector3.one, crateMat, true);
        CreateDecoBox("Crate_02", parent, new Vector3(-9.2f, 0.45f, 15.3f), new Vector3(0.9f, 0.9f, 0.9f), crateMat, true);
        CreateDecoBox("Crate_03", parent, new Vector3(21f, 0.5f, 12f), Vector3.one, crateMat, true);
        CreateDecoBox("Crate_04", parent, new Vector3(-11.5f, 0.5f, -16f), Vector3.one, crateMat, true);

        CreateDecoCylinder("Barrel_01", parent, new Vector3(21.2f, 0.55f, 13.4f), new Vector3(0.75f, 0.55f, 0.75f), barrelMat, true);
        CreateDecoCylinder("Barrel_02", parent, new Vector3(17f, 0.55f, -14f), new Vector3(0.75f, 0.55f, 0.75f), barrelMat, true);
        CreateDecoCylinder("Barrel_03", parent, new Vector3(18f, 0.55f, -14.5f), new Vector3(0.75f, 0.55f, 0.75f), barrelMat, true);
    }

    // Helper method to create deco box.
    private static GameObject CreateDecoBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider, bool local = false)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.isStatic = true;
        obj.transform.SetParent(parent, !local);
        if (local) obj.transform.localPosition = pos - parent.position;
        else obj.transform.position = pos;
        obj.transform.localScale = scale;
        if (!withCollider)
        {
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    // Helper method to create deco cylinder.
    private static GameObject CreateDecoCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider, bool local = false)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.isStatic = true;
        obj.transform.SetParent(parent, !local);
        if (local) obj.transform.localPosition = pos - parent.position;
        else obj.transform.position = pos;
        obj.transform.localScale = scale;
        if (!withCollider)
        {
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    // Helper method to create deco sphere.
    private static GameObject CreateDecoSphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = name;
        obj.isStatic = true;
        obj.transform.SetParent(parent, true);
        obj.transform.position = pos;
        obj.transform.localScale = scale;
        if (!withCollider)
        {
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    // Helper method to create mat.
    private static Material CreateMat(string name, Color color)
    {
        string path = $"{TownMatFolder}/{name}.mat";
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
