// Highlights main menu buttons with inverted colors and an accent tab on hover or select.
// Used on UI buttons in MainMenu.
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

    // Finds the button background image and label text if not assigned.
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

    // Applies the initial highlight state when the button becomes active.
    private void OnEnable()
    {
        SetHighlighted(startSelected);
    }

    // Highlights the button when the mouse pointer enters it.
    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHighlighted(true);
    }

    // Removes highlight when the mouse pointer leaves the button.
    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlighted(false);
    }

    // Highlights the button when selected by keyboard or controller navigation.
    public void OnSelect(BaseEventData eventData)
    {
        SetHighlighted(true);
    }

    // Removes highlight when the button loses selection.
    public void OnDeselect(BaseEventData eventData)
    {
        SetHighlighted(false);
    }

    // Updates the background color, text color, and accent tab visibility.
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
