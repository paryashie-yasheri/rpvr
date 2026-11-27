using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class UIWhiteHoverOverlay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public Image overlay;

    public void OnPointerEnter(PointerEventData eventData) => SetVisible(true);
    public void OnPointerExit(PointerEventData eventData) => SetVisible(false);
    public void OnSelect(BaseEventData eventData) => SetVisible(true);
    public void OnDeselect(BaseEventData eventData) => SetVisible(false);

    private void OnDisable() => SetVisible(false);

    private void SetVisible(bool visible)
    {
        if (overlay && overlay.gameObject.activeSelf != visible)
            overlay.gameObject.SetActive(visible);
    }
}
