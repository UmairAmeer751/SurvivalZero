using UnityEngine;

public class PlayerInput : MonoBehaviour
{
    [SerializeField] private MobileJoystick mobileJoystick;
    [SerializeField] private MobileActionButton mobileJumpButton;
    [SerializeField] private MobileActionButton mobileAttackButton;

    public Vector2 MoveInput { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool AttackPressed { get; private set; }

    private void Awake()
    {
        if (mobileJoystick == null)
        {
            mobileJoystick = FindFirstObjectByType<MobileJoystick>(FindObjectsInactive.Include);
        }

        if (mobileJumpButton == null || mobileAttackButton == null)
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
            }
        }
    }

    private void Update()
    {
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

        JumpPressed = Input.GetKeyDown(KeyCode.Space) || mobileJump;
        AttackPressed = Input.GetMouseButtonDown(0) || mobileAttack;
    }
}
