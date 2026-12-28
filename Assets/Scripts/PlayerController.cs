// Moves, jumps, sprints, and crouches the player using CharacterController and PlayerInput.
// Used on the Player object in Level01.
using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float acceleration = 20f;
    [SerializeField] private float deceleration = 35f;
    [SerializeField] private float turnSpeed = 720f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;

    [Header("Crouch")]
    [SerializeField] private float crouchSpeed = 2.2f;
    [SerializeField] private float crouchHeight = 1.0f;
    [SerializeField] private Vector3 crouchCenter = new Vector3(0f, 0.5f, 0f);

    private CharacterController controller;
    private PlayerInput input;
    private Transform cameraTransform;
    private Transform visualTransform;
    private Animator animator;

    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private bool isCrouching;
    private float standingHeight;
    private Vector3 standingCenter;
    private float standingBottomLocalY;

    // Caches components, saves standing collider size, and aligns visual feet.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        input = GetComponent<PlayerInput>();
        animator = GetComponentInChildren<Animator>();
        visualTransform = transform.Find("Visual");
        if (visualTransform == null && animator != null)
        {
            visualTransform = animator.transform;
        }

        standingHeight = controller.height;
        standingCenter = controller.center;
        standingBottomLocalY = standingCenter.y - standingHeight * 0.5f;
        AlignVisualToBottom();
    }

    // Caches the main camera transform for camera-relative movement.
    private void Start()
    {
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    // Updates crouch state and player movement every frame.
    private void Update()
    {
        HandleCrouchToggle();
        Move();
    }

    // Toggles crouch when pressed, checking headroom before standing back up.
    private void HandleCrouchToggle()
    {
        if (!input.CrouchPressed)
        {
            return;
        }

        if (!isCrouching)
        {
            isCrouching = true;
            ApplyControllerHeight(crouchHeight);
        }
        else if (CanStandUp())
        {
            isCrouching = false;
            ApplyControllerHeight(standingHeight);
        }
    }

    // Updates the CharacterController height and keeps its bottom in the same place.
    private void ApplyControllerHeight(float targetHeight)
    {
        controller.height = targetHeight;
        controller.center = new Vector3(
            standingCenter.x,
            standingBottomLocalY + targetHeight * 0.5f,
            standingCenter.z);
        AlignVisualToBottom();
    }

    // Keeps the visual character model aligned to the bottom of the collider.
    private void AlignVisualToBottom()
    {
        if (visualTransform != null)
        {
            visualTransform.localPosition = new Vector3(
                visualTransform.localPosition.x,
                standingBottomLocalY,
                visualTransform.localPosition.z);
        }
    }

    // Checks if there is enough overhead space to stand up without hitting a collider.
    private bool CanStandUp()
    {
        float radius = Mathf.Max(0.1f, controller.radius * 0.9f);
        Vector3 bottom = transform.position + Vector3.up * (standingBottomLocalY + radius + 0.05f);
        Vector3 top = transform.position + Vector3.up * (standingBottomLocalY + standingHeight - radius);
        Collider[] hits = Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider col in hits)
        {
            if (col != null && col != controller && !col.transform.IsChildOf(transform))
            {
                return false;
            }
        }
        return true;
    }

    // Computes horizontal speed, rotation, jump, gravity, and animator parameters.
    private void Move()
    {
        Vector3 moveDir = GetCameraRelativeDirection(input.MoveInput);

        float targetSpeed = isCrouching ? crouchSpeed : (input.SprintHeld ? sprintSpeed : walkSpeed);
        Vector3 targetVelocity = moveDir * targetSpeed;
        float rate = moveDir.sqrMagnitude > 0.001f ? acceleration : deceleration;

        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);

        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (controller.isGrounded && input.JumpPressed)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
        {
            animator.SetFloat("forwardSpeed", horizontalVelocity.magnitude);
            animator.SetBool("isCrouching", isCrouching);
        }
    }

    // Converts 2D input into a flat horizontal direction relative to the camera.
    private Vector3 GetCameraRelativeDirection(Vector2 rawInput)
    {
        if (rawInput.sqrMagnitude < 0.001f)
        {
            return Vector3.zero;
        }

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 dir = forward * rawInput.y + right * rawInput.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }
}
