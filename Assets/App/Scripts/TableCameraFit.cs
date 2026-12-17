using UnityEngine;

/// <summary>
/// Giữ trọn bàn trong khung hình ở mọi tỷ lệ màn hình ngang, từ tablet 4:3 đến điện thoại 21:9.
/// Có <see cref="controlColumn"/> thì chừa hai bên bằng nhau, mỗi bên rộng bằng phần cột đó chiếm,
/// nên bàn vừa nằm giữa màn hình vừa không bị cột che.
/// </summary>
/// <remarks>Không bật Physical Camera: cảm biến khác tỷ lệ màn hình làm góc nhìn lệch, bàn bị cắt hai bên.</remarks>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class TableCameraFit : MonoBehaviour
{
    [Tooltip("Góc nhìn dọc khi màn hình đủ rộng (độ)")]
    [SerializeField] float verticalFov = 30f;

    [Tooltip("Góc nhìn ngang tối thiểu để thấy hết chiều dài bàn (độ), tính trong phần màn hình giữa hai bên chừa")]
    [SerializeField] float minHorizontalFov = 50f;

    [Tooltip("Phần nhìn thấy của cột điều khiển bên phải: thanh lực (Canvas kiểu Overlay). Để trống thì không chừa hai bên")]
    [SerializeField] RectTransform controlColumn;

    static readonly Vector3[] corners = new Vector3[4];

    Camera cam;

    void OnEnable() => cam = GetComponent<Camera>();

    void LateUpdate() => Apply();

    public void Apply()
    {
        if (cam == null) cam = GetComponent<Camera>();

        float usable = 1f - 2f * ReservedFraction();
        float fov = Mathf.Max(verticalFov, Camera.HorizontalToVerticalFieldOfView(minHorizontalFov, cam.aspect * usable));
        if (!Mathf.Approximately(cam.fieldOfView, fov)) cam.fieldOfView = fov;
    }

    // Phần bề rộng màn hình tính từ mép trái cột điều khiển tới mép phải, 0..0,25.
    float ReservedFraction()
    {
        if (controlColumn == null) return 0f;
        Canvas canvas = controlColumn.GetComponentInParent<Canvas>(true);
        if (canvas == null) return 0f;

        float width = canvas.rootCanvas.pixelRect.width;
        if (width <= 0f) return 0f;
        controlColumn.GetWorldCorners(corners);
        return Mathf.Clamp(1f - corners[0].x / width, 0f, 0.25f);
    }
}
