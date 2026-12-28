// Editor tool (SurvivalZero > Build Step 11).
// Wires PlayerAttack and ZombieHealth components in Level01 and Zombie prefab.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep11Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerCharacterPath = "Assets/Models/X Bot.fbx";
    private const string PlayerAttackFbxPath = "Assets/Models/Player/standing melee attack horizontal.fbx";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";

    private const string ZombieFolder = "Assets/Models/Zombie";
    private const string ZombieDyingFbxPath = ZombieFolder + "/zombie dying.fbx";
    private const string ZombieControllerPath = "Assets/Animations/ZombieAnimator.controller";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";

    // Runs the 'SurvivalZero/Build Step 11' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 11")]
    public static void BuildStep11()
    {
        SetupPlayerAttackAnimation();
        SetupZombieDeathAnimation();
        SetupPlayerInScene();
        SetupZombiePrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 11 complete: Player attack and Zombie death/health configured.");
    }

    // Helper method to setup player attack animation.
    private static void SetupPlayerAttackAnimation()
    {
        if (!File.Exists(PlayerCharacterPath) || !File.Exists(PlayerAttackFbxPath))
        {
            Debug.LogWarning("Player X Bot or attack FBX missing.");
            return;
        }

        Avatar playerAvatar = LoadAvatar(PlayerCharacterPath);
        if (playerAvatar != null)
        {
            ConfigureClipFbx(PlayerAttackFbxPath, playerAvatar, false);
        }

        AnimationClip attackClip = LoadFirstClip(PlayerAttackFbxPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null || attackClip == null)
        {
            Debug.LogWarning("PlayerHumanoidAnimator or attack clip missing.");
            return;
        }

        EnsureTriggerParameter(controller, "attack");

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState locomotion = FindState(sm, "Locomotion");
        AnimatorState attackState = FindState(sm, "Attack");
        if (attackState == null)
        {
            attackState = sm.AddState("Attack");
            AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "attack");
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.08f;

            if (locomotion != null)
            {
                AnimatorStateTransition backToLocomotion = attackState.AddTransition(locomotion);
                backToLocomotion.hasExitTime = true;
                backToLocomotion.exitTime = 0.9f;
                backToLocomotion.duration = 0.12f;
            }
        }
        attackState.motion = attackClip;

        EditorUtility.SetDirty(controller);
    }

    // Helper method to setup zombie death animation.
    private static void SetupZombieDeathAnimation()
    {
        if (!File.Exists(ZombieDyingFbxPath))
        {
            Debug.LogWarning("zombie dying.fbx not found in Assets/Models/Zombie.");
            return;
        }

        string zombieModelPath = FindZombieCharacterFbx();
        Avatar zombieAvatar = !string.IsNullOrEmpty(zombieModelPath) ? LoadAvatar(zombieModelPath) : null;
        if (zombieAvatar != null)
        {
            ConfigureClipFbx(ZombieDyingFbxPath, zombieAvatar, false);
        }

        AnimationClip deathClip = LoadFirstClip(ZombieDyingFbxPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieControllerPath);
        if (controller == null || deathClip == null)
        {
            Debug.LogWarning("ZombieAnimator or death clip missing.");
            return;
        }

        EnsureTriggerParameter(controller, "die");

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState deathState = FindState(sm, "Death");
        if (deathState == null)
        {
            deathState = sm.AddState("Death");
            AnimatorStateTransition anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "die");
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.1f;
        }
        deathState.motion = deathClip;

        EditorUtility.SetDirty(controller);
    }

    // Helper method to setup player in scene.
    private static void SetupPlayerInScene()
    {
        if (!File.Exists(Level01Path))
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = GameObject.Find("Player");
        }

        if (player != null && player.GetComponent<PlayerAttack>() == null)
        {
            player.AddComponent<PlayerAttack>();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to setup zombie prefab.
    private static void SetupZombiePrefab()
    {
        if (!File.Exists(ZombiePrefabPath))
        {
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);
        if (root.GetComponent<ZombieHealth>() == null)
        {
            root.AddComponent<ZombieHealth>();
            PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Helper method to find zombie character fbx.
    private static string FindZombieCharacterFbx()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { ZombieFolder });
        string fallback = null;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            string file = Path.GetFileName(path).ToLowerInvariant();
            if (file.Contains("idle") || file.Contains("run") || file.Contains("attack") || file.Contains("dying") || file.Contains("death"))
            {
                continue;
            }
            if (file == "x bot.fbx")
            {
                fallback = path;
                continue;
            }
            return path;
        }
        return fallback;
    }

    // Helper method to configure clip fbx.
    private static void ConfigureClipFbx(string fbxPath, Avatar sourceAvatar, bool loop)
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
}
