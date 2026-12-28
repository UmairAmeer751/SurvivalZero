// Editor tool (SurvivalZero > Build Step 7).
// Sets up the Zombie prefab with humanoid model, animations, and materials.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SurvivalZeroStep7Builder
{
    private const string ZombieFolder = "Assets/Models/Zombie";
    private const string TexturesFolder = ZombieFolder + "/Textures";
    private const string MaterialsFolder = ZombieFolder + "/Materials";
    private const string IdleFbxPath = ZombieFolder + "/zombie idle.fbx";
    private const string RunFbxPath = ZombieFolder + "/zombie run.fbx";
    private const string AttackFbxPath = ZombieFolder + "/zombie attack.fbx";
    private const string ControllerPath = "Assets/Animations/ZombieAnimator.controller";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";

    // Runs the 'SurvivalZero/Build Step 7' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 7")]
    public static void BuildStep7()
    {
        string characterFbxPath = FindCharacterFbxPath();
        if (string.IsNullOrEmpty(characterFbxPath) || !File.Exists(IdleFbxPath) || !File.Exists(RunFbxPath) || !File.Exists(AttackFbxPath))
        {
            Debug.LogError("Missing zombie FBX files in Assets/Models/Zombie.");
            return;
        }

        if (!File.Exists(ZombiePrefabPath))
        {
            Debug.LogError("Zombie.prefab not found at " + ZombiePrefabPath);
            return;
        }

        ConfigureCharacterFbx(characterFbxPath);
        ExtractTexturesAndUrpMaterials(characterFbxPath);

        Avatar zombieAvatar = LoadAvatar(characterFbxPath);
        if (zombieAvatar == null)
        {
            Debug.LogError("Failed to generate Humanoid Avatar from " + characterFbxPath);
            return;
        }

        ConfigureAnimationFbx(IdleFbxPath, zombieAvatar, true);
        ConfigureAnimationFbx(RunFbxPath, zombieAvatar, true);
        ConfigureAnimationFbx(AttackFbxPath, zombieAvatar, false);

        AnimationClip idleClip = LoadFirstClip(IdleFbxPath);
        AnimationClip runClip = LoadFirstClip(RunFbxPath);
        AnimationClip attackClip = LoadFirstClip(AttackFbxPath);

        if (idleClip == null || runClip == null || attackClip == null)
        {
            Debug.LogError("Failed to load idle, run, or attack AnimationClip from Assets/Models/Zombie.");
            return;
        }

        EnsureFolder("Assets", "Animations");
        AnimatorController zombieController = CreateZombieController(idleClip, runClip, attackClip);

        UpdateZombiePrefab(characterFbxPath, zombieAvatar, zombieController);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SurvivalZero Step 7 complete using '{characterFbxPath}'.");
    }

    // Helper method to find character fbx path.
    private static string FindCharacterFbxPath()
    {
        string fallback = null;
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { ZombieFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.Equals(path, IdleFbxPath, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(path, RunFbxPath, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(path, AttackFbxPath, System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (Path.GetFileName(path).Equals("X Bot.fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                fallback = path;
                continue;
            }

            return path;
        }

        return fallback;
    }

    // Helper method to configure character fbx.
    private static void ConfigureCharacterFbx(string fbxPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
    }

    // Helper method to extract textures and urp materials.
    private static void ExtractTexturesAndUrpMaterials(string fbxPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        EnsureFolder(ZombieFolder, "Textures");
        EnsureFolder(ZombieFolder, "Materials");

        importer.ExtractTextures(TexturesFolder);
        AssetDatabase.Refresh();

        MarkNormalMaps(TexturesFolder);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Texture2D baseTex = FindTextureByKeywords(TexturesFolder, "diffuse", "albedo", "base", "color");
        Texture2D normalTex = FindTextureByKeywords(TexturesFolder, "normal", "nrm", "bump");

        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (!(obj is Material mat))
            {
                continue;
            }

            string matPath = $"{MaterialsFolder}/{mat.name}.mat";
            Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (targetMat == null)
            {
                string err = AssetDatabase.ExtractAsset(mat, matPath);
                if (!string.IsNullOrEmpty(err))
                {
                    targetMat = new Material(urpLit != null ? urpLit : mat.shader);
                    AssetDatabase.CreateAsset(targetMat, matPath);
                }
                else
                {
                    targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                }
            }

            if (targetMat != null && urpLit != null)
            {
                Texture existingMain = targetMat.HasProperty("_BaseMap") ? targetMat.GetTexture("_BaseMap") : null;
                if (existingMain == null && targetMat.HasProperty("_MainTex"))
                {
                    existingMain = targetMat.GetTexture("_MainTex");
                }
                Texture existingBump = targetMat.HasProperty("_BumpMap") ? targetMat.GetTexture("_BumpMap") : null;

                targetMat.shader = urpLit;
                if (existingMain != null || baseTex != null)
                {
                    targetMat.SetTexture("_BaseMap", existingMain != null ? existingMain : baseTex);
                }
                if (existingBump != null || normalTex != null)
                {
                    targetMat.SetTexture("_BumpMap", existingBump != null ? existingBump : normalTex);
                    targetMat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(targetMat);
            }

            if (targetMat != null)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMat);
            }
        }

        importer.SaveAndReimport();
    }

    // Helper method to mark normal maps.
    private static void MarkNormalMaps(string folder)
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (file.Contains("normal") || file.Contains("nrm") || file.Contains("bump"))
            {
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
            }
        }
    }

    // Helper method to find texture by keywords.
    private static Texture2D FindTextureByKeywords(string folder, params string[] keywords)
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            foreach (string kw in keywords)
            {
                if (file.Contains(kw))
                {
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }
        }
        return null;
    }

    // Helper method to configure animation fbx.
    private static void ConfigureAnimationFbx(string fbxPath, Avatar sourceAvatar, bool loop)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = sourceAvatar;
        importer.SaveAndReimport();

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = loop;
            clips[i].lockRootRotation = true;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = false;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    // Helper method to load avatar.
    private static Avatar LoadAvatar(string fbxPath)
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is Avatar avatar)
            {
                return avatar;
            }
        }
        return null;
    }

    // Helper method to load first clip.
    private static AnimationClip LoadFirstClip(string fbxPath)
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }
        return null;
    }

    // Helper method to create zombie controller.
    private static AnimatorController CreateZombieController(AnimationClip idleClip, AnimationClip runClip, AnimationClip attackClip)
    {
        if (File.Exists(ControllerPath))
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = "speed";
        blendTree.useAutomaticThresholds = false;
        blendTree.AddChild(idleClip, 0f);
        blendTree.AddChild(runClip, 3.5f);

        AnimatorState attackState = sm.AddState("Attack");
        attackState.motion = attackClip;

        AnimatorStateTransition toAttack = sm.AddAnyStateTransition(attackState);
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "attack");
        toAttack.hasExitTime = false;
        toAttack.duration = 0.1f;

        AnimatorStateTransition toLocomotion = attackState.AddTransition(locomotionState);
        toLocomotion.hasExitTime = true;
        toLocomotion.exitTime = 0.9f;
        toLocomotion.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // Helper method to update zombie prefab.
    private static void UpdateZombiePrefab(string characterFbxPath, Avatar zombieAvatar, AnimatorController zombieController)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);

        MeshRenderer primitiveRenderer = root.GetComponent<MeshRenderer>();
        if (primitiveRenderer != null)
        {
            primitiveRenderer.enabled = false;
        }

        Transform existingVisual = root.transform.Find("Visual");
        if (existingVisual != null)
        {
            Object.DestroyImmediate(existingVisual.gameObject);
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(characterFbxPath);
        GameObject visual = PrefabUtility.InstantiatePrefab(modelAsset, root.transform) as GameObject;
        if (visual == null)
        {
            Debug.LogError("Failed to instantiate zombie model from " + characterFbxPath);
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        visual.name = "Visual";
        visual.transform.localPosition = new Vector3(0f, -1f, 0f);
        visual.transform.localRotation = Quaternion.identity;

        Animator animator = visual.GetComponent<Animator>();
        if (animator == null)
        {
            animator = visual.AddComponent<Animator>();
        }

        animator.applyRootMotion = false;
        animator.avatar = zombieAvatar;
        animator.runtimeAnimatorController = zombieController;

        PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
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
