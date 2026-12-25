using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Báo ngón tay đang vuốt trên nền màn mở cơ. <see cref="CueRevealScreen"/> tự gắn vào vùng chạm.</summary>
public class CueRevealDrag : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    const int None = int.MinValue;

    int pointer = None;

    public bool IsHeld => pointer != None;

    /// <summary>Quãng vuốt, tính theo chiều cao màn hình để máy nào cũng nhạy như nhau.</summary>
    public event Action<Vector2> Dragged;

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    public void OnPointerDown(PointerEventData e)
    {
        if (pointer == None) pointer = e.pointerId; // chỉ theo một ngón
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointer == e.pointerId) pointer = None;
    }

    public void OnDrag(PointerEventData e)
    {
        if (pointer == e.pointerId) Dragged?.Invoke(e.delta / Screen.height);
    }

    void OnDisable() => pointer = None;
}
