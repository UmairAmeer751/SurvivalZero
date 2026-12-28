// Editor tool (SurvivalZero > Upgrade Environment (Realistic & Improvised)).
// Upgrades Level01 buildings, cars, trees, roads, and materials.
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroEnvironmentUpgrade
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string TexFolder = "Assets/Textures/Environment";
    private const string MatFolder = "Assets/Materials/Environment";
    private const string UpgradeRootName = "EnvironmentUpgrades";

    // Runs the 'SurvivalZero/Upgrade Environment (Realistic & Improvised)' Editor menu action.
    [MenuItem("SurvivalZero/Upgrade Environment (Realistic & Improvised)")]
    public static void UpgradeEnvironment()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        EnsureFolderPath(TexFolder);
        EnsureFolderPath(MatFolder);

        // Generate procedural PBR-style textures
        Texture2D concreteTex = CreateNoiseTexture("Tex_Concrete.png", new Color(0.36f, 0.34f, 0.31f), new Color(0.22f, 0.21f, 0.19f), 256, 8f);
        Texture2D metalTex = CreateCorrugatedMetalTexture("Tex_CorrugatedMetal.png", new Color(0.32f, 0.33f, 0.35f), new Color(0.28f, 0.18f, 0.12f), 256);
        Texture2D woodTex = CreateWoodPlankTexture("Tex_WoodPlanks.png", new Color(0.30f, 0.21f, 0.13f), new Color(0.16f, 0.10f, 0.06f), 256);
        Texture2D barkTex = CreateBarkTexture("Tex_TreeBark.png", new Color(0.22f, 0.16f, 0.11f), new Color(0.10f, 0.07f, 0.05f), 256);
        Texture2D asphaltTex = CreateNoiseTexture("Tex_Asphalt.png", new Color(0.15f, 0.16f, 0.17f), new Color(0.09f, 0.09f, 0.10f), 256, 18f);
        Texture2D rustSteelTex = CreateNoiseTexture("Tex_RustedSteel.png", new Color(0.24f, 0.22f, 0.20f), new Color(0.34f, 0.16f, 0.09f), 256, 10f);
        AssetDatabase.Refresh();

        Material concreteMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvConcrete.mat", concreteTex, Color.white, 0.05f, 0.15f);
        Material trimMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvTrim.mat", concreteTex, new Color(0.75f, 0.72f, 0.68f), 0.1f, 0.2f);
        Material roofMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvRoofMetal.mat", metalTex, new Color(0.85f, 0.78f, 0.74f), 0.45f, 0.35f);
        Material corrugatedMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvCorrugated.mat", metalTex, Color.white, 0.55f, 0.38f);
        Material woodMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvWood.mat", woodTex, Color.white, 0f, 0.12f);
        Material barkMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvBark.mat", barkTex, Color.white, 0f, 0.08f);
        Material foliageMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvFoliage.mat", concreteTex, new Color(0.34f, 0.42f, 0.24f), 0f, 0.1f);
        Material rustSteelMat = CreateTexturedUrpMat($"{MatFolder}/Mat_EnvRustedSteel.mat", rustSteelTex, Color.white, 0.65f, 0.32f);
        Material glassMat = CreateUrpColorMat($"{MatFolder}/Mat_EnvGlass.mat", new Color(0.08f, 0.12f, 0.15f), 0.2f, 0.85f);
        Material tireMat = CreateUrpColorMat($"{MatFolder}/Mat_EnvTire.mat", new Color(0.06f, 0.06f, 0.06f), 0.05f, 0.18f);
        Material rimMat = CreateUrpColorMat($"{MatFolder}/Mat_EnvRim.mat", new Color(0.55f, 0.57f, 0.60f), 0.85f, 0.65f);
        Material headlightMat = CreateEmissiveMat($"{MatFolder}/Mat_EnvHeadlight.mat", new Color(0.95f, 0.92f, 0.80f), new Color(0.9f, 0.85f, 0.65f) * 1.4f);
        Material taillightMat = CreateEmissiveMat($"{MatFolder}/Mat_EnvTaillight.mat", new Color(0.65f, 0.08f, 0.08f), new Color(0.6f, 0.05f, 0.05f) * 1.1f);

        UpdateExistingRoadAndWallMaterials(asphaltTex, concreteTex);

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject oldUpgrade = GameObject.Find(UpgradeRootName);
        if (oldUpgrade != null)
        {
            Object.DestroyImmediate(oldUpgrade);
        }

        GameObject upgradeRoot = new GameObject(UpgradeRootName);
        upgradeRoot.isStatic = true;

        UpgradeAllBuildings(upgradeRoot.transform, concreteMat, trimMat, roofMat, corrugatedMat, woodMat, rustSteelMat, glassMat);
        UpgradeAllCars(corrugatedMat, rustSteelMat, glassMat, tireMat, rimMat, headlightMat, taillightMat);
        UpgradeAllTrees(barkMat, foliageMat);

        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface != null)
        {
            surface.BuildNavMesh();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero: Environment upgraded with realistic & improvised trees, cars, and buildings.");
    }

    // Helper method to update existing road and wall materials.
    private static void UpdateExistingRoadAndWallMaterials(Texture2D asphaltTex, Texture2D concreteTex)
    {
        Material roadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Town/Mat_Road.mat");
        if (roadMat != null)
        {
            roadMat.SetTexture("_BaseMap", asphaltTex);
            EditorUtility.SetDirty(roadMat);
        }

        Material wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Wall.mat");
        if (wallMat != null)
        {
            wallMat.SetTexture("_BaseMap", concreteTex);
            EditorUtility.SetDirty(wallMat);
        }

        Material buildingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Building.mat");
        if (buildingMat != null)
        {
            buildingMat.SetTexture("_BaseMap", concreteTex);
            EditorUtility.SetDirty(buildingMat);
        }
    }

    // Helper method to upgrade all buildings.
    private static void UpgradeAllBuildings(
        Transform upgradeRoot,
        Material concreteMat,
        Material trimMat,
        Material roofMat,
        Material corrugatedMat,
        Material woodMat,
        Material rustSteelMat,
        Material glassMat)
    {
        string[] houseNames = { "House_NW", "House_NE", "House_SW", "House_SE" };
        foreach (string hName in houseNames)
        {
            GameObject house = GameObject.Find(hName);
            if (house == null)
            {
                continue;
            }

            MeshRenderer mr = house.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = concreteMat;
            }

            Vector3 center = house.transform.position;
            Vector3 size = house.transform.localScale;
            Vector3 groundPos = new Vector3(center.x, 0f, center.z);
            Vector3 frontDir = center.z >= 0f ? Vector3.back : Vector3.forward;

            // Remove old simple details child if present
            Transform oldDetails = house.transform.Find(hName + "_Details");
            if (oldDetails != null)
            {
                Object.DestroyImmediate(oldDetails.gameObject);
            }

            BuildDetailedImprovisedBuilding(hName + "_Upgraded", upgradeRoot, groundPos, size, frontDir,
                trimMat, roofMat, corrugatedMat, woodMat, rustSteelMat, glassMat);
        }

        // Also enrich Building_01..04 if present
        for (int i = 1; i <= 4; i++)
        {
            GameObject b = GameObject.Find($"Building_0{i}");
            if (b == null)
            {
                continue;
            }

            MeshRenderer mr = b.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = concreteMat;
            }

            Vector3 pos = b.transform.position;
            Vector3 sz = b.transform.localScale;
            Vector3 groundPos = new Vector3(pos.x, 0f, pos.z);
            AddImprovisedRooftopAndTrim($"Building_0{i}_Extras", upgradeRoot, groundPos, sz, trimMat, roofMat, corrugatedMat, rustSteelMat);
        }
    }

    // Helper method to build detailed improvised building.
    private static void BuildDetailedImprovisedBuilding(
        string name,
        Transform parent,
        Vector3 groundPos,
        Vector3 size,
        Vector3 frontDir,
        Material trimMat,
        Material roofMat,
        Material corrugatedMat,
        Material woodMat,
        Material rustSteelMat,
        Material glassMat)
    {
        GameObject bRoot = new GameObject(name);
        bRoot.isStatic = true;
        bRoot.transform.SetParent(parent, false);

        // Concrete foundation plinth
        CreateBox("Foundation", bRoot.transform, groundPos + new Vector3(0f, 0.18f, 0f),
            new Vector3(size.x + 0.35f, 0.36f, size.z + 0.35f), Quaternion.identity, trimMat, true);

        // Corner structural pillars
        float hx = size.x * 0.5f;
        float hz = size.z * 0.5f;
        Vector3[] corners =
        {
            new Vector3(-hx, size.y * 0.5f, -hz),
            new Vector3(hx, size.y * 0.5f, -hz),
            new Vector3(-hx, size.y * 0.5f, hz),
            new Vector3(hx, size.y * 0.5f, hz)
        };
        for (int i = 0; i < corners.Length; i++)
        {
            CreateBox($"CornerPillar_{i}", bRoot.transform, groundPos + corners[i],
                new Vector3(0.32f, size.y, 0.32f), Quaternion.identity, trimMat, false);
        }

        // Overhanging roof + fascia + patched corrugated sheets
        CreateBox("RoofFascia", bRoot.transform, groundPos + new Vector3(0f, size.y + 0.12f, 0f),
            new Vector3(size.x + 0.7f, 0.24f, size.z + 0.7f), Quaternion.identity, trimMat, true);
        CreateBox("RoofDeck", bRoot.transform, groundPos + new Vector3(0f, size.y + 0.45f, 0f),
            new Vector3(size.x + 0.45f, 0.42f, size.z + 0.45f), Quaternion.identity, roofMat, true);
        CreateBox("RoofPatch", bRoot.transform, groundPos + new Vector3(size.x * 0.18f, size.y + 0.69f, -size.z * 0.1f),
            new Vector3(size.x * 0.45f, 0.08f, size.z * 0.5f), Quaternion.Euler(0f, 8f, 0f), corrugatedMat, false);

        // Brick/concrete chimney + rusted rooftop vent
        CreateBox("Chimney", bRoot.transform, groundPos + new Vector3(-hx + 0.9f, size.y + 1.0f, hz - 0.9f),
            new Vector3(0.75f, 1.5f, 0.75f), Quaternion.identity, trimMat, false);
        CreateBox("RooftopAC", bRoot.transform, groundPos + new Vector3(hx - 1.1f, size.y + 0.95f, -hz + 1.1f),
            new Vector3(0.95f, 0.6f, 0.85f), Quaternion.identity, rustSteelMat, false);

        // Front door + porch awning + improvised barricade plates
        float frontOffset = hz + 0.06f;
        Vector3 doorPos = groundPos + frontDir * frontOffset + new Vector3(0f, 1.15f, 0f);
        CreateBox("DoorFrame", bRoot.transform, doorPos, new Vector3(1.5f, 2.35f, 0.18f), Quaternion.identity, trimMat, false);
        CreateBox("DoorPanel", bRoot.transform, doorPos + frontDir * 0.05f, new Vector3(1.22f, 2.15f, 0.1f), Quaternion.identity, woodMat, false);
        CreateBox("PorchAwning", bRoot.transform, groundPos + frontDir * (frontOffset + 0.75f) + new Vector3(0f, 2.45f, 0f),
            new Vector3(2.4f, 0.1f, 1.4f), Quaternion.Euler(frontDir.z > 0 ? 12f : -12f, 0f, 0f), corrugatedMat, false);

        // Boarded & armored windows (left and right of door)
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 winPos = groundPos + frontDir * frontOffset + new Vector3(side * 1.9f, 2.55f, 0f);
            CreateBox($"WindowFrame_{side}", bRoot.transform, winPos, new Vector3(1.35f, 1.15f, 0.18f), Quaternion.identity, trimMat, false);
            CreateBox($"WindowGlass_{side}", bRoot.transform, winPos + frontDir * 0.04f, new Vector3(1.1f, 0.9f, 0.08f), Quaternion.identity, glassMat, false);
            CreateBox($"WindowBoardA_{side}", bRoot.transform, winPos + frontDir * 0.12f + new Vector3(0f, 0.18f, 0f),
                new Vector3(1.45f, 0.18f, 0.07f), Quaternion.Euler(0f, 0f, side * 9f), woodMat, false);
            CreateBox($"WindowBoardB_{side}", bRoot.transform, winPos + frontDir * 0.14f + new Vector3(0f, -0.2f, 0f),
                new Vector3(1.4f, 0.18f, 0.07f), Quaternion.Euler(0f, 0f, -side * 11f), corrugatedMat, false);
        }

        // Improvised lean-to corrugated armor & crate cover at the front corner
        Vector3 armorPos = groundPos + frontDir * (frontOffset + 0.35f) + new Vector3(-hx * 0.55f, 0.75f, 0f);
        CreateBox("ImprovisedWallArmor", bRoot.transform, armorPos, new Vector3(2.1f, 1.45f, 0.1f),
            Quaternion.Euler(frontDir.z > 0 ? -14f : 14f, 0f, 0f), corrugatedMat, true);
    }

    // Helper method to add improvised rooftop and trim.
    private static void AddImprovisedRooftopAndTrim(
        string name,
        Transform parent,
        Vector3 groundPos,
        Vector3 size,
        Material trimMat,
        Material roofMat,
        Material corrugatedMat,
        Material rustSteelMat)
    {
        GameObject root = new GameObject(name);
        root.isStatic = true;
        root.transform.SetParent(parent, false);

        CreateBox("Foundation", root.transform, groundPos + new Vector3(0f, 0.18f, 0f),
            new Vector3(size.x + 0.3f, 0.36f, size.z + 0.3f), Quaternion.identity, trimMat, false);
        CreateBox("RoofLip", root.transform, groundPos + new Vector3(0f, size.y + 0.12f, 0f),
            new Vector3(size.x + 0.5f, 0.25f, size.z + 0.5f), Quaternion.identity, roofMat, false);
        CreateBox("RooftopTank", root.transform, groundPos + new Vector3(size.x * 0.22f, size.y + 0.7f, size.z * 0.18f),
            new Vector3(1.1f, 0.9f, 1.1f), Quaternion.identity, rustSteelMat, false);
        CreateBox("SideCorrugatedPatch", root.transform, groundPos + new Vector3(size.x * 0.5f + 0.06f, 1.2f, 0f),
            new Vector3(0.08f, 1.8f, size.z * 0.45f), Quaternion.identity, corrugatedMat, false);
    }

    // Helper method to upgrade all cars.
    private static void UpgradeAllCars(
        Material corrugatedMat,
        Material rustSteelMat,
        Material glassMat,
        Material tireMat,
        Material rimMat,
        Material headlightMat,
        Material taillightMat)
    {
        string[] carNames = { "Car_01", "Car_02", "Car_03" };
        foreach (string cName in carNames)
        {
            GameObject car = GameObject.Find(cName);
            if (car == null)
            {
                continue;
            }

            // Preserve existing body color material if present
            Material bodyMat = corrugatedMat;
            Transform oldBody = car.transform.Find("Body");
            if (oldBody != null)
            {
                MeshRenderer mr = oldBody.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    bodyMat = mr.sharedMaterial;
                }
            }

            Vector3 pos = car.transform.position;
            Quaternion rot = car.transform.rotation;

            for (int i = car.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(car.transform.GetChild(i).gameObject);
            }

            car.transform.position = new Vector3(pos.x, 0f, pos.z);
            car.transform.rotation = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);

            // Main chassis & hood/trunk
            CreateLocalBox("Chassis", car.transform, new Vector3(0f, 0.54f, 0f), Vector3.zero, new Vector3(1.92f, 0.58f, 4.15f), bodyMat, true);
            CreateLocalBox("Hood", car.transform, new Vector3(0f, 0.78f, 1.25f), new Vector3(5f, 0f, 0f), new Vector3(1.76f, 0.22f, 1.35f), bodyMat, false);
            CreateLocalBox("CabinRoof", car.transform, new Vector3(0f, 1.44f, -0.18f), Vector3.zero, new Vector3(1.56f, 0.12f, 1.85f), bodyMat, true);
            CreateLocalBox("CabinFrame", car.transform, new Vector3(0f, 1.12f, -0.18f), Vector3.zero, new Vector3(1.62f, 0.56f, 1.92f), glassMat, true);

            // Sloped windshield & rear window
            CreateLocalBox("Windshield", car.transform, new Vector3(0f, 1.12f, 0.85f), new Vector3(-36f, 0f, 0f), new Vector3(1.52f, 0.62f, 0.08f), glassMat, false);

            // Steel bumpers & improvised front ram bullbar
            CreateLocalBox("FrontBumper", car.transform, new Vector3(0f, 0.38f, 2.12f), Vector3.zero, new Vector3(1.98f, 0.22f, 0.22f), rustSteelMat, false);
            CreateLocalBox("RearBumper", car.transform, new Vector3(0f, 0.38f, -2.12f), Vector3.zero, new Vector3(1.98f, 0.22f, 0.22f), rustSteelMat, false);
            CreateLocalBox("ImprovisedBullbar", car.transform, new Vector3(0f, 0.62f, 2.24f), new Vector3(10f, 0f, 0f), new Vector3(1.68f, 0.45f, 0.1f), corrugatedMat, false);

            // Improvised side window armor plates & roof rack
            CreateLocalBox("WindowArmor_L", car.transform, new Vector3(-0.84f, 1.12f, -0.18f), Vector3.zero, new Vector3(0.06f, 0.36f, 1.5f), corrugatedMat, false);
            CreateLocalBox("WindowArmor_R", car.transform, new Vector3(0.84f, 1.12f, -0.18f), Vector3.zero, new Vector3(0.06f, 0.36f, 1.5f), corrugatedMat, false);
            CreateLocalBox("RoofRack", car.transform, new Vector3(0f, 1.56f, -0.2f), Vector3.zero, new Vector3(1.38f, 0.08f, 1.45f), rustSteelMat, false);
            CreateLocalBox("RoofCargo", car.transform, new Vector3(0.15f, 1.74f, -0.25f), new Vector3(0f, 12f, 0f), new Vector3(0.75f, 0.3f, 0.85f), corrugatedMat, false);

            // Headlights & taillights
            CreateLocalBox("Headlight_L", car.transform, new Vector3(-0.68f, 0.62f, 2.09f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.06f), headlightMat, false);
            CreateLocalBox("Headlight_R", car.transform, new Vector3(0.68f, 0.62f, 2.09f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.06f), headlightMat, false);
            CreateLocalBox("Taillight_L", car.transform, new Vector3(-0.68f, 0.62f, -2.09f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.06f), taillightMat, false);
            CreateLocalBox("Taillight_R", car.transform, new Vector3(0.68f, 0.62f, -2.09f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.06f), taillightMat, false);

            // Detailed wheels with metallic rims
            Vector3[] wheelOffsets =
            {
                new Vector3(-0.96f, 0.34f, 1.28f),
                new Vector3(0.96f, 0.34f, 1.28f),
                new Vector3(-0.96f, 0.34f, -1.28f),
                new Vector3(0.96f, 0.34f, -1.28f)
            };
            for (int w = 0; w < wheelOffsets.Length; w++)
            {
                GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tire.name = $"Tire_{w}";
                tire.transform.SetParent(car.transform, false);
                tire.transform.localPosition = wheelOffsets[w];
                tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tire.transform.localScale = new Vector3(0.68f, 0.16f, 0.68f);
                Object.DestroyImmediate(tire.GetComponent<Collider>());
                tire.GetComponent<MeshRenderer>().sharedMaterial = tireMat;

                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.name = $"Rim_{w}";
                rim.transform.SetParent(tire.transform, false);
                rim.transform.localPosition = Vector3.zero;
                rim.transform.localRotation = Quaternion.identity;
                rim.transform.localScale = new Vector3(0.55f, 1.06f, 0.55f);
                Object.DestroyImmediate(rim.GetComponent<Collider>());
                rim.GetComponent<MeshRenderer>().sharedMaterial = rimMat;
            }
        }
    }

    // Helper method to upgrade all trees.
    private static void UpgradeAllTrees(Material barkMat, Material foliageMat)
    {
        for (int i = 1; i <= 8; i++)
        {
            GameObject tree = GameObject.Find($"Tree_{i}");
            if (tree == null)
            {
                continue;
            }

            Vector3 basePos = tree.transform.position;
            Transform oldTrunk = tree.transform.Find("Trunk");
            if (oldTrunk != null)
            {
                basePos = new Vector3(oldTrunk.position.x, 0f, oldTrunk.position.z);
            }

            for (int c = tree.transform.childCount - 1; c >= 0; c--)
            {
                Object.DestroyImmediate(tree.transform.GetChild(c).gameObject);
            }

            tree.transform.position = basePos;
            tree.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);

            // Root flares + tapered main trunk
            CreateLocalCylinder("RootFlare_A", tree.transform, new Vector3(0.22f, 0.35f, 0.15f), new Vector3(14f, 0f, -22f), new Vector3(0.38f, 0.45f, 0.38f), barkMat, false);
            CreateLocalCylinder("RootFlare_B", tree.transform, new Vector3(-0.22f, 0.35f, -0.15f), new Vector3(-14f, 0f, 20f), new Vector3(0.36f, 0.45f, 0.36f), barkMat, false);

            CreateLocalCylinder("TrunkLow", tree.transform, new Vector3(0f, 1.15f, 0f), new Vector3(2f, 0f, -3f), new Vector3(0.54f, 1.2f, 0.54f), barkMat, true);
            CreateLocalCylinder("TrunkMid", tree.transform, new Vector3(0.08f, 2.75f, -0.05f), new Vector3(-4f, 0f, 5f), new Vector3(0.38f, 1.0f, 0.38f), barkMat, false);

            // Primary & secondary branches
            CreateLocalCylinder("Branch_1", tree.transform, new Vector3(-0.65f, 3.65f, 0.25f), new Vector3(14f, 0f, 38f), new Vector3(0.22f, 1.05f, 0.22f), barkMat, false);
            CreateLocalCylinder("Branch_2", tree.transform, new Vector3(0.70f, 3.85f, -0.25f), new Vector3(-16f, 0f, -40f), new Vector3(0.20f, 1.1f, 0.20f), barkMat, false);
            CreateLocalCylinder("Branch_3", tree.transform, new Vector3(0.10f, 4.10f, 0.65f), new Vector3(36f, 0f, -10f), new Vector3(0.18f, 0.95f, 0.18f), barkMat, false);
            CreateLocalCylinder("Branch_4", tree.transform, new Vector3(-0.25f, 4.30f, -0.55f), new Vector3(-34f, 0f, 14f), new Vector3(0.16f, 0.9f, 0.16f), barkMat, false);

            // Weathered foliage clusters
            CreateLocalSphere("Foliage_1", tree.transform, new Vector3(-1.25f, 4.45f, 0.45f), new Vector3(2.1f, 1.45f, 1.9f), foliageMat);
            CreateLocalSphere("Foliage_2", tree.transform, new Vector3(1.30f, 4.65f, -0.45f), new Vector3(2.0f, 1.4f, 2.0f), foliageMat);
            CreateLocalSphere("Foliage_3", tree.transform, new Vector3(0.15f, 5.15f, 0.95f), new Vector3(1.9f, 1.35f, 1.8f), foliageMat);
            CreateLocalSphere("Foliage_4", tree.transform, new Vector3(-0.25f, 5.45f, -0.35f), new Vector3(2.2f, 1.55f, 2.1f), foliageMat);
        }
    }

    // Helper method to create box.
    private static GameObject CreateBox(string name, Transform parent, Vector3 worldPos, Vector3 scale, Quaternion rot, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = rot;
        go.transform.localScale = scale;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create local box.
    private static GameObject CreateLocalBox(string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create local cylinder.
    private static GameObject CreateLocalCylinder(string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create local sphere.
    private static GameObject CreateLocalSphere(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.isStatic = true;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Helper method to create noise texture.
    private static Texture2D CreateNoiseTexture(string fileName, Color a, Color b, int size, float scale)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x / (float)size * scale, y / (float)size * scale);
                float detail = Mathf.PerlinNoise(x / (float)size * scale * 3f + 17f, y / (float)size * scale * 3f + 31f) * 0.35f;
                tex.SetPixel(x, y, Color.Lerp(a, b, Mathf.Clamp01(n * 0.75f + detail)));
            }
        }
        return SaveTextureAsset(tex, $"{TexFolder}/{fileName}");
    }

    // Helper method to create corrugated metal texture.
    private static Texture2D CreateCorrugatedMetalTexture(string fileName, Color metalColor, Color rustColor, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float ridge = 0.5f + 0.5f * Mathf.Sin(x * 0.35f);
                float rust = Mathf.PerlinNoise(x * 0.04f, y * 0.04f);
                Color c = Color.Lerp(metalColor * 0.72f, metalColor * 1.12f, ridge);
                if (rust > 0.58f)
                {
                    c = Color.Lerp(c, rustColor, (rust - 0.58f) * 2.1f);
                }
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTextureAsset(tex, $"{TexFolder}/{fileName}");
    }

    // Helper method to create wood plank texture.
    private static Texture2D CreateWoodPlankTexture(string fileName, Color lightWood, Color darkWood, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            bool seam = (y % 64) < 3;
            for (int x = 0; x < size; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.02f, y * 0.25f);
                Color c = seam ? darkWood * 0.55f : Color.Lerp(darkWood, lightWood, grain);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTextureAsset(tex, $"{TexFolder}/{fileName}");
    }

    // Helper method to create bark texture.
    private static Texture2D CreateBarkTexture(string fileName, Color barkLight, Color barkDark, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float furrow = Mathf.PerlinNoise(x * 0.18f, y * 0.03f);
                tex.SetPixel(x, y, Color.Lerp(barkDark, barkLight, furrow));
            }
        }
        return SaveTextureAsset(tex, $"{TexFolder}/{fileName}");
    }

    // Helper method to save texture asset.
    private static Texture2D SaveTextureAsset(Texture2D tex, string assetPath)
    {
        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    // Helper method to create textured urp mat.
    private static Material CreateTexturedUrpMat(string path, Texture2D tex, Color tint, float metallic, float smoothness)
    {
        Material mat = CreateUrpColorMat(path, tint, metallic, smoothness);
        mat.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to create urp color mat.
    private static Material CreateUrpColorMat(string path, Color color, float metallic, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to create emissive mat.
    private static Material CreateEmissiveMat(string path, Color baseColor, Color emission)
    {
        Material mat = CreateUrpColorMat(path, baseColor, 0.1f, 0.85f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to ensure folder path.
    private static void EnsureFolderPath(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }
}
