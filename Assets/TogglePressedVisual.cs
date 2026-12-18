using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Swaps a Toggle checkmark sprite while the pointer is pressed without modifying Toggle state.
/// </summary>
public class TogglePressedVisual : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private Toggle targetToggle;
    [SerializeField] private Image checkmarkImage;
    [SerializeField] private Sprite normalTickSprite;
    [SerializeField] private Sprite pressedTickSprite;

    public void Configure(Toggle toggle, Image checkmark, Sprite normalSprite, Sprite pressedSprite)
    {
        targetToggle = toggle;
        checkmarkImage = checkmark;
        normalTickSprite = normalSprite;
        pressedTickSprite = pressedSprite;
        ApplyPressedState(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (targetToggle != null && !targetToggle.IsInteractable())
        {
            return;
        }

        ApplyPressedState(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ApplyPressedState(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ApplyPressedState(false);
    }

    private void OnDisable()
    {
        ApplyPressedState(false);
    }

    private void ApplyPressedState(bool isPressed)
    {
        if (checkmarkImage == null)
        {
            return;
        }

        Sprite targetSprite = isPressed && pressedTickSprite != null ? pressedTickSprite : normalTickSprite;
        if (targetSprite != null)
        {
            checkmarkImage.sprite = targetSprite;
        }
    }
}
