// Editor tool (SurvivalZero > Fix Player Walk & Zombie Movement).
// Configures player walk/run BlendTree and zombie shambling animations.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

public static class SurvivalZeroLocomotionFix
{
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string PlayerIdleFbx = "Assets/models/Player/standing idle.fbx";
    private const string PlayerWalkFbx = "Assets/models/Player/standing walk forward.fbx";
    private const string PlayerRunFbx = "Assets/models/Player/standing run forward.fbx";
    private const string PlayerDeathFbx = "Assets/models/Zombie/zombie dying.fbx";
    private const string DefaultPlayerFbx = "Assets/models/X Bot.fbx";

    private const string ZombieControllerPath = "Assets/Animations/ZombieAnimator.controller";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";
    private const string ZombieIdleFbx = "Assets/models/Zombie/zombie idle.fbx";
    private const string ZombieRunFbx = "Assets/models/Zombie/zombie run.fbx";

    // Runs the 'SurvivalZero/Fix Player Walk & Zombie Movement' Editor menu action.
    [MenuItem("SurvivalZero/Fix Player Walk & Zombie Movement")]
    public static void ApplyLocomotionFix()
    {
        FixPlayerWalkBlendTree();
        FixZombieLocomotionAndPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SurvivalZero: Player normal walk BlendTree and Zombie shambling movement configured.");
    }

    // Helper method to fix player walk blend tree.
    private static void FixPlayerWalkBlendTree()
    {
        Avatar playerAvatar = ResolvePlayerAvatar();
        if (playerAvatar != null)
        {
            ConfigureClip(PlayerIdleFbx, playerAvatar, true);
            ConfigureClip(PlayerWalkFbx, playerAvatar, true);
            ConfigureClip(PlayerRunFbx, playerAvatar, true);
        }

        AnimationClip idleClip = LoadFirstClip(PlayerIdleFbx);
        AnimationClip walkClip = LoadFirstClip(PlayerWalkFbx);
        AnimationClip runClip = LoadFirstClip(PlayerRunFbx);
        AnimationClip deathClip = LoadFirstClip(PlayerDeathFbx);

        if (idleClip == null || walkClip == null || runClip == null)
        {
            Debug.LogError("Missing player idle, walk, or run AnimationClip.");
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            Debug.LogError($"PlayerHumanoidAnimator.controller not found at '{PlayerControllerPath}'.");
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
                blendTree.AddChild(walkClip, 4f);
                blendTree.AddChild(runClip, 8f);

                EditorUtility.SetDirty(blendTree);
                EditorUtility.SetDirty(controller);
                break;
            }
        }

        if (deathClip != null)
        {
            EnsureTriggerParameter(controller, "die");
            AnimatorState deathState = FindState(sm, "Death");
            if (deathState == null)
            {
                deathState = sm.AddState("Death");
                AnimatorStateTransition anyToDeath = sm.AddAnyStateTransition(deathState);
                anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "die");
                anyToDeath.hasExitTime = false;
                anyToDeath.canTransitionToSelf = false;
                anyToDeath.duration = 0.1f;
            }
            deathState.motion = deathClip;
            EditorUtility.SetDirty(controller);
        }
    }

    // Helper method to fix zombie locomotion and prefab.
    private static void FixZombieLocomotionAndPrefab()
    {
        AnimationClip idleClip = LoadFirstClip(ZombieIdleFbx);
        AnimationClip runClip = LoadFirstClip(ZombieRunFbx);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieControllerPath);
        if (controller != null && idleClip != null && runClip != null)
        {
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states)
            {
                if (child.state.name == "Locomotion" && child.state.motion is BlendTree blendTree)
                {
                    blendTree.children = new ChildMotion[0];
                    blendTree.blendType = BlendTreeType.Simple1D;
                    blendTree.blendParameter = "speed";
                    blendTree.useAutomaticThresholds = false;

                    blendTree.AddChild(idleClip, 0f);
                    blendTree.AddChild(runClip, 1.0f);
                    blendTree.AddChild(runClip, 2.6f);

                    ChildMotion[] motions = blendTree.children;
                    if (motions.Length >= 3)
                    {
                        motions[1].timeScale = 0.72f;
                        motions[2].timeScale = 1.0f;
                        blendTree.children = motions;
                    }

                    EditorUtility.SetDirty(blendTree);
                    EditorUtility.SetDirty(controller);
                    break;
                }
            }
        }

        if (File.Exists(ZombiePrefabPath))
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);
            NavMeshAgent agent = prefabRoot.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.angularSpeed = 240f;
                agent.acceleration = 6f;
                agent.stoppingDistance = 1.35f;
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, ZombiePrefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    // Helper method to resolve player avatar.
    private static Avatar ResolvePlayerAvatar()
    {
        // Prefer any non-X-Bot character avatar in Assets/models/Player/ if present
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/models/Player" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith("X Bot.fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model != null && model.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                Avatar av = LoadAvatar(path);
                if (av != null)
                {
                    return av;
                }
            }
        }

        return LoadAvatar(DefaultPlayerFbx);
    }

    // Helper method to configure clip.
    private static void ConfigureClip(string fbxPath, Avatar sourceAvatar, bool loop)
    {
        if (!File.Exists(fbxPath))
        {
            return;
        }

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

    // Helper method to ensure trigger parameter.
    private static void EnsureTriggerParameter(AnimatorController controller, string paramName)
    {
        foreach (AnimatorControllerParameter p in controller.parameters)
        {
            if (p.name == paramName)
            {
                return;
            }
        }

        controller.AddParameter(paramName, AnimatorControllerParameterType.Trigger);
    }

    // Helper method to find state.
    private static AnimatorState FindState(AnimatorStateMachine sm, string stateName)
    {
        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state.name == stateName)
            {
                return child.state;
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
