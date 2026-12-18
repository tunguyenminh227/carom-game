using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Vùng tròn đại diện mặt bi cái nhìn từ sau. Kéo chấm tròn con (<see cref="handle"/>) để
/// chọn điểm chạm của đầu cơ: x là trái(-1)/phải(+1), y là cúp(-1)/trô(+1). Thả tay thì chấm
/// giữ nguyên chỗ, để cùng ngón tay đó còn kéo thanh lực. Bắn xong AimController đưa về giữa.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ContactPointPicker : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] RectTransform handle;
    [Tooltip("Bán kính vùng chọn, tính bằng pixel UI")]
    [SerializeField] float radiusPixels = 60f;
    [Tooltip("Gần tâm hơn chừng này (phần của bán kính) thì hút về đúng tâm, để dễ đánh không xoáy")]
    [SerializeField] float centerSnap = 0.12f;

    [Tooltip("Quả bi được phóng to trong lúc giữ tay (tuỳ chọn), để chọn cho chính xác")]
    [SerializeField] RectTransform ball;
    [Tooltip("Tỉ lệ quả bi lúc không chạm")]
    [SerializeField] float restScale = 1f;
    [Tooltip("Tỉ lệ quả bi lúc đang giữ tay")]
    [SerializeField] float pressedScale = 1f;

    /// <summary>Trong khoảng [-1, 1] theo cả hai trục; nhân với TableSpec.MaxSpinOffset khi dùng.</summary>
    public Vector2 Offset { get; private set; }

    RectTransform rect;

    void Awake() => rect = (RectTransform)transform;

    void OnDisable() => SetBallScale(restScale);

    public void OnPointerDown(PointerEventData eventData)
    {
        SetBallScale(pressedScale);
        UpdateFromPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData) => UpdateFromPointer(eventData);

    public void OnPointerUp(PointerEventData eventData) => SetBallScale(restScale);

    void SetBallScale(float scale)
    {
        if (ball != null) ball.localScale = new Vector3(scale, scale, 1f);
    }

    /// <summary>Đưa điểm chạm về giữa bi (không xoáy).</summary>
    public void ResetOffset()
    {
        Offset = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }

    /// <summary>Đặt sẵn điểm chạm (gợi ý, task 21). Cùng thang với <see cref="Offset"/>.</summary>
    public void SetOffset(Vector2 offset)
    {
        Offset = Vector2.ClampMagnitude(offset, 1f);
        if (handle != null) handle.anchoredPosition = Offset * radiusPixels;
    }

    void UpdateFromPointer(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out var local))
        {
            return;
        }

        Vector2 clamped = Vector2.ClampMagnitude(local, radiusPixels);
        if (clamped.magnitude < centerSnap * radiusPixels) clamped = Vector2.zero;
        Offset = clamped / radiusPixels;
        if (handle != null) handle.anchoredPosition = clamped;
    }
}
