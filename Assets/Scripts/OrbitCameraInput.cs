using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachineOrbitalFollow))]
public class OrbitCameraInput : MonoBehaviour
{
    [Header("Orbit")]
    [SerializeField] private float sensitivityX = 3f;
    [SerializeField] private float sensitivityY = 2f;
    [SerializeField] private float followBehindSpeed = 8f;

    [Header("Zoom")]
    [SerializeField] private float minRadius = 4f;
    [SerializeField] private float maxRadius = 16f;
    [SerializeField] private float zoomSpeed = 1.5f;

    private CinemachineOrbitalFollow orbital;
    private CinemachineCamera cmCamera;

    private void Awake()
    {
        orbital = GetComponent<CinemachineOrbitalFollow>();
        cmCamera = GetComponent<CinemachineCamera>();
    }

    private void Start()
    {
        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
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

        if (!Input.GetMouseButton(1))
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * sensitivityX;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivityY;

        orbital.HorizontalAxis.Value += mouseX;
        orbital.VerticalAxis.Value = Mathf.Clamp(
            orbital.VerticalAxis.Value - mouseY,
            orbital.VerticalAxis.Range.x,
            orbital.VerticalAxis.Range.y
        );
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f || Input.GetMouseButton(1))
        {
            return;
        }

        if (cmCamera != null && cmCamera.Follow != null)
        {
            float targetYaw = cmCamera.Follow.eulerAngles.y;
            orbital.HorizontalAxis.Value = Mathf.LerpAngle(
                orbital.HorizontalAxis.Value,
                targetYaw,
                followBehindSpeed * Time.deltaTime);
        }
    }
}
