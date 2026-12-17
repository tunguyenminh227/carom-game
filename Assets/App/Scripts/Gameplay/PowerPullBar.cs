using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Thanh lực hình cây cơ (docs/menu-ui.md mục 5): đặt tay vào thanh, kéo xuống để lấy lực, thả
/// tay là bắn. Lực tính theo đoạn kéo từ chỗ đặt tay, nên đặt ở đâu trên thanh cũng được. Đẩy
/// cơ về lại trên cùng rồi thả thì huỷ, không bắn.
/// </summary>
public class PowerPullBar : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    [Tooltip("Hình cây cơ, trượt xuống theo ngón tay")]
    [SerializeField] RectTransform cue;
    [Tooltip("Kéo xuống bao nhiêu pixel UI thì đủ lực tối đa")]
    [SerializeField] float travel = 480f;
    [Tooltip("Thả tay khi lực chưa tới mức này thì coi như huỷ, 0..1")]
    [SerializeField] float cancelBelow = 0.05f;
    [Tooltip("Số % lực ở đầu thanh, chỉ hiện khi đã đủ lực để bắn")]
    [SerializeField] TextMeshProUGUI percentLabel;

    /// <summary>Lực đang kéo, 0..1.</summary>
    public float Value { get; private set; }

    public bool IsPulling { get; private set; }

    /// <summary>Thả tay khi đã đủ lực. Tham số là lực 0..1.</summary>
    public event Action<float> Released;

    RectTransform rect;
    float cueRestY;
    float startY;
    int pointerId;

    void Awake()
    {
        rect = (RectTransform)transform;
        if (cue != null) cueRestY = cue.anchoredPosition.y;
        ResetPull();
    }

    void OnDisable() => ResetPull();

    // Tạm dừng giữa lúc đang kéo: huỷ, không để lúc thả tay lại bắn.
    void Update()
    {
        if (IsPulling && Time.timeScale == 0f) ResetPull();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsPulling || Time.timeScale == 0f || !TryGetY(eventData, out startY)) return;
        pointerId = eventData.pointerId;
        IsPulling = true;
        SetValue(0f);
    }

    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsPulling || eventData.pointerId != pointerId || !TryGetY(eventData, out float y)) return;
        SetValue((startY - y) / travel);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!IsPulling || eventData.pointerId != pointerId) return;
        float power = Value;
        ResetPull();
        if (power >= cancelBelow) Released?.Invoke(power);
    }

    void ResetPull()
    {
        IsPulling = false;
        SetValue(0f);
    }

    void SetValue(float value)
    {
        Value = Mathf.Clamp01(value);
        if (cue != null) cue.anchoredPosition = new Vector2(cue.anchoredPosition.x, cueRestY - Value * travel);

        if (percentLabel == null) return;
        percentLabel.enabled = IsPulling && Value >= cancelBelow;
        percentLabel.text = Mathf.RoundToInt(Value * 100f) + "%";
    }

    bool TryGetY(PointerEventData eventData, out float y)
    {
        bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
        y = local.y;
        return ok;
    }
}
