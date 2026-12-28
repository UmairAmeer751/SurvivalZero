// Handles the on-screen left movement joystick for mobile, including sprint at full push.
// Used on HUDCanvas in Level01 and read by PlayerInput.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("References")]
    [SerializeField] private RectTransform backgroundRect;
    [SerializeField] private RectTransform handleRect;
    [SerializeField] private Image handleImage;

    [Header("Joystick Settings")]
    [SerializeField] private float handleRange = 85f;
    [SerializeField] [Range(0.05f, 0.4f)] private float deadZone = 0.12f;
    [SerializeField] [Range(0.4f, 0.95f)] private float runThreshold = 0.68f;
    [SerializeField] private bool showInEditorForTesting;

    private static readonly Color WalkHandleColor = new Color(0.92f, 0.94f, 0.96f, 0.92f);
    private static readonly Color RunHandleColor = new Color(0.96f, 0.65f, 0.12f, 0.98f);

    private int activePointerId = -1;

    public Vector2 Direction { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsDragging { get; private set; }

    // Shows the joystick only on mobile platforms or when testing in the Editor.
    private void Awake()
    {
        bool shouldEnable = Application.isMobilePlatform || showInEditorForTesting;
        gameObject.SetActive(shouldEnable);
    }

    // Resets the joystick state if disabled mid-drag.
    private void OnDisable()
    {
        ResetJoystick();
    }

    // Locks onto the touching finger and starts updating joystick direction.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsDragging && eventData.pointerId != activePointerId)
        {
            return;
        }

        activePointerId = eventData.pointerId;
        IsDragging = true;
        UpdateJoystick(eventData);
    }

    // Updates joystick direction while the locked finger drags.
    public void OnDrag(PointerEventData eventData)
    {
        if (!IsDragging || eventData.pointerId != activePointerId)
        {
            return;
        }

        UpdateJoystick(eventData);
    }

    // Resets the joystick when the locked finger lifts.
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
        {
            return;
        }

        ResetJoystick();
    }

    // Centers the handle and clears direction and sprint flags.
    private void ResetJoystick()
    {
        activePointerId = -1;
        IsDragging = false;
        Direction = Vector2.zero;
        IsRunning = false;

        if (handleRect != null)
        {
            handleRect.anchoredPosition = Vector2.zero;
        }

        if (handleImage != null)
        {
            handleImage.color = WalkHandleColor;
        }
    }

    // Converts touch position into normalized direction and checks the sprint threshold.
    private void UpdateJoystick(PointerEventData eventData)
    {
        if (backgroundRect == null || handleRect == null)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                backgroundRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        Vector2 clamped = Vector2.ClampMagnitude(localPoint, handleRange);
        handleRect.anchoredPosition = clamped;

        float normalizedMagnitude = handleRange > 0f ? clamped.magnitude / handleRange : 0f;
        if (normalizedMagnitude < deadZone)
        {
            Direction = Vector2.zero;
            IsRunning = false;
        }
        else
        {
            Direction = clamped.normalized;
            IsRunning = normalizedMagnitude > runThreshold;
        }

        if (handleImage != null)
        {
            handleImage.color = IsRunning ? RunHandleColor : WalkHandleColor;
        }
    }
}
