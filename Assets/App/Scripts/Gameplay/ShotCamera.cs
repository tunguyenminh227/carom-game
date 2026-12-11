using Carom.Shared;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Camera theo bi khi đang phát một cú đánh (thật hoặc xem lại): chuyển sang góc nhìn từ
/// trên xuống, theo tâm 3 bi, rồi tự trở lại đúng góc ngắm ban đầu khi phát xong.
/// Lúc nhìn từ trên xuống camera cao hơn trần và đèn bàn, nên cắt bỏ mọi thứ cao hơn
/// <see cref="topDownClipHeight"/> bằng mặt phẳng cắt nằm ngang (oblique near plane).
/// </summary>
public class ShotCamera : MonoBehaviour
{
    [Header("Tham chiếu cảnh")]
    [SerializeField] ShotPlayer shotPlayer;
    [SerializeField] Transform whiteBall;
    [SerializeField] Transform yellowBall;
    [SerializeField] Transform redBall;

    [Header("Theo bi (top-down)")]
    [Tooltip("Thêm bao nhiêu phần trăm ngoài rìa bàn khi canh camera, để không bị sát mép")]
    [SerializeField] float tableMargin = 0.1f;
    [Tooltip("Cao thêm bao nhiêu phần trăm so với mức vừa đủ, để còn khoảng dư lia máy theo bi")]
    [SerializeField] float panHeadroom = 0.4f;
    [Tooltip("Tốc độ chuyển sang theo bi, số càng lớn càng nhanh")]
    [SerializeField] float followLerpSpeed = 4f;
    [Tooltip("Tốc độ trả về góc ngắm ban đầu, số càng lớn càng nhanh")]
    [SerializeField] float returnLerpSpeed = 3f;

    [Header("Cắt trần và đèn khi nhìn từ trên xuống")]
    [Tooltip("Khi nhìn thẳng xuống, ẩn mọi thứ cao hơn độ cao này (m). Phải cao hơn mặt băng và bi (~0,82), thấp hơn đáy chụp đèn (1,76)")]
    [SerializeField] float topDownClipHeight = 1.2f;

    Vector3 aimPosition;
    Quaternion aimRotation;
    Camera cam;
    bool following;
    float aimDownDot;
    bool obliqueOn;

    void Awake()
    {
        // Góc ngắm ban đầu lấy đúng theo Transform đã đặt sẵn trong scene (xem CLAUDE.md).
        aimPosition = transform.position;
        aimRotation = transform.rotation;
        cam = GetComponent<Camera>();
        aimDownDot = Vector3.Dot(aimRotation * Vector3.forward, Vector3.down);
    }

