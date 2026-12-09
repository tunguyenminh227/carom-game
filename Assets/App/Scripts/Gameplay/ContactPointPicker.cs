using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Vùng tròn đại diện mặt bi cái nhìn từ sau. Kéo chấm tròn con (<see cref="handle"/>) để
/// chọn điểm chạm của đầu cơ: x là trái(-1)/phải(+1), y là cúp(-1)/trô(+1). Thả tay thì
/// chấm quay về giữa (không xoáy), giống thao tác chọn điểm chạm trước mỗi cú ở game bida.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ContactPointPicker : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] RectTransform handle;
    [Tooltip("Bán kính vùng chọn, tính bằng pixel UI")]
    [SerializeField] float radiusPixels = 60f;

    /// <summary>Trong khoảng [-1, 1] theo cả hai trục; nhân với TableSpec.MaxSpinOffset khi dùng.</summary>
    public Vector2 Offset { get; private set; }

    RectTransform rect;

    void Awake() => rect = (RectTransform)transform;

    public void OnPointerDown(PointerEventData eventData) => UpdateFromPointer(eventData);
    public void OnDrag(PointerEventData eventData) => UpdateFromPointer(eventData);

    public void OnPointerUp(PointerEventData eventData)
    {
        Offset = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }

    void UpdateFromPointer(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out var local))
        {
            return;
        }

        Vector2 clamped = Vector2.ClampMagnitude(local, radiusPixels);
        Offset = clamped / radiusPixels;
        if (handle != null) handle.anchoredPosition = clamped;
    }
}
