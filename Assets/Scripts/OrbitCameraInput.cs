using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachineOrbitalFollow))]
public class OrbitCameraInput : MonoBehaviour
{
    [SerializeField] private float sensitivityX = 3f;
    [SerializeField] private float sensitivityY = 2f;

    private CinemachineOrbitalFollow orbital;

    private void Awake()
    {
        orbital = GetComponent<CinemachineOrbitalFollow>();
    }

    private void Update()
    {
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
}
