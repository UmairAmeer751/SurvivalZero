// Adjusts the axe position and angle smoothly between idle, moving, and attacking.
// Used on the player's axe object under the character hand bone.
using UnityEngine;

public class AxeGripAdjuster : MonoBehaviour
{
    [Header("Standing (Shoulder Rest)")]
    [SerializeField] private Vector3 idlePosition = new Vector3(0.02f, 0.06f, 0.03f);
    [SerializeField] private Vector3 idleEuler = new Vector3(-35f, 10f, 15f);

    [Header("Moving (Forward)")]
    [SerializeField] private Vector3 movePosition = new Vector3(0.02f, 0.08f, 0.04f);
    [SerializeField] private Vector3 moveEuler = new Vector3(85f, 0f, 0f);

    [Header("Blend")]
    [SerializeField] private float maxSpeed = 8f;
    [SerializeField] private float smoothSpeed = 10f;

    private Animator animator;

    // Finds the Animator component on the parent player character.
    private void Awake()
    {
        animator = GetComponentInParent<Animator>();
    }

    // Blends the axe grip after animations update each frame.
    private void LateUpdate()
    {
        if (animator == null)
        {
            return;
        }

        AnimatorStateInfo baseState = animator.GetCurrentAnimatorStateInfo(0);
        if (baseState.IsTag("Attack") || baseState.IsName("Attack1") || baseState.IsName("Attack2") || baseState.IsName("Attack3"))
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, movePosition, smoothSpeed * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(moveEuler), smoothSpeed * Time.deltaTime);
            return;
        }

        float speed = animator.GetFloat("forwardSpeed");
        float t = maxSpeed > 0f ? Mathf.Clamp01(speed / maxSpeed) : 0f;

        Vector3 targetPos = Vector3.Lerp(idlePosition, movePosition, t);
        Quaternion targetRot = Quaternion.Slerp(Quaternion.Euler(idleEuler), Quaternion.Euler(moveEuler), t);

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, smoothSpeed * Time.deltaTime);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, smoothSpeed * Time.deltaTime);
    }
}
