// Rotates and zooms the Cinemachine camera around the player using PlayerInput.LookInput.
// Used on the CinemachineCamera in Level01.
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

[RequireComponent(typeof(CinemachineOrbitalFollow))]
public class OrbitCameraInput : MonoBehaviour
{
    [Header("Orbit")]
    [SerializeField] private float sensitivityX = 3f;
    [SerializeField] private float sensitivityY = 2f;

    [Header("Follow Damping")]
    [SerializeField] private Vector3 positionDamping = new Vector3(0.35f, 0.35f, 0.35f);

    [Header("Zoom")]
    [SerializeField] private float minRadius = 4f;
    [SerializeField] private float maxRadius = 16f;
    [SerializeField] private float zoomSpeed = 1.5f;

    private CinemachineOrbitalFollow orbital;
    private CinemachineCamera cmCamera;
    private PlayerInput playerInput;

    // Caches the Cinemachine orbital components and finds PlayerInput.
    private void Awake()
    {
        orbital = GetComponent<CinemachineOrbitalFollow>();
        cmCamera = GetComponent<CinemachineCamera>();
        playerInput = FindFirstObjectByType<PlayerInput>();
    }

    // Sets initial camera distance, pitch limits, damping, and field of view.
    private void Start()
    {
        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbital.TrackerSettings.BindingMode = BindingMode.WorldSpace;
        orbital.TrackerSettings.PositionDamping = positionDamping;
        orbital.HorizontalAxis.Recentering.Enabled = false;
        orbital.VerticalAxis.Recentering.Enabled = false;

        orbital.Radius = 7f;
        orbital.VerticalAxis.Range = new Vector2(-10f, 65f);
        orbital.VerticalAxis.Value = 20f;

        if (cmCamera != null)
        {
            cmCamera.Lens.FieldOfView = 40f;
            if (cmCamera.Follow != null)
            {
                orbital.HorizontalAxis.Value = cmCamera.Follow.eulerAngles.y;
            }
        }
    }

    // Applies scroll-wheel zoom and orbits the camera using PlayerInput.LookInput.
    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            orbital.Radius = Mathf.Clamp(orbital.Radius - scroll * zoomSpeed, minRadius, maxRadius);
        }

        if (playerInput == null)
        {
            playerInput = FindFirstObjectByType<PlayerInput>();
        }

        Vector2 look = playerInput != null ? playerInput.LookInput : Vector2.zero;
        if (look.sqrMagnitude < 0.000001f)
        {
            return;
        }

        float lookX = look.x * sensitivityX;
        float lookY = look.y * sensitivityY;

        orbital.HorizontalAxis.Value += lookX;
        orbital.VerticalAxis.Value = Mathf.Clamp(
            orbital.VerticalAxis.Value - lookY,
            orbital.VerticalAxis.Range.x,
            orbital.VerticalAxis.Range.y
        );
    }
}
