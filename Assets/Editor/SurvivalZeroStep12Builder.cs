// Editor tool (SurvivalZero > Build Step 12).
// Attaches the axe to the player's right hand and assigns the swing animation.
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep12Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string PlayerCharacterPath = "Assets/Models/X Bot.fbx";
    private const string AttackFbxPath = "Assets/Models/Player/standing melee attack horizontal.fbx";
    private const string PlayerControllerPath = "Assets/Animations/PlayerHumanoidAnimator.controller";
    private const string MatFolder = "Assets/Materials";

    // Runs the 'SurvivalZero/Build Step 12' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 12")]
    public static void BuildStep12()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError("Level01.unity not found.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        Material handleMat = CreateOrLoadMaterial("Mat_AxeHandle", new Color(0.42f, 0.24f, 0.12f), 0.1f, 0.35f);
        Material bladeMat = CreateOrLoadMaterial("Mat_AxeBlade", new Color(0.62f, 0.65f, 0.70f), 0.85f, 0.65f);

        EnsureAxeAttackClip();

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);
        AttachAxeToPlayer(handleMat, bladeMat);

        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 12 complete: Axe attached to right hand and axe swing assigned.");
    }

    // Helper method to ensure axe attack clip.
    private static void EnsureAxeAttackClip()
    {
        if (!File.Exists(PlayerCharacterPath) || !File.Exists(AttackFbxPath))
        {
            Debug.LogWarning("X Bot.fbx or standing melee attack horizontal.fbx missing.");
            return;
        }

        Avatar playerAvatar = LoadAvatar(PlayerCharacterPath);
        if (playerAvatar != null)
        {
            ModelImporter importer = AssetImporter.GetAtPath(AttackFbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = playerAvatar;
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
        }

        AnimationClip attackClip = LoadFirstClip(AttackFbxPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller != null && attackClip != null)
        {
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states)
            {
                if (child.state.name == "Attack")
                {
                    child.state.motion = attackClip;
                    EditorUtility.SetDirty(controller);
                    break;
                }
            }
        }
    }

    // Helper method to attach axe to player.
    private static void AttachAxeToPlayer(Material handleMat, Material bladeMat)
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

        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogError("Player Animator not found.");
            return;
        }

        Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (rightHand == null)
        {
            rightHand = FindDeepChild(animator.transform, "RightHand");
        }

        if (rightHand == null)
        {
            Debug.LogError("RightHand bone not found on Player.");
            return;
        }

        Transform existingAxe = rightHand.Find("PlayerAxe");
        if (existingAxe != null)
        {
            Object.DestroyImmediate(existingAxe.gameObject);
        }

        GameObject axeRoot = new GameObject("PlayerAxe");
        axeRoot.transform.SetParent(rightHand, false);
        axeRoot.transform.localPosition = new Vector3(0.02f, 0.08f, 0.04f);
        axeRoot.transform.localRotation = Quaternion.Euler(85f, 0f, 0f);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "AxeHandle";
        handle.transform.SetParent(axeRoot.transform, false);
        handle.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        handle.transform.localScale = new Vector3(0.04f, 0.35f, 0.04f);
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        handle.GetComponent<MeshRenderer>().sharedMaterial = handleMat;

        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blade.name = "AxeBlade";
        blade.transform.SetParent(axeRoot.transform, false);
        blade.transform.localPosition = new Vector3(0f, 0.52f, 0.09f);
        blade.transform.localScale = new Vector3(0.03f, 0.18f, 0.22f);
        Object.DestroyImmediate(blade.GetComponent<Collider>());
        blade.GetComponent<MeshRenderer>().sharedMaterial = bladeMat;
    }

    // Helper method to find deep child.
    private static Transform FindDeepChild(Transform parent, string nameContains)
    {
        foreach (Transform child in parent)
        {
            if (child.name.IndexOf(nameContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return child;
            }
            Transform found = FindDeepChild(child, nameContains);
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

    // Helper method to create or load material.
    private static Material CreateOrLoadMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = $"{MatFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.color = color;
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", metallic);
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", smoothness);
        }
        EditorUtility.SetDirty(mat);
        return mat;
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
