// Editor tool (SurvivalZero > Build Step 9).
// Updates coin and heart pickup visuals and attaches PickupSpinner.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep9Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string MatFolder = "Assets/Materials";

    // Runs the 'SurvivalZero/Build Step 9' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 9")]
    public static void BuildStep9()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        EnsureFolder("Assets", "Materials");

        Material goldMat = CreateOrLoadMaterial("Mat_GoldCoin", new Color(0.98f, 0.80f, 0.16f), 0.85f, 0.72f);
        Material heartMat = CreateOrLoadMaterial("Mat_HeartRed", new Color(0.90f, 0.12f, 0.16f), 0.1f, 0.5f);

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        SupplyPickup[] supplies = Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None);
        foreach (SupplyPickup supply in supplies)
        {
            SetupCoinVisual(supply.gameObject, goldMat);
        }

        MedkitPickup[] medkits = Object.FindObjectsByType<MedkitPickup>(FindObjectsSortMode.None);
        foreach (MedkitPickup medkit in medkits)
        {
            SetupHeartVisual(medkit.gameObject, heartMat);
        }

        GameObject suppliesTextObj = GameObject.Find("SuppliesText");
        if (suppliesTextObj != null)
        {
            Text txt = suppliesTextObj.GetComponent<Text>();
            if (txt != null)
            {
                txt.text = "Coins: 0 / 5";
                EditorUtility.SetDirty(txt);
            }
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 9 complete: Coins, Hearts, and HUD updated.");
    }

    // Helper method to setup coin visual.
    private static void SetupCoinVisual(GameObject supplyObj, Material goldMat)
    {
        HideRootRenderer(supplyObj);
        Transform visual = ResetVisualChild(supplyObj);

        GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        coin.name = "CoinMesh";
        coin.transform.SetParent(visual, false);
        coin.transform.localPosition = Vector3.zero;
        coin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        coin.transform.localScale = new Vector3(0.75f, 0.08f, 0.75f);
        Object.DestroyImmediate(coin.GetComponent<Collider>());
        coin.GetComponent<MeshRenderer>().sharedMaterial = goldMat;

        EnsureSpinner(supplyObj);
    }

    // Helper method to setup heart visual.
    private static void SetupHeartVisual(GameObject medkitObj, Material heartMat)
    {
        HideRootRenderer(medkitObj);
        Transform visual = ResetVisualChild(medkitObj);

        GameObject leftLobe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leftLobe.name = "Heart_Left";
        leftLobe.transform.SetParent(visual, false);
        leftLobe.transform.localPosition = new Vector3(-0.18f, 0.16f, 0f);
        leftLobe.transform.localScale = new Vector3(0.42f, 0.42f, 0.35f);
        Object.DestroyImmediate(leftLobe.GetComponent<Collider>());
        leftLobe.GetComponent<MeshRenderer>().sharedMaterial = heartMat;

        GameObject rightLobe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightLobe.name = "Heart_Right";
        rightLobe.transform.SetParent(visual, false);
        rightLobe.transform.localPosition = new Vector3(0.18f, 0.16f, 0f);
        rightLobe.transform.localScale = new Vector3(0.42f, 0.42f, 0.35f);
        Object.DestroyImmediate(rightLobe.GetComponent<Collider>());
        rightLobe.GetComponent<MeshRenderer>().sharedMaterial = heartMat;

        GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tip.name = "Heart_Tip";
        tip.transform.SetParent(visual, false);
        tip.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tip.transform.localScale = new Vector3(0.42f, 0.42f, 0.34f);
        Object.DestroyImmediate(tip.GetComponent<Collider>());
        tip.GetComponent<MeshRenderer>().sharedMaterial = heartMat;

        EnsureSpinner(medkitObj);
    }

    // Helper method to hide root renderer.
    private static void HideRootRenderer(GameObject obj)
    {
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.enabled = false;
        }
    }

    // Helper method to reset visual child.
    private static Transform ResetVisualChild(GameObject parent)
    {
        Transform existing = parent.transform.Find("Visual");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(parent.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        return visual.transform;
    }

    // Helper method to ensure spinner.
    private static void EnsureSpinner(GameObject obj)
    {
        if (obj.GetComponent<PickupSpinner>() == null)
        {
            obj.AddComponent<PickupSpinner>();
        }
    }

    // Helper method to create or load material.
    private static Material CreateOrLoadMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = $"{MatFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.color = color;
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", metallic);
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", smoothness);
        }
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