    void OnEnable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted += HandleShotStarted;
            shotPlayer.OnShotEnded += HandleShotEnded;
        }
        RenderPipelineManager.beginCameraRendering += ApplyTopDownClip;
    }

    void OnDisable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted -= HandleShotStarted;
            shotPlayer.OnShotEnded -= HandleShotEnded;
        }
        RenderPipelineManager.beginCameraRendering -= ApplyTopDownClip;
        if (cam != null && obliqueOn) { cam.ResetProjectionMatrix(); obliqueOn = false; }
    }

    void HandleShotStarted(ShotResult _) => following = true;

    void HandleShotEnded() => following = false;

    void LateUpdate()
    {
        if (following) FollowBalls();
        else ReturnToAim();
    }

    void FollowBalls()
    {
        // Cao hơn mức vừa đủ một khoảng (panHeadroom) để có dư khung hình, rồi lia tâm theo
        // bi trong đúng khoảng dư đó — bàn luôn còn nguyên trong khung, không hở cạnh nào.
        float height = MinHeightForWholeTable() * (1f + panHeadroom);
        Vector2 maxOffset = MaxPanOffset(height);

        Vector3 ballsCenter = BallsCenter();
        float x = Mathf.Clamp(ballsCenter.x, -maxOffset.x, maxOffset.x);
        float z = Mathf.Clamp(ballsCenter.z, -maxOffset.y, maxOffset.y);

        Vector3 targetPosition = new Vector3(x, ballsCenter.y + height, z);
        // Nhìn thẳng xuống (-Y); upwards lấy +Z thế giới để trục z của bàn hiện thành "lên"
        // trên màn hình, khớp quy ước góc trong CLAUDE.md (0° = +x, tăng về +z).
        Quaternion targetRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);

        float f = 1f - Mathf.Exp(-followLerpSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, f);
    }

    // Độ cao tối thiểu để cả chiều dài lẫn chiều rộng bàn (TableSpec, cộng biên tableMargin)
    // lọt vừa khung hình, tính theo FOV dọc và tỉ lệ khung hình thật của camera — đúng với
    // mọi màn hình, không phải một con số cứng chỉ đúng trên 1 tỉ lệ.
    float MinHeightForWholeTable()
    {
        float halfVerticalExtent = (float)(TableSpec.Width / 2) * (1f + tableMargin);
        float halfHorizontalExtent = (float)(TableSpec.Length / 2) * (1f + tableMargin);

        float verticalFovRad = VerticalFovRad();
        float heightForVertical = halfVerticalExtent / Mathf.Tan(verticalFovRad / 2f);

        float horizontalFovRad = HorizontalFovRad(verticalFovRad);
        float heightForHorizontal = halfHorizontalExtent / Mathf.Tan(horizontalFovRad / 2f);

        return Mathf.Max(heightForVertical, heightForHorizontal);
    }

    // Ở độ cao "height" (đã cao hơn mức tối thiểu), khung hình nhìn thấy rộng hơn bàn một
    // khoảng dư — đó là khoảng tối đa được phép lia tâm camera ra khỏi giữa bàn mà vẫn còn
    // thấy trọn 4 cạnh. x = dọc chiều dài bàn, y (của Vector2) = dọc chiều rộng bàn.
    Vector2 MaxPanOffset(float height)
    {
        float verticalFovRad = VerticalFovRad();
        float horizontalFovRad = HorizontalFovRad(verticalFovRad);

        float visibleHalfZ = height * Mathf.Tan(verticalFovRad / 2f);
        float visibleHalfX = height * Mathf.Tan(horizontalFovRad / 2f);

        float tableHalfZ = (float)(TableSpec.Width / 2) * (1f + tableMargin);
        float tableHalfX = (float)(TableSpec.Length / 2) * (1f + tableMargin);

        return new Vector2(Mathf.Max(0f, visibleHalfX - tableHalfX), Mathf.Max(0f, visibleHalfZ - tableHalfZ));
    }

    float VerticalFovRad() => (cam != null ? cam.fieldOfView : 60f) * Mathf.Deg2Rad;

    float HorizontalFovRad(float verticalFovRad)
    {
        float aspect = cam != null ? cam.aspect : 16f / 9f;
        return 2f * Mathf.Atan(Mathf.Tan(verticalFovRad / 2f) * aspect);
    }

    void ReturnToAim()
    {
        float f = 1f - Mathf.Exp(-returnLerpSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, aimPosition, f);
        transform.rotation = Quaternion.Slerp(transform.rotation, aimRotation, f);
    }

    // Chạy ngay trước khi camera vẽ, sau mọi LateUpdate (kể cả TableCameraFit đổi FOV), nên
    // ma trận chiếu luôn khớp FOV hiện tại. k = 0 ở góc ngắm ban đầu (không cắt gì, giữ đèn
    // trong khung), k = 1 khi nhìn thẳng xuống (cắt ở topDownClipHeight). Ở giữa, mặt cắt hạ
    // dần từ độ cao camera xuống, nên trần và đèn không bật/tắt đột ngột khi camera chuyển.
    void ApplyTopDownClip(ScriptableRenderContext _, Camera renderingCamera)
    {
        if (renderingCamera != cam) return;

        float downDot = Vector3.Dot(transform.forward, Vector3.down);
        float k = Mathf.InverseLerp(aimDownDot, 1f, downDot);
        if (k <= 0.001f)
        {
            if (obliqueOn) { cam.ResetProjectionMatrix(); obliqueOn = false; }
            return;
        }

        float clipY = Mathf.Lerp(transform.position.y, topDownClipHeight, k);
        cam.ResetProjectionMatrix();
        // Mặt phẳng y = clipY, pháp tuyến hướng xuống: giữ phần bên dưới, bỏ phần bên trên.
        Matrix4x4 worldToCam = cam.worldToCameraMatrix;
        Vector3 planePoint = worldToCam.MultiplyPoint(new Vector3(0f, clipY, 0f));
        Vector3 planeNormal = worldToCam.MultiplyVector(Vector3.down).normalized;
        var clipPlane = new Vector4(planeNormal.x, planeNormal.y, planeNormal.z, -Vector3.Dot(planePoint, planeNormal));
        cam.projectionMatrix = cam.CalculateObliqueMatrix(clipPlane);
        obliqueOn = true;
    }

    Vector3 BallsCenter()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;
        if (whiteBall != null) { sum += whiteBall.position; count++; }
        if (yellowBall != null) { sum += yellowBall.position; count++; }
        if (redBall != null) { sum += redBall.position; count++; }
        return count > 0 ? sum / count : transform.position;
    }
}
