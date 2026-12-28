// Editor tool (SurvivalZero > Set Battlefield Camera).
// Positions the Cinemachine camera for a wider battlefield view in Level01.
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurvivalZeroBattlefieldCamera
{
    private const string Level01Path = "Assets/Scenes/Level01.unity";

    // Runs the 'SurvivalZero/Set Battlefield Camera' Editor menu action.
    [MenuItem("SurvivalZero/Set Battlefield Camera")]
    public static void ApplyBattlefieldCamera()
    {
        if (!File.Exists(Level01Path))
        {
            Debug.LogError($"Level01.unity not found at '{Level01Path}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        CinemachineOrbitalFollow orbital = Object.FindFirstObjectByType<CinemachineOrbitalFollow>();
        if (orbital == null)
        {
            Debug.LogError("CinemachineOrbitalFollow (OrbitCamera) not found in Level01.");
            return;
        }

        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbital.Radius = 7f;
        orbital.VerticalAxis.Range = new Vector2(-10f, 65f);
        orbital.VerticalAxis.Value = 20f;

        CinemachineCamera cmCam = orbital.GetComponent<CinemachineCamera>();
        if (cmCam != null)
        {
            cmCam.Lens.FieldOfView = 40f;
        }

        CinemachineRotationComposer composer = orbital.GetComponent<CinemachineRotationComposer>();
        if (composer != null)
        {
            composer.TargetOffset = new Vector3(0f, 1.2f, 0f);
        }

        EditorUtility.SetDirty(orbital.gameObject);
        EditorSceneManager.SaveScene(scene, Level01Path);
        AssetDatabase.SaveAssets();

        Debug.Log("SurvivalZero: Battlefield overview camera configured in Level01.");
    }
}
