// Keeps character and zombie feet touching the ground after animations run.
// Used on the Player, Zombie prefab, and MainMenu diorama zombies.
using UnityEngine;
using UnityEngine.AI;

public class KeepFeetGrounded : MonoBehaviour
{
    [SerializeField] private float soleOffset = 0.11f;
    [SerializeField] private bool useFixedGroundY;
    [SerializeField] private float fixedGroundY = 0.03f;

    private Animator animator;
    private Transform modelTransform;
    private CharacterController characterController;
    private NavMeshAgent navMeshAgent;
    private Transform leftFoot;
    private Transform rightFoot;

    private float lastLocalY;
    private bool hasOffset;

    // Caches movement components and finds the Animator and foot bones.
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        navMeshAgent = GetComponent<NavMeshAgent>();
        ResolveBones();
    }

    // Finds the visual model transform and the left and right foot bones.
    private void ResolveBones()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator == null)
        {
            return;
        }

        modelTransform = animator.transform;
        if (modelTransform == transform)
        {
            modelTransform = transform.Find("Visual");
        }

        leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);

        if (modelTransform != null)
        {
            lastLocalY = modelTransform.localPosition.y;
            hasOffset = true;
        }
    }

    // Shifts the visual model vertically after animation so the lowest foot stays grounded.
    private void LateUpdate()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (animator == null || modelTransform == null || leftFoot == null || rightFoot == null)
        {
            ResolveBones();
            if (modelTransform == null || leftFoot == null || rightFoot == null)
            {
                return;
            }
        }

        float targetBottomWorldY;

        if (characterController != null)
        {
            if (!characterController.isGrounded)
            {
                if (hasOffset)
                {
                    Vector3 lp = modelTransform.localPosition;
                    lp.y = lastLocalY;
                    modelTransform.localPosition = lp;
                }
                return;
            }

            targetBottomWorldY = transform.position.y + characterController.center.y - characterController.height * 0.5f;
        }
        else if (navMeshAgent != null)
        {
            if (!navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
            {
                return;
            }

            targetBottomWorldY = transform.position.y - navMeshAgent.baseOffset;
        }
        else if (useFixedGroundY)
        {
            targetBottomWorldY = fixedGroundY;
        }
        else
        {
            return;
        }

        float lowerFootWorldY = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
        float desiredFootBoneWorldY = targetBottomWorldY + soleOffset;
        float deltaY = desiredFootBoneWorldY - lowerFootWorldY;

        float scaleY = Mathf.Abs(transform.lossyScale.y) > 0.001f ? transform.lossyScale.y : 1f;
        Vector3 localPos = modelTransform.localPosition;
        localPos.y += deltaY / scaleY;
        modelTransform.localPosition = localPos;

        lastLocalY = localPos.y;
        hasOffset = true;
    }
}
