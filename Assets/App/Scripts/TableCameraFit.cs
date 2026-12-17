using UnityEngine;

/// <summary>
/// Giữ trọn bàn trong khung hình ở mọi tỷ lệ màn hình ngang, từ tablet 4:3 đến điện thoại 21:9.
/// Có <see cref="controlColumn"/> thì bàn nằm gọn trong phần màn hình bên trái cột đó.
/// </summary>
/// <remarks>Không bật Physical Camera: cảm biến khác tỷ lệ màn hình làm góc nhìn lệch, bàn bị cắt hai bên.
/// Dịch bàn sang trái bằng ma trận chiếu, camera đứng yên nên góc nhìn và đường ngắm không đổi.
/// Chạy sau ShotCamera, vì phải dựng lại ma trận sau khi ShotCamera đổi near clip plane.</remarks>
[ExecuteAlways]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Camera))]
public class TableCameraFit : MonoBehaviour
{
    [Tooltip("Góc nhìn dọc khi màn hình đủ rộng (độ)")]
    [SerializeField] float verticalFov = 30f;

    [Tooltip("Góc nhìn ngang tối thiểu để thấy hết chiều dài bàn (độ)")]
    [SerializeField] float minHorizontalFov = 50f;

    [Tooltip("Cột điều khiển bên phải (Canvas kiểu Overlay). Để trống thì bàn nằm giữa màn hình")]
    [SerializeField] RectTransform controlColumn;

    /// <summary>1: chừa đủ chỗ cho cột điều khiển. 0: bàn nằm giữa màn hình.</summary>
    public float ControlColumnWeight { get; set; } = 1f;

    static readonly Vector3[] corners = new Vector3[4];

    Camera cam;

    void OnEnable() => cam = GetComponent<Camera>();

    void OnDisable()
    {
        if (cam != null) cam.ResetProjectionMatrix();
    }

    void LateUpdate() => Apply();

    public void Apply()
    {
        if (cam == null) cam = GetComponent<Camera>();

        float reserved = ReservedFraction();
        float fov = Mathf.Max(verticalFov, Camera.HorizontalToVerticalFieldOfView(minHorizontalFov, cam.aspect * (1f - reserved)));
        if (!Mathf.Approximately(cam.fieldOfView, fov)) cam.fieldOfView = fov;

        cam.ResetProjectionMatrix();
        float shift = reserved * Mathf.Clamp01(ControlColumnWeight);
        if (shift <= 0f) return;

        Matrix4x4 projection = cam.projectionMatrix;
        projection.m02 += shift; // tâm chiếu lùi sang trái đúng nửa bề rộng phần chừa
        cam.projectionMatrix = projection;
    }

    // Phần bề rộng màn hình tính từ mép trái cột điều khiển tới mép phải, 0..0,5.
    float ReservedFraction()
    {
        if (controlColumn == null) return 0f;
        Canvas canvas = controlColumn.GetComponentInParent<Canvas>(true);
        if (canvas == null) return 0f;

        float width = canvas.rootCanvas.pixelRect.width;
        if (width <= 0f) return 0f;
        controlColumn.GetWorldCorners(corners);
        return Mathf.Clamp(1f - corners[0].x / width, 0f, 0.5f);
    }
}
