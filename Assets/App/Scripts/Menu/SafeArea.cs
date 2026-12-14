using UnityEngine;

/// <summary>
/// Co RectTransform này vào trong <see cref="Screen.safeArea"/> (tai thỏ, góc bo), đồng thời
/// chừa thêm lề tối thiểu theo docs/menu-ui.md ("Khung chung") khi máy không báo safe area.
/// Gắn trên panel chứa toàn bộ nút của mỗi màn, phủ kín Canvas phía dưới nó.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    [Tooltip("Lề tối thiểu, tính theo pixel ở độ phân giải tham chiếu của Canvas Scaler")]
    [SerializeField] float minLeft = 120f;
    [SerializeField] float minRight = 120f;
    [SerializeField] float minTop = 24f;
    [SerializeField] float minBottom = 50f;
    [SerializeField] Vector2 referenceResolution = new Vector2(2400f, 1080f);

    RectTransform rect;
    Rect lastSafeArea;
    Vector2Int lastScreenSize;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        Apply();
    }

    void Update()
    {
        var screenSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.safeArea != lastSafeArea || screenSize != lastScreenSize) Apply();
    }

    void Apply()
    {
        lastSafeArea = Screen.safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        // CanvasScaler Match = 1 (theo chiều cao): quy đổi lề tối thiểu từ độ phân giải tham
        // chiếu sang pixel máy thật qua tỉ lệ chiều cao.
        float scale = Screen.height / referenceResolution.y;
        float left = minLeft * scale;
        float right = minRight * scale;
        float top = minTop * scale;
        float bottom = minBottom * scale;

        Rect safe = lastSafeArea;
        float x0 = Mathf.Max(safe.xMin, left);
        float x1 = Mathf.Min(safe.xMax, Screen.width - right);
        float y0 = Mathf.Max(safe.yMin, bottom);
        float y1 = Mathf.Min(safe.yMax, Screen.height - top);

        rect.anchorMin = new Vector2(x0 / Screen.width, y0 / Screen.height);
        rect.anchorMax = new Vector2(x1 / Screen.width, y1 / Screen.height);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
