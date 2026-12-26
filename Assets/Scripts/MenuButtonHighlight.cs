using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MenuButtonHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Text labelText;
    [SerializeField] private GameObject accentTab;
    [SerializeField] private bool startSelected;

    private static readonly Color NormalBgColor = new Color(0.04f, 0.06f, 0.07f, 0.68f);
    private static readonly Color HighlightBgColor = new Color(0.96f, 0.96f, 0.96f, 0.98f);
    private static readonly Color NormalTextColor = new Color(0.92f, 0.94f, 0.95f, 1f);
    private static readonly Color HighlightTextColor = new Color(0.08f, 0.09f, 0.10f, 1f);

    private bool isHoveredOrSelected;

    private void Awake()
    {
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }

        if (labelText == null)
        {
            labelText = GetComponentInChildren<Text>();
        }
    }

    private void OnEnable()
    {
        SetHighlighted(startSelected);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHighlighted(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlighted(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetHighlighted(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetHighlighted(false);
    }

    public void SetHighlighted(bool highlighted)
    {
        isHoveredOrSelected = highlighted;

        if (backgroundImage != null)
        {
            backgroundImage.color = isHoveredOrSelected ? HighlightBgColor : NormalBgColor;
        }

        if (labelText != null)
        {
            labelText.color = isHoveredOrSelected ? HighlightTextColor : NormalTextColor;
        }

        if (accentTab != null)
        {
            accentTab.SetActive(isHoveredOrSelected);
        }
    }
}
