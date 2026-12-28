// Editor tool (SurvivalZero > Build Step 22).
// Fixes crouch animation root height, collider alignment, and rebakes NavMesh.
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep22Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string DefaultPlayerFbx = "Assets/models/X Bot.fbx";
    private const string CrouchIdleFbx = "Assets/models/Player/crouch idle.fbx";
    private const string CrouchWalkFbx = "Assets/models/Player/standing walk forward.fbx";

    // Runs the 'SurvivalZero/Build Step 22' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 22")]
    public static void BuildStep22()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        FixCrouchClipsAndAnimator();
        FixLevel01PlayerAndColliders();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 22 complete: Crouch clips baked to Feet Y (XZ unbaked), CharacterController bottom & feet aligned, jumpable colliders matched to visual tops, and NavMesh rebuilt.");
    }

    // Helper method to fix crouch clips and animator.
    private static void FixCrouchClipsAndAnimator()
    {
        Avatar playerAvatar = ResolvePlayerAvatar();
        if (playerAvatar != null)
        {
            ConfigureCrouchClip(CrouchIdleFbx, playerAvatar);
            ConfigureCrouchClip(CrouchWalkFbx, playerAvatar);
        }

        AnimationClip crouchIdleClip = LoadFirstClip(CrouchIdleFbx);
        AnimationClip crouchWalkClip = LoadFirstClip(CrouchWalkFbx);
        if (crouchIdleClip == null || crouchWalkClip == null)
        {
            Debug.LogError("Crouch clips not found in Assets/models/Player.");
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
            if (child.state.name == "CrouchLocomotion" && child.state.motion is BlendTree blendTree)
            {
                blendTree.children = new ChildMotion[0];
                blendTree.blendType = BlendTreeType.Simple1D;
                blendTree.blendParameter = "forwardSpeed";
                blendTree.useAutomaticThresholds = false;
                blendTree.AddChild(crouchIdleClip, 0f);
                blendTree.AddChild(crouchWalkClip, 3.2f);
                EditorUtility.SetDirty(blendTree);
                EditorUtility.SetDirty(controller);
                break;
            }
        }
    }

    // Helper method to configure crouch clip.
    private static void ConfigureCrouchClip(string fbxPath, Avatar avatar)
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
            clips[i].lockRootHeightY = true;       // Bake Into Pose: Position Y
            clips[i].keepOriginalPositionY = false; // Based Upon: Feet
            clips[i].lockRootPositionXZ = false;   // XZ not baked
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    // Helper method to fix level01 player and colliders.
    private static void FixLevel01PlayerAndColliders()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        // 1. Align Player CharacterController skinWidth and Visual feet
        GameObject player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.skinWidth = 0.02f;
                float bottomLocalY = cc.center.y - cc.height * 0.5f;
                Transform visual = player.transform.Find("Visual");
                if (visual != null)
                {
                    visual.localPosition = new Vector3(visual.localPosition.x, bottomLocalY, visual.localPosition.z);
                    EditorUtility.SetDirty(visual.gameObject);
                }
                EditorUtility.SetDirty(cc);
            }
        }

        // 2. Fix jumpable object colliders across all 5 layouts (including inactive)
        GameObject layoutsRoot = GameObject.Find("LevelLayoutsStep20");
        if (layoutsRoot != null)
        {
            FixHierarchyColliders(layoutsRoot.transform, true);
        }

        GameObject townRoot = GameObject.Find("TownDecorations");
        if (townRoot != null)
        {
            FixHierarchyColliders(townRoot.transform, false);
        }

        GameObject apocRoot = GameObject.Find("ApocalypseDecorations");
        if (apocRoot != null)
        {
            FixHierarchyColliders(apocRoot.transform, false);
        }

        // 3. Rebuild NavMeshSurface
        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface != null)
        {
            surface.BuildNavMesh();
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to fix hierarchy colliders.
    private static void FixHierarchyColliders(Transform root, bool addMissingRoofColliders)
    {
        foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
        {
            if (tr == null) continue;
            GameObject go = tr.gameObject;
            string n = go.name;

            // Skip triggers (fire patches) and overhead pipes
            if (n.Contains("FirePatch") || n.Contains("OverheadPipe") || n.Contains("Window") || n.Contains("Door") || n.Contains("Leaf") || n.Contains("Bulb"))
            {
                continue;
            }

            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                continue;
            }

            string meshName = mf.sharedMesh.name;

            // Replace rounded CapsuleCollider on Cylinders (tanks, barrels, ground pipes) with flat-topped BoxCollider
            if (meshName.Contains("Cylinder"))
            {
                CapsuleCollider cap = go.GetComponent<CapsuleCollider>();
                if (cap != null)
                {
                    Object.DestroyImmediate(cap);
                    BoxCollider box = go.GetComponent<BoxCollider>() ?? go.AddComponent<BoxCollider>();
                    box.center = Vector3.zero;
                    box.size = new Vector3(1f, 2f, 1f);
                    EditorUtility.SetDirty(go);
                }
            }
            else if (meshName.Contains("Cube"))
            {
                // Ensure jumpable roofs, platforms, ramps, cars, crates, and walls have exact matching BoxColliders
                bool shouldEnsureCollider = addMissingRoofColliders
                    ? (n.Contains("Roof") || n.Contains("Platform") || n.Contains("Ramp"))
                    : (n.Contains("Cabin") || n.Contains("Chassis") || n.Contains("Crate") || n.Contains("Block"));

                BoxCollider box = go.GetComponent<BoxCollider>();
                if (box == null && shouldEnsureCollider)
                {
                    box = go.AddComponent<BoxCollider>();
                }

                if (box != null && !box.isTrigger)
                {
                    box.center = Vector3.zero;
                    box.size = Vector3.one;
                    EditorUtility.SetDirty(go);
                }
            }
        }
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
