using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum ActionType
    {
        Jump,
        Attack,
        Crouch
    }

    [SerializeField] private ActionType actionType = ActionType.Attack;
    [SerializeField] private Image buttonImage;
    [SerializeField] private bool showInEditorForTesting;

    private Color normalColor = Color.white;
    private bool pressedThisFrame;
    private int activePointerId = -1;

    public ActionType Action => actionType;

    private void Awake()
    {
        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
        }

        if (buttonImage != null)
        {
            normalColor = buttonImage.color;
        }

        bool shouldEnable = Application.isMobilePlatform || showInEditorForTesting;
        gameObject.SetActive(shouldEnable);
    }

    private void OnDisable()
    {
        activePointerId = -1;
        pressedThisFrame = false;
        transform.localScale = Vector3.one;
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != -1 && eventData.pointerId != activePointerId)
        {
            return;
        }

        activePointerId = eventData.pointerId;
        pressedThisFrame = true;
        transform.localScale = Vector3.one * 0.92f;
        if (buttonImage != null)
        {
            buttonImage.color = normalColor * 0.8f;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
        {
            return;
        }

        activePointerId = -1;
        transform.localScale = Vector3.one;
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
    }

    public bool ConsumePressed()
    {
        if (!pressedThisFrame)
        {
            return false;
        }

        pressedThisFrame = false;
        return true;
    }
}
