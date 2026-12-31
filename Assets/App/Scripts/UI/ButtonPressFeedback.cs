using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Cảm giác ấn chung của mọi nút: chạm xuống thì nút thu nhỏ quanh tâm, lún xuống và bóng đổ ngắn lại; nhả tay thì bật về
/// có nảy nhẹ. Mặt nút tối đi do <see cref="Selectable.colors"/> của prefab (pressedColor 0,9). Rung nhẹ khi chạm;
/// tiếng bấm đã có <see cref="UiClickSound"/> lo cho mọi nút. Chạy theo thời gian thật nên vẫn chạy khi Tạm dừng.
/// </summary>
[DisallowMultipleComponent]
public class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] float pressedScale = 0.965f;
    [Tooltip("Lún xuống bao nhiêu đơn vị Canvas")]
    [SerializeField] float pressedShift = 3f;
    [Tooltip("Bóng đổ còn lại khi ấn hết")]
    [SerializeField, Range(0f, 1f)] float pressedShadow = 0.3f;
    [SerializeField] bool haptic = true;

    // Lò xo lúc nhả: hơi thiếu giảm chấn để nảy một nhịp nhỏ rồi dừng, khoảng 0,25 giây.
    const float Stiffness = 900f, Damping = 34f, PressSeconds = 0.06f;

    RectTransform rect;
    Selectable selectable;
    Shadow shadow;
    Vector2 shadowRest;
    bool down;
    float press, velocity;
    Vector2 offset, placed;

    void Awake()
    {
        rect = (RectTransform)transform;
        selectable = GetComponent<Selectable>();
        shadow = GetComponent<Shadow>();
        if (shadow != null) shadowRest = shadow.effectDistance;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (selectable != null && !selectable.IsInteractable()) return;
        down = true;
        velocity = 0f;
        if (haptic) Haptics.Tap();
    }

    public void OnPointerUp(PointerEventData e) => down = false;
    public void OnPointerExit(PointerEventData e) => down = false;

    void OnDisable()
    {
        down = false;
        if (press == 0f && velocity == 0f) return;
        press = velocity = 0f;
        Apply();
    }

    void LateUpdate()
    {
        if (!down && press == 0f && velocity == 0f) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (down) press = Mathf.MoveTowards(press, 1f, dt / PressSeconds);
        else
        {
            for (float left = dt; left > 0f; left -= 0.008f)
            {
                float step = Mathf.Min(left, 0.008f);
                velocity += (-Stiffness * press - Damping * velocity) * step;
                press += velocity * step;
            }
            if (Mathf.Abs(press) < 0.005f && Mathf.Abs(velocity) < 0.1f) press = velocity = 0f;
        }
        Apply();
    }

    void Apply()
    {
        float scale = Mathf.LerpUnclamped(1f, pressedScale, press);
        rect.localScale = new Vector3(scale, scale, 1f);

        // Chỗ khác vừa đặt lại vị trí (LayoutGroup, đổi bố cục) thì lấy chỗ mới làm gốc, không trừ phần lún cũ. Xét riêng
        // từng trục: nơi chỉ đổi x và giữ y (hàng thẻ Cây cơ) thì y vẫn còn phần lún, không trừ là nút tuột dần sau mỗi lần ấn.
        Vector2 now = rect.anchoredPosition;
        var home = new Vector2(now.x == placed.x ? now.x - offset.x : now.x, now.y == placed.y ? now.y - offset.y : now.y);
        Vector2 toCenter = Vector2.Scale(Vector2.one * 0.5f - rect.pivot, rect.rect.size);
        offset = press == 0f ? Vector2.zero : toCenter * (1f - scale) + Vector2.down * (pressedShift * press);
        placed = home + offset;
        rect.anchoredPosition = placed;
        placed = rect.anchoredPosition;

        if (shadow != null) shadow.effectDistance = shadowRest * Mathf.LerpUnclamped(1f, pressedShadow, press);
    }
}
