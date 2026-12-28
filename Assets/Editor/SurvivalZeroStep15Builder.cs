// Editor tool (SurvivalZero > Build Step 15).
// Moves the attack animation onto an UpperBody Animator layer with an Avatar Mask.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SurvivalZeroStep15Builder
{
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string UpperBodyMaskPath = "Assets/Animations/UpperBodyMask.mask";
    private const string PlayerAttackFbxPath = "Assets/Models/Player/standing melee attack horizontal.fbx";
    private const string UpperBodyLayerName = "UpperBody";

    // Runs the 'SurvivalZero/Build Step 15' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 15")]
    public static void BuildStep15()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            Debug.LogError($"PlayerHumanoidAnimator.controller not found at {PlayerControllerPath}.");
            return;
        }

        AnimationClip attackClip = ResolveAttackClip(controller);
        if (attackClip == null)
        {
            Debug.LogError("Attack AnimationClip not found on controller or in standing melee attack horizontal.fbx.");
            return;
        }

        EnsureTriggerParameter(controller, "attack");

        AvatarMask upperBodyMask = CreateOrUpdateUpperBodyMask();

        RemoveAttackFromBaseLayer(controller.layers[0].stateMachine);
        SetupUpperBodyLayer(controller, upperBodyMask, attackClip);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 15 complete: Attack moved to UpperBody Animator layer with Avatar Mask.");
    }

    // Helper method to resolve attack clip.
    private static AnimationClip ResolveAttackClip(AnimatorController controller)
    {
        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            AnimatorState attackState = FindState(layer.stateMachine, "Attack");
            if (attackState != null && attackState.motion is AnimationClip clip)
            {
                return clip;
            }
        }

        if (!File.Exists(PlayerAttackFbxPath))
        {
            return null;
        }

        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(PlayerAttackFbxPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }

        return null;
    }

    // Helper method to create or update upper body mask.
    private static AvatarMask CreateOrUpdateUpperBodyMask()
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
        bool isNew = mask == null;
        if (isNew)
        {
            mask = new AvatarMask();
        }

        // Torso, head, arms, and hands on; root and legs off.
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

    // Helper method to remove attack from base layer.
    private static void RemoveAttackFromBaseLayer(AnimatorStateMachine baseSm)
    {
        AnimatorState attackState = FindState(baseSm, "Attack");
        if (attackState == null)
        {
            return;
        }

        AnimatorStateTransition[] anyTransitions = baseSm.anyStateTransitions;
        foreach (AnimatorStateTransition t in anyTransitions)
        {
            if (t.destinationState == attackState)
            {
                baseSm.RemoveAnyStateTransition(t);
            }
        }

        foreach (ChildAnimatorState child in baseSm.states)
        {
            AnimatorState state = child.state;
            if (state == attackState)
            {
                continue;
            }

            foreach (AnimatorStateTransition t in state.transitions)
            {
                if (t.destinationState == attackState)
                {
                    state.RemoveTransition(t);
                }
            }
        }

        baseSm.RemoveState(attackState);
    }

    // Helper method to setup upper body layer.
    private static void SetupUpperBodyLayer(AnimatorController controller, AvatarMask mask, AnimationClip attackClip)
    {
        int upperIndex = FindLayerIndex(controller, UpperBodyLayerName);
        if (upperIndex < 0)
        {
            controller.AddLayer(UpperBodyLayerName);
            upperIndex = FindLayerIndex(controller, UpperBodyLayerName);
        }

        AnimatorControllerLayer[] layers = controller.layers;
        layers[upperIndex].avatarMask = mask;
        layers[upperIndex].blendingMode = AnimatorLayerBlendingMode.Override;
        layers[upperIndex].defaultWeight = 1f;
        controller.layers = layers;

        AnimatorStateMachine upperSm = controller.layers[upperIndex].stateMachine;

        AnimatorState emptyState = FindState(upperSm, "Empty");
        if (emptyState == null)
        {
            emptyState = upperSm.AddState("Empty", new Vector3(260f, 40f, 0f));
        }
        emptyState.motion = null;
        upperSm.defaultState = emptyState;

        AnimatorState attackState = FindState(upperSm, "Attack");
        if (attackState == null)
        {
            attackState = upperSm.AddState("Attack", new Vector3(260f, 140f, 0f));
        }
        attackState.motion = attackClip;

        bool hasAnyToAttack = false;
        foreach (AnimatorStateTransition t in upperSm.anyStateTransitions)
        {
            if (t.destinationState == attackState)
            {
                hasAnyToAttack = true;
                break;
            }
        }

        if (!hasAnyToAttack)
        {
            AnimatorStateTransition anyToAttack = upperSm.AddAnyStateTransition(attackState);
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "attack");
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.08f;
        }

        bool hasAttackToEmpty = false;
        foreach (AnimatorStateTransition t in attackState.transitions)
        {
            if (t.destinationState == emptyState)
            {
                hasAttackToEmpty = true;
                break;
            }
        }

        if (!hasAttackToEmpty)
        {
            AnimatorStateTransition attackToEmpty = attackState.AddTransition(emptyState);
            attackToEmpty.hasExitTime = true;
            attackToEmpty.exitTime = 0.9f;
            attackToEmpty.duration = 0.12f;
        }
    }

    // Helper method to find layer index.
    private static int FindLayerIndex(AnimatorController controller, string layerName)
    {
        AnimatorControllerLayer[] layers = controller.layers;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].name == layerName)
            {
                return i;
            }
        }
        return -1;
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

    // Helper method to ensure trigger parameter.
    private static void EnsureTriggerParameter(AnimatorController controller, string paramName)
    {
        foreach (AnimatorControllerParameter param in controller.parameters)
        {
            if (param.name == paramName && param.type == AnimatorControllerParameterType.Trigger)
            {
                return;
            }
        }
        controller.AddParameter(paramName, AnimatorControllerParameterType.Trigger);
    }
}
