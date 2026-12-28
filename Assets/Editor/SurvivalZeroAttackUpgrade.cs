// Editor tool (SurvivalZero > Upgrade Player Attack Combo).
// Sets up the 3-hit axe combo animations and builds the PlayerAxe model.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroAttackUpgrade
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string DefaultPlayerFbx = "Assets/models/X Bot.fbx";
    private const string Attack1Fbx = "Assets/models/Player/standing melee attack horizontal.fbx";
    private const string Attack2Fbx = "Assets/models/Player/standing melee attack backhand.fbx";
    private const string Attack3Fbx = "Assets/models/Player/standing melee attack downward.fbx";
    private const string UpperBodyLayerName = "UpperBody";
    private const string AxeHandleMatPath = "Assets/Materials/Mat_AxeHandle.mat";
    private const string AxeBladeMatPath = "Assets/Materials/Mat_AxeBlade.mat";
    private const string MatFolder = "Assets/Materials/Environment";

    // Runs the 'SurvivalZero/Upgrade Player Attack Combo' Editor menu action.
    [MenuItem("SurvivalZero/Upgrade Player Attack Combo")]
    public static void UpgradeAttackCombo()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            Debug.LogError($"PlayerHumanoidAnimator.controller not found at '{PlayerControllerPath}'.");
            return;
        }

        Avatar playerAvatar = ResolvePlayerAvatar();
        if (playerAvatar != null)
        {
            ConfigureAttackClip(Attack1Fbx, playerAvatar);
            ConfigureAttackClip(Attack2Fbx, playerAvatar);
            ConfigureAttackClip(Attack3Fbx, playerAvatar);
        }

        AnimationClip clip1 = LoadFirstClip(Attack1Fbx);
        AnimationClip clip2 = LoadFirstClip(Attack2Fbx);
        AnimationClip clip3 = LoadFirstClip(Attack3Fbx) ?? clip1;

        if (clip1 == null)
        {
            Debug.LogError("Primary melee attack clip not found.");
            return;
        }

        EnsureParameter(controller, "attack", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "attackIndex", AnimatorControllerParameterType.Int);

        // Put full-body melee combo on Base Layer so legs, hips, torso, and arms commit to the swing
        AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
        AnimatorState locomotionState = FindState(baseSm, "Locomotion");
        if (locomotionState == null)
        {
            Debug.LogError("Locomotion state not found on Base Layer.");
            return;
        }

        ClearAttackAnyStateTransitions(baseSm);
        SetupComboAttackState(baseSm, locomotionState, "Attack1", clip1, 0, 1.15f, new Vector3(120f, 180f, 0f));
        SetupComboAttackState(baseSm, locomotionState, "Attack2", clip2 ?? clip1, 1, 1.20f, new Vector3(280f, 180f, 0f));
        SetupComboAttackState(baseSm, locomotionState, "Attack3", clip3, 2, 1.10f, new Vector3(440f, 180f, 0f));

        // Disable UpperBody layer override so it doesn't fight full-body swings
        int upperIndex = FindLayerIndex(controller, UpperBodyLayerName);
        if (upperIndex >= 0)
        {
            AnimatorControllerLayer[] layers = controller.layers;
            layers[upperIndex].defaultWeight = 0f;
            controller.layers = layers;
        }

        EditorUtility.SetDirty(controller);

        // Upgrade the PlayerAxe model in Level01 to look like a real tactical/woodcutter axe
        if (File.Exists(Level01Path))
        {
            Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
            RebuildRealisticPlayerAxe();
            EditorSceneManager.SaveScene(scene, Level01Path);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero: Full-body 3-hit axe combat & realistic PlayerAxe configured.");
    }

    // Helper method to rebuild realistic player axe.
    private static void RebuildRealisticPlayerAxe()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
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
            return;
        }

        Transform existing = rightHand.Find("PlayerAxe");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Material handleMat = AssetDatabase.LoadAssetAtPath<Material>(AxeHandleMatPath);
        Material bladeMat = AssetDatabase.LoadAssetAtPath<Material>(AxeBladeMatPath);
        Material gripMat = CreateOrLoadMat($"{MatFolder}/Mat_AxeGripWrap.mat", new Color(0.08f, 0.08f, 0.09f), 0.05f, 0.25f);
        Material steelDarkMat = CreateOrLoadMat($"{MatFolder}/Mat_AxeSteelDark.mat", new Color(0.22f, 0.24f, 0.26f), 0.85f, 0.45f);

        GameObject axeRoot = new GameObject("PlayerAxe");
        axeRoot.transform.SetParent(rightHand, false);
        axeRoot.transform.localPosition = new Vector3(0.02f, 0.06f, 0.03f);
        axeRoot.transform.localRotation = Quaternion.Euler(85f, 0f, 0f);
        axeRoot.AddComponent<AxeGripAdjuster>();

        // Grip wrap & pommel at hand
        CreatePart("GripWrap", PrimitiveType.Cylinder, axeRoot.transform,
            new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.044f, 0.11f, 0.044f), gripMat);
        CreatePart("Pommel", PrimitiveType.Cylinder, axeRoot.transform,
            new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(0.052f, 0.025f, 0.052f), steelDarkMat);

        // Wooden shaft
        CreatePart("AxeHandle", PrimitiveType.Cylinder, axeRoot.transform,
            new Vector3(0f, 0.30f, 0f), Vector3.zero, new Vector3(0.038f, 0.34f, 0.038f), handleMat);

        // Steel collar + main axe head + beveled sharp edge + rear hammer poll
        CreatePart("HeadCollar", PrimitiveType.Cube, axeRoot.transform,
            new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(0.052f, 0.11f, 0.075f), steelDarkMat);
        CreatePart("AxeHeadBody", PrimitiveType.Cube, axeRoot.transform,
            new Vector3(0f, 0.56f, 0.085f), Vector3.zero, new Vector3(0.036f, 0.15f, 0.14f), steelDarkMat);
        CreatePart("AxeBladeEdge", PrimitiveType.Cube, axeRoot.transform,
            new Vector3(0f, 0.56f, 0.175f), new Vector3(0f, 0f, 0f), new Vector3(0.014f, 0.185f, 0.065f), bladeMat);
        CreatePart("AxePoll", PrimitiveType.Cube, axeRoot.transform,
            new Vector3(0f, 0.56f, -0.055f), Vector3.zero, new Vector3(0.045f, 0.085f, 0.045f), steelDarkMat);
    }

    // Helper method to create part.
    private static void CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        if (mat != null)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }

    // Helper method to create or load mat.
    private static Material CreateOrLoadMat(string path, Color color, float metallic, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Helper method to clear attack any state transitions.
    private static void ClearAttackAnyStateTransitions(AnimatorStateMachine sm)
    {
        for (int i = sm.anyStateTransitions.Length - 1; i >= 0; i--)
        {
            AnimatorStateTransition t = sm.anyStateTransitions[i];
            if (t.destinationState != null && t.destinationState.name.StartsWith("Attack"))
            {
                sm.RemoveAnyStateTransition(t);
            }
        }
    }

    // Helper method to setup combo attack state.
    private static void SetupComboAttackState(
        AnimatorStateMachine sm,
        AnimatorState returnState,
        string stateName,
        AnimationClip clip,
        int attackIndexValue,
        float speed,
        Vector3 pos)
    {
        AnimatorState state = FindOrCreateState(sm, stateName, pos);
        state.motion = clip;
        state.speed = speed;
        state.tag = "Attack";

        AnimatorStateTransition anyToState = sm.AddAnyStateTransition(state);
        anyToState.AddCondition(AnimatorConditionMode.If, 0f, "attack");
        anyToState.AddCondition(AnimatorConditionMode.Equals, attackIndexValue, "attackIndex");
        anyToState.hasExitTime = false;
        anyToState.canTransitionToSelf = false;
        anyToState.duration = 0.06f;

        foreach (AnimatorStateTransition t in state.transitions)
        {
            state.RemoveTransition(t);
        }

        AnimatorStateTransition toReturn = state.AddTransition(returnState);
        toReturn.hasExitTime = true;
        toReturn.exitTime = 0.88f;
        toReturn.duration = 0.12f;
    }

    // Helper method to resolve player avatar.
    private static Avatar ResolvePlayerAvatar()
    {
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

    // Helper method to configure attack clip.
    private static void ConfigureAttackClip(string fbxPath, Avatar sourceAvatar)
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
            clips[i].loopTime = false;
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
        if (!File.Exists(fbxPath))
        {
            return null;
        }

        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }
        return null;
    }

    // Helper method to find layer index.
    private static int FindLayerIndex(AnimatorController controller, string layerName)
    {
        for (int i = 0; i < controller.layers.Length; i++)
        {
            if (controller.layers[i].name == layerName)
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

    // Helper method to find or create state.
    private static AnimatorState FindOrCreateState(AnimatorStateMachine sm, string stateName, Vector3 pos)
    {
        AnimatorState state = FindState(sm, stateName);
        return state ?? sm.AddState(stateName, pos);
    }

    // Helper method to ensure parameter.
    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter p in controller.parameters)
        {
            if (p.name == name)
            {
                return;
            }
        }
        controller.AddParameter(name, type);
    }
}
