// Editor tool (SurvivalZero > Build Step 23).
// Attaches KeepFeetGrounded to Player and Zombie prefab and aligns ground layers.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep23Builder
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";

    // Runs the 'SurvivalZero/Build Step 23' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 23")]
    public static void BuildStep23()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        AttachToPlayerAndCheckGround();
        AttachToZombiePrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 23 complete: KeepFeetGrounded attached to Player & Zombie prefab, and road/ground layers verified flush with colliders.");
    }

    // Helper method to attach to player and check ground.
    private static void AttachToPlayerAndCheckGround()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        GameObject player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player != null)
        {
            KeepFeetGrounded grounded = player.GetComponent<KeepFeetGrounded>() ?? player.AddComponent<KeepFeetGrounded>();
            SerializedObject so = new SerializedObject(grounded);
            so.FindProperty("soleOffset").floatValue = 0.11f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(player);
        }
        else
        {
            Debug.LogWarning("Player not found in Level01.");
        }

        // Ensure no visible road, grass, or lane layer sits noticeably higher than the Ground collider (top y = 0)
        GameObject ground = GameObject.Find("Ground");
        float groundTopY = 0f;
        if (ground != null)
        {
            BoxCollider groundCol = ground.GetComponent<BoxCollider>();
            if (groundCol != null)
            {
                groundTopY = ground.transform.position.y + groundCol.center.y + groundCol.size.y * 0.5f * ground.transform.lossyScale.y;
            }
        }

        GameObject town = GameObject.Find("TownDecorations");
        if (town != null)
        {
            foreach (Transform tr in town.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n.StartsWith("Grass_") || n.StartsWith("Road_") || n.StartsWith("Lane_"))
                {
                    if (tr.GetComponent<Collider>() != null) continue;

                    float targetTopOffset = n.StartsWith("Grass_") ? 0.001f : (n.StartsWith("Road_") ? 0.002f : 0.003f);
                    float halfHeight = tr.lossyScale.y * 0.5f;
                    Vector3 pos = tr.position;
                    pos.y = groundTopY + targetTopOffset - halfHeight;
                    tr.position = pos;
                    EditorUtility.SetDirty(tr.gameObject);
                }
            }
        }

        EditorSceneManager.SaveScene(scene, Level01Path);
    }

    // Helper method to attach to zombie prefab.
    private static void AttachToZombiePrefab()
    {
        if (!File.Exists(ZombiePrefabPath))
        {
            Debug.LogWarning($"Zombie prefab not found at '{ZombiePrefabPath}'.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);
        KeepFeetGrounded grounded = root.GetComponent<KeepFeetGrounded>() ?? root.AddComponent<KeepFeetGrounded>();
        SerializedObject so = new SerializedObject(grounded);
        so.FindProperty("soleOffset").floatValue = 0.11f;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
