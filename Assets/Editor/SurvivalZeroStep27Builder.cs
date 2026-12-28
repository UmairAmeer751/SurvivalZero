// Editor tool (SurvivalZero > Build Step 27).
// Moves player attack combo onto an UpperBody Animator layer with an upper-body Avatar Mask so legs keep animating while sprinting.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep27Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string DefaultControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string UpperBodyMaskPath = "Assets/Animations/UpperBodyMask.mask";
    private const string UpperBodyLayerName = "UpperBody";

    private const string Attack1Fbx = "Assets/models/Player/standing melee attack horizontal.fbx";
    private const string Attack2Fbx = "Assets/models/Player/standing melee attack backhand.fbx";
    private const string Attack3Fbx = "Assets/models/Player/standing melee attack downward.fbx";

    // Runs the 'SurvivalZero/Build Step 27' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 27")]
    public static void BuildStep27()
    {
        AnimatorController controller = ResolveActivePlayerController();
        if (controller == null)
        {
            Debug.LogError("SurvivalZero Step 27: Could not find the Player AnimatorController.");
            return;
        }

        Motion clip1 = FindExistingAttackMotion(controller, "Attack1") ?? LoadFirstClip(Attack1Fbx);
        Motion clip2 = FindExistingAttackMotion(controller, "Attack2") ?? LoadFirstClip(Attack2Fbx) ?? clip1;
        Motion clip3 = FindExistingAttackMotion(controller, "Attack3") ?? LoadFirstClip(Attack3Fbx) ?? clip1;

        if (clip1 == null)
        {
            Debug.LogError("SurvivalZero Step 27: Attack1 animation clip not found.");
            return;
        }

        EnsureParameter(controller, "attack", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "attackIndex", AnimatorControllerParameterType.Int);

        AvatarMask mask = CreateOrUpdateUpperBodyMask();

        // Remove any attack states and AnyState attack transitions from Base Layer (and any non-UpperBody layers)
        for (int i = 0; i < controller.layers.Length; i++)
        {
            if (controller.layers[i].name != UpperBodyLayerName)
            {
                RemoveAttackFromLayer(controller.layers[i].stateMachine);
            }
        }

        SetupUpperBodyLayer(controller, mask, clip1, clip2, clip3);

        EditorUtility.SetDirty(mask);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SurvivalZero Step 27 complete: '{AssetDatabase.GetAssetPath(controller)}' updated so attacks play only on UpperBody layer (weight 1, Override) with UpperBodyMask.");
    }

    // Finds the AnimatorController actually assigned to the Player in Level01, or falls back to the default path.
    private static AnimatorController ResolveActivePlayerController()
    {
        if (File.Exists(Level01Path))
        {
            Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
            GameObject player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
            if (player != null)
            {
                Animator anim = player.GetComponentInChildren<Animator>(true);
                if (anim != null && anim.runtimeAnimatorController != null)
                {
                    string path = AssetDatabase.GetAssetPath(anim.runtimeAnimatorController);
                    AnimatorController activeCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    if (activeCtrl != null)
                    {
                        return activeCtrl;
                    }
                }
            }
        }

        return AssetDatabase.LoadAssetAtPath<AnimatorController>(DefaultControllerPath);
    }

    // Creates or updates UpperBodyMask so only upper body (torso, head, arms, hands) is active, excluding legs, leg IK, and root.
    private static AvatarMask CreateOrUpdateUpperBodyMask()
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
        bool isNew = mask == null;
        if (isNew)
        {
            mask = new AvatarMask();
        }

        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);

        if (isNew)
        {
            AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
        }
        else
        {
            EditorUtility.SetDirty(mask);
        }

        return mask;
    }

    // Removes any attack states and attack transitions from the given state machine.
    private static void RemoveAttackFromLayer(AnimatorStateMachine sm)
    {
        if (sm == null) return;

        for (int i = sm.anyStateTransitions.Length - 1; i >= 0; i--)
        {
            AnimatorStateTransition t = sm.anyStateTransitions[i];
            if (IsAttackTransition(t))
            {
                sm.RemoveAnyStateTransition(t);
            }
        }

        foreach (ChildAnimatorState child in sm.states)
        {
            AnimatorState state = child.state;
            for (int i = state.transitions.Length - 1; i >= 0; i--)
            {
                if (IsAttackTransition(state.transitions[i]))
                {
                    state.RemoveTransition(state.transitions[i]);
                }
            }
        }

        for (int i = sm.states.Length - 1; i >= 0; i--)
        {
            AnimatorState state = sm.states[i].state;
            if (IsAttackState(state))
            {
                sm.RemoveState(state);
            }
        }
    }

    // Rebuilds the UpperBody layer cleanly with Empty default state and Attack1/Attack2/Attack3 combo states.
    private static void SetupUpperBodyLayer(
        AnimatorController controller,
        AvatarMask mask,
        Motion clip1,
        Motion clip2,
        Motion clip3)
    {
        int layerIndex = -1;
        for (int i = 0; i < controller.layers.Length; i++)
        {
            if (controller.layers[i].name == UpperBodyLayerName)
            {
                layerIndex = i;
                break;
            }
        }

        if (layerIndex < 0)
        {
            controller.AddLayer(UpperBodyLayerName);
            layerIndex = controller.layers.Length - 1;
        }

        AnimatorControllerLayer[] layers = controller.layers;
        AnimatorControllerLayer upperLayer = layers[layerIndex];
        upperLayer.blendingMode = AnimatorLayerBlendingMode.Override;
        upperLayer.defaultWeight = 1f;
        upperLayer.avatarMask = mask;

        AnimatorStateMachine sm = upperLayer.stateMachine;
        if (sm == null)
        {
            sm = new AnimatorStateMachine { name = UpperBodyLayerName, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(sm, controller);
            upperLayer.stateMachine = sm;
        }

        layers[layerIndex] = upperLayer;
        controller.layers = layers;

        // Clear existing transitions and states on UpperBody so running twice is safe
        for (int i = sm.anyStateTransitions.Length - 1; i >= 0; i--)
        {
            sm.RemoveAnyStateTransition(sm.anyStateTransitions[i]);
        }

        for (int i = sm.states.Length - 1; i >= 0; i--)
        {
            sm.RemoveState(sm.states[i].state);
        }

        AnimatorState emptyState = sm.AddState("Empty", new Vector3(240f, 40f, 0f));
        emptyState.motion = null;
        sm.defaultState = emptyState;

        AddComboAttackState(sm, emptyState, "Attack1", clip1, 0, 1.15f, new Vector3(80f, 180f, 0f));
        AddComboAttackState(sm, emptyState, "Attack2", clip2, 1, 1.20f, new Vector3(240f, 180f, 0f));
        AddComboAttackState(sm, emptyState, "Attack3", clip3, 2, 1.10f, new Vector3(400f, 180f, 0f));
    }

    // Adds one attack combo state and its AnyState -> Attack -> Empty transitions.
    private static void AddComboAttackState(
        AnimatorStateMachine sm,
        AnimatorState emptyState,
        string stateName,
        Motion clip,
        int attackIndexValue,
        float speed,
        Vector3 pos)
    {
        AnimatorState state = sm.AddState(stateName, pos);
        state.motion = clip;
        state.speed = speed;
        state.tag = "Attack";

        AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(state);
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "attack");
        anyToAttack.AddCondition(AnimatorConditionMode.Equals, attackIndexValue, "attackIndex");
        anyToAttack.hasExitTime = false;
        anyToAttack.canTransitionToSelf = false;
        anyToAttack.duration = 0.06f;

        AnimatorStateTransition toEmpty = state.AddTransition(emptyState);
        toEmpty.hasExitTime = true;
        toEmpty.exitTime = 0.88f;
        toEmpty.duration = 0.12f;
    }

    // Checks if a state is an attack state by name or tag.
    private static bool IsAttackState(AnimatorState state)
    {
        if (state == null) return false;
        return state.tag == "Attack" ||
               state.name.StartsWith("Attack", System.StringComparison.OrdinalIgnoreCase);
    }

    // Checks if a transition targets an attack state or uses the attack trigger/index.
    private static bool IsAttackTransition(AnimatorStateTransition t)
    {
        if (t == null) return false;
        if (IsAttackState(t.destinationState)) return true;

        foreach (AnimatorCondition c in t.conditions)
        {
            if (c.parameter == "attack" || c.parameter == "attackIndex")
            {
                return true;
            }
        }
        return false;
    }

    // Finds an existing attack motion clip on any layer of the controller.
    private static Motion FindExistingAttackMotion(AnimatorController controller, string stateName)
    {
        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            if (layer.stateMachine == null) continue;
            foreach (ChildAnimatorState child in layer.stateMachine.states)
            {
                if (child.state.name == stateName && child.state.motion != null)
                {
                    return child.state.motion;
                }
            }
        }
        return null;
    }

    // Loads the first non-preview AnimationClip from an FBX asset.
    private static AnimationClip LoadFirstClip(string fbxPath)
    {
        if (!File.Exists(fbxPath)) return null;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }
        return null;
    }

    // Adds an Animator parameter if it does not already exist.
    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter p in controller.parameters)
        {
            if (p.name == name) return;
        }
        controller.AddParameter(name, type);
    }
}
