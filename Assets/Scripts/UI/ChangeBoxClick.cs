using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class ChangeBoxClick : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Action onClick;
    public Action<bool> onHover;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && onClick != null) onClick();
    }
    public void OnPointerEnter(PointerEventData e) { if (onHover != null) onHover(true); }
    public void OnPointerExit(PointerEventData e) { if (onHover != null) onHover(false); }
}