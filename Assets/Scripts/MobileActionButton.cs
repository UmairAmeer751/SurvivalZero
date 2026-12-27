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

    public void OnPointerDown(PointerEventData eventData)
    {
        pressedThisFrame = true;
        transform.localScale = Vector3.one * 0.92f;
        if (buttonImage != null)
        {
            buttonImage.color = normalColor * 0.8f;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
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
