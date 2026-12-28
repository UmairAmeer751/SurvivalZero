// Editor tool (SurvivalZero > Build Step 6).
// Applies the X Bot humanoid character and Idle/Run BlendTree to the player.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep6Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string CharacterFbxPath = "Assets/Models/X Bot.fbx";
    private const string IdleFbxPath = "Assets/Models/unarmed idle.fbx";
    private const string RunFbxPath = "Assets/Models/unarmed run forward.fbx";
    private const string ControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";

    // Runs the 'SurvivalZero/Build Step 6' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 6")]
    public static void BuildStep6()
    {
        if (!File.Exists(CharacterFbxPath) || !File.Exists(IdleFbxPath) || !File.Exists(RunFbxPath))
        {
            Debug.LogError("Missing FBX files in Assets/Models. Expected 'X Bot.fbx', 'unarmed idle.fbx', and 'unarmed run forward.fbx'.");
            return;
        }

        ConfigureCharacterFbx(CharacterFbxPath);
        Avatar characterAvatar = LoadAvatar(CharacterFbxPath);
        if (characterAvatar == null)
        {
            Debug.LogError("Failed to generate Humanoid Avatar from X Bot.fbx.");
            return;
        }

        ConfigureAnimationFbx(IdleFbxPath, characterAvatar);
        ConfigureAnimationFbx(RunFbxPath, characterAvatar);

        AnimationClip idleClip = LoadFirstClip(IdleFbxPath);
        AnimationClip runClip = LoadFirstClip(RunFbxPath);

        if (idleClip == null || runClip == null)
        {
            Debug.LogError("Failed to load Idle or Run AnimationClip from FBX files.");
            return;
        }

        EnsureFolder("Assets", "Animations");
        AnimatorController animController = CreateHumanoidController(idleClip, runClip);

        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        SetupPlayerModel(CharacterFbxPath, characterAvatar, animController);

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 6 complete: X Bot with Humanoid Idle/Run Blend Tree applied.");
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

    // Helper method to configure animation fbx.
    private static void ConfigureAnimationFbx(string fbxPath, Avatar sourceAvatar)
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
            clips[i].loopTime = true;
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

    // Helper method to create humanoid controller.
    private static AnimatorController CreateHumanoidController(AnimationClip idleClip, AnimationClip runClip)
    {
        if (File.Exists(ControllerPath))
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("forwardSpeed", AnimatorControllerParameterType.Float);

        controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = "forwardSpeed";
        blendTree.useAutomaticThresholds = false;
        blendTree.AddChild(idleClip, 0f);
        blendTree.AddChild(runClip, 8f);

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // Helper method to setup player model.
    private static void SetupPlayerModel(string characterFbxPath, Avatar characterAvatar, AnimatorController animController)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = GameObject.Find("Player");
        }

        if (player == null)
        {
            Debug.LogError("Player not found in Level01.");
            return;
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

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(characterFbxPath);
        GameObject visual = PrefabUtility.InstantiatePrefab(modelAsset, player.transform) as GameObject;
        if (visual == null)
        {
            Debug.LogError("Failed to instantiate model from " + characterFbxPath);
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
        animator.avatar = characterAvatar;
        animator.runtimeAnimatorController = animController;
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
