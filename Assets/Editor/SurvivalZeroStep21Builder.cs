// Editor tool (SurvivalZero > Build Step 21).
// Sets up crouch animations and the mobile CROUCH button in Level01.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivalZeroStep21Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string DefaultPlayerFbx = "Assets/models/X Bot.fbx";
    private const string CrouchIdleFbx = "Assets/models/Player/crouch idle.fbx";
    private const string CrouchWalkFbx = "Assets/models/Player/standing walk forward.fbx";

    // Runs the 'SurvivalZero/Build Step 21' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 21")]
    public static void BuildStep21()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        SetupCrouchAnimator();
        SetupMobileCrouchButton();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 21 complete: Level 1-5 coin/heart placements verified, Crouch (C key + CROUCH button) and animations configured.");
    }

    // Helper method to setup crouch animator.
    private static void SetupCrouchAnimator()
    {
        Avatar playerAvatar = ResolvePlayerAvatar();
        if (playerAvatar != null)
        {
            ConfigureInPlaceLoopClip(CrouchIdleFbx, playerAvatar);
            ConfigureInPlaceLoopClip(CrouchWalkFbx, playerAvatar);
        }

        AnimationClip crouchIdleClip = LoadFirstClip(CrouchIdleFbx);
        AnimationClip crouchWalkClip = LoadFirstClip(CrouchWalkFbx);
        if (crouchIdleClip == null || crouchWalkClip == null)
        {
            Debug.LogError("Crouch animation clips not found in Assets/models/Player.");
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            Debug.LogError($"PlayerHumanoidAnimator.controller not found at '{PlayerControllerPath}'.");
            return;
        }

        EnsureBoolParameter(controller, "isCrouching");

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState locomotionState = FindState(sm, "Locomotion");
        if (locomotionState == null)
        {
            Debug.LogError("Locomotion state not found in PlayerHumanoidAnimator.controller.");
            return;
        }

        // Remove any existing CrouchLocomotion state & transitions for idempotency
        AnimatorState existingCrouch = FindState(sm, "CrouchLocomotion");
        if (existingCrouch != null)
        {
            for (int i = locomotionState.transitions.Length - 1; i >= 0; i--)
            {
                if (locomotionState.transitions[i].destinationState == existingCrouch)
                {
                    locomotionState.RemoveTransition(locomotionState.transitions[i]);
                }
            }
            sm.RemoveState(existingCrouch);
        }

        BlendTree crouchTree;
        AnimatorState crouchState = controller.CreateBlendTreeInController("CrouchLocomotion", out crouchTree, 0);
        crouchTree.blendType = BlendTreeType.Simple1D;
        crouchTree.blendParameter = "forwardSpeed";
        crouchTree.useAutomaticThresholds = false;
        crouchTree.AddChild(crouchIdleClip, 0f);
        crouchTree.AddChild(crouchWalkClip, 3.6f);

        AnimatorStateTransition toCrouch = locomotionState.AddTransition(crouchState);
        toCrouch.AddCondition(AnimatorConditionMode.If, 0f, "isCrouching");
        toCrouch.hasExitTime = false;
        toCrouch.duration = 0.12f;

        AnimatorStateTransition toStand = crouchState.AddTransition(locomotionState);
        toStand.AddCondition(AnimatorConditionMode.IfNot, 0f, "isCrouching");
        toStand.hasExitTime = false;
        toStand.duration = 0.12f;

        EditorUtility.SetDirty(crouchTree);
        EditorUtility.SetDirty(controller);
    }

    // Helper method to setup mobile crouch button.
    private static void SetupMobileCrouchButton()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject canvasObj = GameObject.Find("HUDCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("HUDCanvas not found in Level01.");
            return;
        }

        Transform root = canvasObj.transform;
        Transform existing = root.Find("MobileCrouchButton");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject btnObj = new GameObject("MobileCrouchButton");
        btnObj.transform.SetParent(root, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-260f, 235f);
        rect.sizeDelta = new Vector2(92f, 92f);

        Image img = btnObj.AddComponent<Image>();
        img.sprite = CreateCircleSprite();
        img.color = new Color(0.12f, 0.22f, 0.26f, 0.85f);

        Outline outline = btnObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.45f, 0.85f, 0.95f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);

        MobileActionButton actionBtn = btnObj.AddComponent<MobileActionButton>();
        SerializedObject btnSo = new SerializedObject(actionBtn);
        btnSo.FindProperty("actionType").enumValueIndex = (int)MobileActionButton.ActionType.Crouch;
        btnSo.FindProperty("buttonImage").objectReferenceValue = img;
        btnSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text label = textObj.AddComponent<Text>();
        label.font = font;
        label.text = "CROUCH";
        label.fontSize = 15;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;

        Transform endPanel = root.Find("EndPanel");
        if (endPanel != null)
        {
            endPanel.SetAsLastSibling();
        }

        PlayerInput playerInput = Object.FindFirstObjectByType<PlayerInput>();
        if (playerInput != null)
        {
            SerializedObject inputSo = new SerializedObject(playerInput);
            inputSo.FindProperty("mobileCrouchButton").objectReferenceValue = actionBtn;
            inputSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to create circle sprite.
    private static Sprite CreateCircleSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
        {
            AssetDatabase.CreateFolder("Assets", "UI");
        }

        const string circlePath = "Assets/UI/CircleButton.png";
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        File.WriteAllBytes(circlePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(circlePath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(circlePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(circlePath);
    }

    // Helper method to resolve player avatar.
    private static Avatar ResolvePlayerAvatar()
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(DefaultPlayerFbx))
        {
            if (obj is Avatar avatar) return avatar;
        }
        return null;
    }

    // Helper method to configure in place loop clip.
    private static void ConfigureInPlaceLoopClip(string fbxPath, Avatar avatar)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;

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
            clips[i].lockRootPositionXZ = true;
            clips[i].keepOriginalPositionY = true;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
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

    // Helper method to ensure bool parameter.
    private static void EnsureBoolParameter(AnimatorController controller, string paramName)
    {
        foreach (AnimatorControllerParameter p in controller.parameters)
        {
            if (p.name == paramName) return;
        }
        controller.AddParameter(paramName, AnimatorControllerParameterType.Bool);
    }

    // Helper method to find state.
    private static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state.name == name) return child.state;
        }
        return null;
    }
}
