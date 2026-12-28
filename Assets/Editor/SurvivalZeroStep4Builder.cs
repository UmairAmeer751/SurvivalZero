// Editor tool (SurvivalZero > Build Step 4).
// Sets up AudioManager, music/SFX clips, and ZombieAudio in the scenes.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroStep4Builder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level01Path = "Assets/Scenes/Level01.unity";
    private const string ZombiePrefabPath = "Assets/Prefabs/Zombie.prefab";

    // Runs the 'SurvivalZero/Build Step 4' Editor menu action.
    [MenuItem("SurvivalZero/Build Step 4")]
    public static void BuildStep4()
    {
        AudioClip musicClip = FindClip("music");
        AudioClip groanClip = FindClip("groan");
        AudioClip pickupClip = FindClip("pickup");
        AudioClip hurtClip = FindClip("hurt");

        if (File.Exists(MainMenuPath))
        {
            SetupAudioManagerInScene(MainMenuPath, musicClip, pickupClip, hurtClip);
        }

        if (File.Exists(Level01Path))
        {
            SetupAudioManagerInScene(Level01Path, musicClip, pickupClip, hurtClip);
        }

        SetupZombieAudioOnPrefab(groanClip);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SurvivalZero Step 4 audio setup complete.");
    }

    // Helper method to setup audio manager in scene.
    private static void SetupAudioManagerInScene(string scenePath, AudioClip musicClip, AudioClip pickupClip, AudioClip hurtClip)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("AudioManager");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject amObj = new GameObject("AudioManager");
        AudioSource musicSource = amObj.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.playOnAwake = false;

        AudioSource sfxSource = amObj.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.playOnAwake = false;

        AudioManager am = amObj.AddComponent<AudioManager>();

        SerializedObject so = new SerializedObject(am);
        so.FindProperty("musicSource").objectReferenceValue = musicSource;
        so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
        so.FindProperty("musicClip").objectReferenceValue = musicClip;
        so.FindProperty("pickupClip").objectReferenceValue = pickupClip;
        so.FindProperty("hurtClip").objectReferenceValue = hurtClip;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    // Helper method to setup zombie audio on prefab.
    private static void SetupZombieAudioOnPrefab(AudioClip groanClip)
    {
        if (!File.Exists(ZombiePrefabPath))
        {
            Debug.LogWarning("Zombie.prefab not found at " + ZombiePrefabPath);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);

        AudioSource src = root.GetComponent<AudioSource>();
        if (src == null)
        {
            src = root.AddComponent<AudioSource>();
        }
        src.spatialBlend = 1f;
        src.playOnAwake = false;

        ZombieAudio zombieAudio = root.GetComponent<ZombieAudio>();
        if (zombieAudio == null)
        {
            zombieAudio = root.AddComponent<ZombieAudio>();
        }

        SerializedObject so = new SerializedObject(zombieAudio);
        so.FindProperty("groanClip").objectReferenceValue = groanClip;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Helper method to find clip.
    private static AudioClip FindClip(string clipName)
    {
        string[] guids = AssetDatabase.FindAssets(clipName + " t:AudioClip", new[] { "Assets/Audio" });
        if (guids.Length == 0)
        {
            guids = AssetDatabase.FindAssets(clipName + " t:AudioClip");
        }

        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        Debug.LogWarning($"AudioClip '{clipName}' not found in Assets/Audio.");
        return null;
    }
}
