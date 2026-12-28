// Editor tool (SurvivalZero > Build Step 5).
// Sets up player visuals and initial animator controller.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep5Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string AnimFolder = "Assets/Animations";
    private const string IdleClipPath = AnimFolder + "/Idle.anim";
    private const string RunClipPath = AnimFolder + "/Run.anim";
    private const string ControllerPath = AnimFolder + "/PlayerAnimator.controller";

    // Runs the 'SurvivalZero/Build Step 5' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 5")]
    public static void BuildStep5()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        EnsureFolder("Assets", "Animations");

        AnimationClip idleClip = CreateIdleClip();
        AnimationClip runClip = CreateRunClip();
        AnimatorController animController = CreateAnimatorController(idleClip, runClip);

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        SetupPlayerVisualAndAnimator(animController);

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 5 player visuals and animation built.");
    }

    // Helper method to setup player visual and animator.
    private static void SetupPlayerVisualAndAnimator(AnimatorController animController)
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

        Transform existingVisual = player.transform.Find("Visual");
        if (existingVisual != null)
        {
            Object.DestroyImmediate(existingVisual.gameObject);
        }

        MeshRenderer playerRenderer = player.GetComponent<MeshRenderer>();
        if (playerRenderer != null)
        {
            playerRenderer.enabled = true;
        }

        Material playerMat = playerRenderer != null
            ? playerRenderer.sharedMaterial
            : null;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        CreateLimb("LeftArm", visual.transform, new Vector3(-0.62f, 0.2f, 0f), new Vector3(0.22f, 0.65f, 0.22f), playerMat);
        CreateLimb("RightArm", visual.transform, new Vector3(0.62f, 0.2f, 0f), new Vector3(0.22f, 0.65f, 0.22f), playerMat);
        CreateLimb("LeftLeg", visual.transform, new Vector3(-0.22f, -0.65f, 0f), new Vector3(0.24f, 0.7f, 0.24f), playerMat);
        CreateLimb("RightLeg", visual.transform, new Vector3(0.22f, -0.65f, 0f), new Vector3(0.24f, 0.7f, 0.24f), playerMat);

        Animator animator = visual.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.runtimeAnimatorController = animController;
    }

    // Helper method to create limb.
    private static void CreateLimb(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject limb = GameObject.CreatePrimitive(PrimitiveType.Cube);
        limb.name = name;
        limb.transform.SetParent(parent, false);
        limb.transform.localPosition = localPos;
        limb.transform.localScale = localScale;

        BoxCollider col = limb.GetComponent<BoxCollider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        if (mat != null)
        {
            limb.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }

    // Helper method to create idle clip.
    private static AnimationClip CreateIdleClip()
    {
        AnimationClip clip = new AnimationClip();
        AnimationCurve sway = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 3f),
            new Keyframe(2f, 0f)
        );

        clip.SetCurve("LeftArm", typeof(Transform), "localEulerAngles.x", sway);
        clip.SetCurve("RightArm", typeof(Transform), "localEulerAngles.x", sway);

        SetLooping(clip);
        SaveClipAsset(clip, IdleClipPath);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
    }

    // Helper method to create run clip.
    private static AnimationClip CreateRunClip()
    {
        AnimationClip clip = new AnimationClip();

        AnimationCurve swingA = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.15f, 35f),
            new Keyframe(0.30f, 0f),
            new Keyframe(0.45f, -35f),
            new Keyframe(0.60f, 0f)
        );

        AnimationCurve swingB = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.15f, -35f),
            new Keyframe(0.30f, 0f),
            new Keyframe(0.45f, 35f),
            new Keyframe(0.60f, 0f)
        );

        clip.SetCurve("LeftArm", typeof(Transform), "localEulerAngles.x", swingA);
        clip.SetCurve("RightArm", typeof(Transform), "localEulerAngles.x", swingB);
        clip.SetCurve("LeftLeg", typeof(Transform), "localEulerAngles.x", swingB);
        clip.SetCurve("RightLeg", typeof(Transform), "localEulerAngles.x", swingA);

        SetLooping(clip);
        SaveClipAsset(clip, RunClipPath);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(RunClipPath);
    }

    // Helper method to create animator controller.
    private static AnimatorController CreateAnimatorController(AnimationClip idleClip, AnimationClip runClip)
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

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        foreach (AnimatorStateTransition t in sm.anyStateTransitions)
        {
            t.hasExitTime = false;
        }
        foreach (ChildAnimatorState child in sm.states)
        {
            foreach (AnimatorStateTransition t in child.state.transitions)
            {
                t.hasExitTime = false;
            }
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // Helper method to set looping.
    private static void SetLooping(AnimationClip clip)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }

    // Helper method to save clip asset.
    private static void SaveClipAsset(AnimationClip clip, string path)
    {
        if (File.Exists(path))
        {
            AssetDatabase.DeleteAsset(path);
        }
        AssetDatabase.CreateAsset(clip, path);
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
