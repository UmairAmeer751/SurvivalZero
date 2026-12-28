// Editor tool (SurvivalZero > Build Step 26).
// Removes old/duplicate MainMenu dioramas and grounds kept zombies for Play mode.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep26Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const float MenuRoadTopY = 0.03f;

    // Runs the 'SurvivalZero/Build Step 26' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 26")]
    public static void BuildStep26()
    {
        if (!File.Exists(MainMenuPath))
        {
            Debug.LogError($"MainMenu.unity not found at '{MainMenuPath}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        int removedDioramas = 0;
        removedDioramas += DestroyAllByExactName("MainMenuDiorama");
        removedDioramas += DestroyAllByExactName("MenuDiorama");

        GameObject activeDiorama = GameObject.Find("MainMenuDioramaStep18");
        Transform activeRoot = activeDiorama != null ? activeDiorama.transform : null;

        int removedStrayZombies = RemoveStrayOrDuplicateZombies(activeRoot);
        int groundedCount = GroundKeptMenuZombies(activeRoot);

        EditorSceneManager.SaveScene(scene, MainMenuPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SurvivalZero Step 26 complete: Removed {removedDioramas} old diorama(s) and {removedStrayZombies} stray/duplicate zombie(s); grounded {groundedCount} MainMenu zombie(s) for Editor and Play.");
    }

    // Helper method to destroy all by exact name.
    private static int DestroyAllByExactName(string targetName)
    {
        int count = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go != null && go.name == targetName)
            {
                Object.DestroyImmediate(go);
                count++;
            }
        }
        return count;
    }

    // Helper method to remove stray or duplicate zombies.
    private static int RemoveStrayOrDuplicateZombies(Transform activeRoot)
    {
        var allRoots = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name.IndexOf("Zombie", System.StringComparison.OrdinalIgnoreCase) < 0) continue;

            // Only process top-most zombie root objects
            bool hasZombieParent = false;
            Transform p = go.transform.parent;
            while (p != null)
            {
                if (p.name.IndexOf("Zombie", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasZombieParent = true;
                    break;
                }
                p = p.parent;
            }

            if (!hasZombieParent)
            {
                allRoots.Add(go);
            }
        }

        int removed = 0;
        var seenNames = new HashSet<string>();

        foreach (GameObject zombie in allRoots)
        {
            if (zombie == null) continue;

            bool underActiveDiorama = activeRoot != null && zombie.transform.IsChildOf(activeRoot);
            if (!underActiveDiorama || !seenNames.Add(zombie.name))
            {
                Object.DestroyImmediate(zombie);
                removed++;
            }
        }

        return removed;
    }

    // Helper method to ground kept menu zombies.
    private static int GroundKeptMenuZombies(Transform activeRoot)
    {
        if (activeRoot == null)
        {
            return 0;
        }

        int grounded = 0;
        for (int i = 0; i < activeRoot.childCount; i++)
        {
            Transform child = activeRoot.GetChild(i);
            if (child == null) continue;
            if (child.name.IndexOf("Zombie", System.StringComparison.OrdinalIgnoreCase) < 0) continue;

            float scaleY = Mathf.Abs(child.localScale.y) > 0.001f ? child.localScale.y : 1f;
            Transform visual = child.Find("Visual");
            float yOffset = visual != null ? -visual.localPosition.y * scaleY : scaleY;

            Vector3 pos = child.position;
            pos.y = MenuRoadTopY + yOffset;
            child.position = pos;

            KeepFeetGrounded kfg = child.GetComponent<KeepFeetGrounded>() ?? child.gameObject.AddComponent<KeepFeetGrounded>();
            SerializedObject so = new SerializedObject(kfg);
            so.FindProperty("soleOffset").floatValue = 0.11f;
            so.FindProperty("useFixedGroundY").boolValue = true;
            so.FindProperty("fixedGroundY").floatValue = MenuRoadTopY;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(child.gameObject);
            grounded++;
        }

        return grounded;
    }
}
