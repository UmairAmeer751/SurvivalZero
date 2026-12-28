// Editor window (SurvivalZero > Swap Player Character).
// Lets you swap the player character FBX, convert materials, and retarget animations.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SurvivalZeroSwapPlayerCharacter : EditorWindow
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string PlayerModelsFolder = "Assets/models/Player";
    private const string PlayerTexturesFolder = "Assets/Textures/Player";
    private const string PlayerMaterialsFolder = "Assets/Materials/Player";
    private const string AxeHandleMatPath = "Assets/Materials/Mat_AxeHandle.mat";
    private const string AxeBladeMatPath = "Assets/Materials/Mat_AxeBlade.mat";

    private static readonly string[] AnimationFbxPaths =
    {
        "Assets/models/Player/standing idle.fbx",
        "Assets/models/Player/standing walk forward.fbx",
        "Assets/models/Player/standing run forward.fbx",
        "Assets/models/Player/standing melee attack horizontal.fbx",
        "Assets/models/Unarmed Idle.fbx",
        "Assets/models/unarmed run forward.fbx"
    };

    private GameObject characterModel;
    private bool extractAndConvertToUrp = true;
    private bool retargetAnimations = true;
    private bool attachAxe = true;

    // Runs the 'SurvivalZero/Swap Player Character' Editor menu action.
    [MenuItem("SurvivalZero/Swap Player Character")]
    public static void ShowWindow()
    {
        SurvivalZeroSwapPlayerCharacter window = GetWindow<SurvivalZeroSwapPlayerCharacter>("Swap Player Character");
        window.minSize = new Vector2(420f, 240f);
        window.AutoDetectCharacterFbx();
    }

    // Helper method to on enable.
    private void OnEnable()
    {
        if (characterModel == null)
        {
            AutoDetectCharacterFbx();
        }
    }

    // Draws the Editor window controls.
    private void OnGUI()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Replace Player Character (X Bot -> Real Human)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Drop a Humanoid character .fbx (e.g. from Mixamo as 'FBX for Unity') into Assets/models/Player/, select it below, and click Swap Player Character.",
            MessageType.Info);

        EditorGUILayout.Space(6f);
        characterModel = (GameObject)EditorGUILayout.ObjectField(
            "Character FBX / Prefab",
            characterModel,
            typeof(GameObject),
            false);

        extractAndConvertToUrp = EditorGUILayout.Toggle("Extract Textures & Convert to URP", extractAndConvertToUrp);
        retargetAnimations = EditorGUILayout.Toggle("Retarget Player Animations", retargetAnimations);
        attachAxe = EditorGUILayout.Toggle("Attach PlayerAxe to RightHand", attachAxe);

        EditorGUILayout.Space(10f);

        using (new EditorGUI.DisabledScope(characterModel == null))
        {
            if (GUILayout.Button("Swap Player Character", GUILayout.Height(34f)))
            {
                SwapCharacter(characterModel, extractAndConvertToUrp, retargetAnimations, attachAxe);
            }
        }
    }

    // Helper method to auto detect character fbx.
    private void AutoDetectCharacterFbx()
    {
        if (!AssetDatabase.IsValidFolder(PlayerModelsFolder))
        {
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { PlayerModelsFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith("X Bot.fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset != null && asset.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                characterModel = asset;
                return;
            }
        }
    }

    // Helper method to swap character.
    public static void SwapCharacter(
        GameObject modelAsset,
        bool shouldExtractAndConvertUrp,
        bool shouldRetargetAnimations,
        bool shouldAttachAxe)
    {
        if (modelAsset == null)
        {
            Debug.LogError("No character model selected.");
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(modelAsset);
        if (string.IsNullOrEmpty(assetPath))
        {
            Debug.LogError("Selected object is not a valid project asset.");
            return;
        }

        Avatar characterAvatar = ConfigureModelAndMaterials(assetPath, shouldExtractAndConvertUrp);
        if (characterAvatar == null)
        {
            Debug.LogError($"Failed to load or generate Humanoid Avatar from '{assetPath}'. Ensure the model has a humanoid skeleton.");
            return;
        }

        if (shouldRetargetAnimations)
        {
            RetargetPlayerAnimations(characterAvatar);
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            Debug.LogWarning($"AnimatorController not found at '{PlayerControllerPath}'. Player Animator will be assigned without a controller.");
        }

        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Scene not found at '{Level01Path}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        GameObject loadedModel = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

        if (!ReplacePlayerVisual(loadedModel, characterAvatar, controller))
        {
            return;
        }

        if (shouldAttachAxe)
        {
            AttachAxeToPlayer();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SurvivalZero: Player character swapped to '{loadedModel.name}' in {Level01Path}.");
    }

    // Helper method to configure model and materials.
    private static Avatar ConfigureModelAndMaterials(string assetPath, bool shouldExtractAndConvertUrp)
    {
        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer != null)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            if (shouldExtractAndConvertUrp)
            {
                EnsureFolderPath(PlayerTexturesFolder);
                EnsureFolderPath(PlayerMaterialsFolder);

                importer.ExtractTextures(PlayerTexturesFolder);
                importer.SaveAndReimport();

                ExtractEmbeddedMaterials(assetPath, PlayerMaterialsFolder);
                importer.SearchAndRemapMaterials(
                    ModelImporterMaterialName.BasedOnMaterialName,
                    ModelImporterMaterialSearch.RecursiveUp);
            }

            importer.SaveAndReimport();
        }

        return LoadAvatar(assetPath);
    }

    // Helper method to extract embedded materials.
    private static void ExtractEmbeddedMaterials(string modelAssetPath, string destinationFolder)
    {
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(modelAssetPath);
        List<Material> extractedMaterials = new List<Material>();

        foreach (Object obj in subAssets)
        {
            if (!(obj is Material mat))
            {
                continue;
            }

            string targetPath = $"{destinationFolder}/{SanitizeFileName(mat.name)}.mat";
            if (!File.Exists(targetPath))
            {
                string error = AssetDatabase.ExtractAsset(mat, targetPath);
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogWarning($"Could not extract material '{mat.name}': {error}");
                    continue;
                }
            }

            Material extracted = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (extracted != null)
            {
                extractedMaterials.Add(extracted);
            }
        }

        AssetDatabase.WriteImportSettingsIfDirty(modelAssetPath);
        AssetDatabase.ImportAsset(modelAssetPath, ImportAssetOptions.ForceUpdate);

        foreach (Material mat in extractedMaterials)
        {
            ConvertMaterialToUrpLit(mat);
        }
    }

    // Helper method to convert material to urp lit.
    private static void ConvertMaterialToUrpLit(Material mat)
    {
        if (mat == null)
        {
            return;
        }

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null || mat.shader == urpLit)
        {
            return;
        }

        Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
        Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
        Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
        float bumpScale = mat.HasProperty("_BumpScale") ? mat.GetFloat("_BumpScale") : 1f;
        Texture metallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;
        float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
        float smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.25f;

        mat.shader = urpLit;
        mat.SetTexture("_BaseMap", mainTex);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);

        if (bumpMap != null)
        {
            mat.SetTexture("_BumpMap", bumpMap);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.EnableKeyword("_NORMALMAP");
        }

        if (metallicMap != null)
        {
            mat.SetTexture("_MetallicGlossMap", metallicMap);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        EditorUtility.SetDirty(mat);
    }

    // Helper method to retarget player animations.
    private static void RetargetPlayerAnimations(Avatar sourceAvatar)
    {
        foreach (string animPath in AnimationFbxPaths)
        {
            if (!File.Exists(animPath))
            {
                continue;
            }

            ModelImporter importer = AssetImporter.GetAtPath(animPath) as ModelImporter;
            if (importer == null)
            {
                continue;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
            importer.SaveAndReimport();
        }
    }

    // Helper method to replace player visual.
    private static bool ReplacePlayerVisual(GameObject modelAsset, Avatar characterAvatar, AnimatorController controller)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = GameObject.Find("Player");
        }

        if (player == null)
        {
            Debug.LogError("Player GameObject not found in Level01.");
            return false;
        }

        MeshRenderer primitiveRenderer = player.GetComponent<MeshRenderer>();
        if (primitiveRenderer != null)
        {
            primitiveRenderer.enabled = false;
        }

        Transform existingVisual = player.transform.Find("Visual");
        if (existingVisual != null)
        {
            Object.DestroyImmediate(existingVisual.gameObject);
        }

        GameObject visual = PrefabUtility.InstantiatePrefab(modelAsset, player.transform) as GameObject;
        if (visual == null)
        {
            visual = Object.Instantiate(modelAsset, player.transform);
        }

        visual.name = "Visual";
        visual.transform.localPosition = new Vector3(0f, -1f, 0f);
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        Animator animator = visual.GetComponent<Animator>();
        if (animator == null)
        {
            animator = visual.AddComponent<Animator>();
        }

        animator.applyRootMotion = false;
        animator.avatar = characterAvatar;
        if (controller != null)
        {
            animator.runtimeAnimatorController = controller;
        }

        return true;
    }

    // Helper method to attach axe to player.
    private static void AttachAxeToPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = GameObject.Find("Player");
        }

        if (player == null)
        {
            return;
        }

        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            return;
        }

        Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (rightHand == null)
        {
            rightHand = FindDeepChild(animator.transform, "RightHand");
        }

        if (rightHand == null)
        {
            Debug.LogWarning("RightHand bone not found on the new character; PlayerAxe was not attached.");
            return;
        }

        Transform existingAxe = rightHand.Find("PlayerAxe");
        if (existingAxe != null)
        {
            Object.DestroyImmediate(existingAxe.gameObject);
        }

        Material handleMat = AssetDatabase.LoadAssetAtPath<Material>(AxeHandleMatPath);
        Material bladeMat = AssetDatabase.LoadAssetAtPath<Material>(AxeBladeMatPath);

        GameObject axeRoot = new GameObject("PlayerAxe");
        axeRoot.transform.SetParent(rightHand, false);
        axeRoot.transform.localPosition = new Vector3(0.02f, 0.08f, 0.04f);
        axeRoot.transform.localRotation = Quaternion.Euler(85f, 0f, 0f);
        axeRoot.AddComponent<AxeGripAdjuster>();

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "AxeHandle";
        handle.transform.SetParent(axeRoot.transform, false);
        handle.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        handle.transform.localScale = new Vector3(0.04f, 0.35f, 0.04f);
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        if (handleMat != null)
        {
            handle.GetComponent<MeshRenderer>().sharedMaterial = handleMat;
        }

        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blade.name = "AxeBlade";
        blade.transform.SetParent(axeRoot.transform, false);
        blade.transform.localPosition = new Vector3(0f, 0.52f, 0.09f);
        blade.transform.localScale = new Vector3(0.03f, 0.18f, 0.22f);
        Object.DestroyImmediate(blade.GetComponent<Collider>());
        if (bladeMat != null)
        {
            blade.GetComponent<MeshRenderer>().sharedMaterial = bladeMat;
        }
    }

    // Helper method to load avatar.
    private static Avatar LoadAvatar(string assetPath)
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (obj is Avatar avatar)
            {
                return avatar;
            }
        }

        return null;
    }

    // Helper method to find deep child.
    private static Transform FindDeepChild(Transform parent, string nameContains)
    {
        foreach (Transform child in parent)
        {
            if (child.name.IndexOf(nameContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return child;
            }

            Transform found = FindDeepChild(child, nameContains);
            if (found != null)
            {
                return found;
            }
        }

        return null;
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

    // Helper method to sanitize file name.
    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return name;
    }
}
