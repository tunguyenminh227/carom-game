using UnityEngine;

/// <summary>Giữ trọn bàn trong khung hình ở mọi tỷ lệ màn hình ngang, từ tablet 4:3 đến điện thoại 21:9.</summary>
/// <remarks>Không bật Physical Camera: cảm biến khác tỷ lệ màn hình làm góc nhìn lệch, bàn bị cắt hai bên.</remarks>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class TableCameraFit : MonoBehaviour
{
    [Tooltip("Góc nhìn dọc khi màn hình đủ rộng (độ)")]
    [SerializeField] float verticalFov = 30f;

    [Tooltip("Góc nhìn ngang tối thiểu để thấy hết chiều dài bàn (độ)")]
    [SerializeField] float minHorizontalFov = 50f;

    Camera cam;

    void OnEnable() => cam = GetComponent<Camera>();

    void LateUpdate() => Apply();

    public void Apply()
    {
        if (cam == null) cam = GetComponent<Camera>();
        var fov = Mathf.Max(verticalFov, Camera.HorizontalToVerticalFieldOfView(minHorizontalFov, cam.aspect));
        if (!Mathf.Approximately(cam.fieldOfView, fov)) cam.fieldOfView = fov;
    }
}
