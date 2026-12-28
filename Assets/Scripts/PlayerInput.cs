// Collects all PC (keyboard/mouse) and mobile (joystick/buttons/swipe) input in one place.
// Used on the Player object and read by PlayerController, PlayerAttack, and OrbitCameraInput.
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerInput : MonoBehaviour
{
    [SerializeField] private MobileJoystick mobileJoystick;
    [SerializeField] private MobileActionButton mobileJumpButton;
    [SerializeField] private MobileActionButton mobileAttackButton;
    [SerializeField] private MobileActionButton mobileCrouchButton;

    [Header("Touch Camera")]
    [SerializeField] private float touchLookSensitivityX = 0.08f;
    [SerializeField] private float touchLookSensitivityY = 0.08f;

    public Vector2 MoveInput { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool AttackPressed { get; private set; }
    public bool CrouchPressed { get; private set; }
    public Vector2 LookInput { get; private set; }

    private int activeLookFingerId = -1;

    // Disables fake mouse events from touches and finds mobile UI controls.
    private void Awake()
    {
        Input.simulateMouseWithTouches = false;

        if (mobileJoystick == null)
        {
            mobileJoystick = FindFirstObjectByType<MobileJoystick>(FindObjectsInactive.Include);
        }

        if (mobileJumpButton == null || mobileAttackButton == null || mobileCrouchButton == null)
        {
            foreach (MobileActionButton btn in FindObjectsByType<MobileActionButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (btn.Action == MobileActionButton.ActionType.Jump && mobileJumpButton == null)
                {
                    mobileJumpButton = btn;
                }
                else if (btn.Action == MobileActionButton.ActionType.Attack && mobileAttackButton == null)
                {
                    mobileAttackButton = btn;
                }
                else if (btn.Action == MobileActionButton.ActionType.Crouch && mobileCrouchButton == null)
                {
                    mobileCrouchButton = btn;
                }
            }
        }
    }

    // Reads movement, action buttons, mouse attacks, and camera look each frame.
    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            MoveInput = Vector2.zero;
            SprintHeld = false;
            JumpPressed = false;
            AttackPressed = false;
            CrouchPressed = false;
            LookInput = Vector2.zero;
            activeLookFingerId = -1;
            return;
        }

        if (mobileJoystick != null && mobileJoystick.gameObject.activeInHierarchy && mobileJoystick.IsDragging)
        {
            MoveInput = mobileJoystick.Direction;
            SprintHeld = mobileJoystick.IsRunning;
        }
        else
        {
            MoveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            SprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        bool mobileJump = mobileJumpButton != null && mobileJumpButton.gameObject.activeInHierarchy && mobileJumpButton.ConsumePressed();
        bool mobileAttack = mobileAttackButton != null && mobileAttackButton.gameObject.activeInHierarchy && mobileAttackButton.ConsumePressed();
        bool mobileCrouch = mobileCrouchButton != null && mobileCrouchButton.gameObject.activeInHierarchy && mobileCrouchButton.ConsumePressed();

        bool hasTouches = Input.touchCount > 0;
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool mouseAttack = !hasTouches && Input.GetMouseButtonDown(0) && !pointerOverUI;

        JumpPressed = Input.GetKeyDown(KeyCode.Space) || mobileJump;
        AttackPressed = mouseAttack || mobileAttack;
        CrouchPressed = Input.GetKeyDown(KeyCode.C) || mobileCrouch;

        Vector2 touchLook = UpdateTouchLook();
        if (touchLook.sqrMagnitude > 0f)
        {
            LookInput = touchLook;
        }
        else if (!hasTouches && Input.GetMouseButton(1))
        {
            LookInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        }
        else
        {
            LookInput = Vector2.zero;
        }
    }

    // Tracks one right-half screen finger swipe for multi-touch camera rotation.
    private Vector2 UpdateTouchLook()
    {
        if (Input.touchCount == 0)
        {
            activeLookFingerId = -1;
            return Vector2.zero;
        }

        if (activeLookFingerId == -1)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && t.position.x >= Screen.width * 0.5f)
                {
                    bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                    if (!overUI)
                    {
                        activeLookFingerId = t.fingerId;
                        break;
                    }
                }
            }
        }

        if (activeLookFingerId == -1)
        {
            return Vector2.zero;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.fingerId != activeLookFingerId)
            {
                continue;
            }

            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                activeLookFingerId = -1;
                return Vector2.zero;
            }

            if (t.phase == TouchPhase.Moved)
            {
                float resScale = 1080f / Mathf.Max(1, Screen.height);
                return new Vector2(
                    t.deltaPosition.x * resScale * touchLookSensitivityX,
                    t.deltaPosition.y * resScale * touchLookSensitivityY);
            }

            return Vector2.zero;
        }

        activeLookFingerId = -1;
        return Vector2.zero;
    }
}
