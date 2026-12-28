// Editor tool (SurvivalZero > Build Step 13).
// Configures armed idle/run animations and attaches AxeGripAdjuster.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep13Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerCharacterPath = "Assets/Models/X Bot.fbx";
    private const string ArmedIdleFbxPath = "Assets/Models/Player/standing idle.fbx";
    private const string ArmedRunFbxPath = "Assets/Models/Player/standing run forward.fbx";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";

    // Runs the 'SurvivalZero/Build Step 13' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 13")]
    public static void BuildStep13()
    {
        if (!File.Exists(PlayerCharacterPath) || !File.Exists(ArmedIdleFbxPath) || !File.Exists(ArmedRunFbxPath))
        {
            Debug.LogError("Missing X Bot.fbx, standing idle.fbx, or standing run forward.fbx.");
            return;
        }

        Avatar playerAvatar = LoadAvatar(PlayerCharacterPath);
        if (playerAvatar == null)
        {
            Debug.LogError("Failed to load Humanoid Avatar from X Bot.fbx.");
            return;
        }

        ConfigureAnimationFbx(ArmedIdleFbxPath, playerAvatar);
        ConfigureAnimationFbx(ArmedRunFbxPath, playerAvatar);

        AnimationClip idleClip = LoadFirstClip(ArmedIdleFbxPath);
        AnimationClip runClip = LoadFirstClip(ArmedRunFbxPath);
        if (idleClip == null || runClip == null)
        {
            Debug.LogError("Failed to load armed idle or run AnimationClip.");
            return;
        }

        UpdateLocomotionBlendTree(idleClip, runClip);

        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        AttachAxeGripAdjuster();

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 13 complete: Armed idle/run clips and AxeGripAdjuster configured.");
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

    // Helper method to update locomotion blend tree.
    private static void UpdateLocomotionBlendTree(AnimationClip idleClip, AnimationClip runClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            Debug.LogError("PlayerHumanoidAnimator.controller not found.");
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state.name == "Locomotion" && child.state.motion is BlendTree blendTree)
            {
                blendTree.children = new ChildMotion[0];
                blendTree.blendType = BlendTreeType.Simple1D;
                blendTree.blendParameter = "forwardSpeed";
                blendTree.useAutomaticThresholds = false;
                blendTree.AddChild(idleClip, 0f);
                blendTree.AddChild(runClip, 8f);
                EditorUtility.SetDirty(blendTree);
                EditorUtility.SetDirty(controller);
                return;
            }
        }

        Debug.LogWarning("Locomotion BlendTree not found in PlayerHumanoidAnimator.controller.");
    }

    // Helper method to attach axe grip adjuster.
    private static void AttachAxeGripAdjuster()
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

        Transform axe = FindDeepChild(player.transform, "PlayerAxe");
        if (axe == null)
        {
            Debug.LogWarning("PlayerAxe not found on Player. Run SurvivalZero > Build Step 12 first.");
            return;
        }

        if (axe.GetComponent<AxeGripAdjuster>() == null)
        {
            axe.gameObject.AddComponent<AxeGripAdjuster>();
        }
    }

    // Helper method to find deep child.
    private static Transform FindDeepChild(Transform parent, string exactName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == exactName)
            {
                return child;
            }
            Transform found = FindDeepChild(child, exactName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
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
}
