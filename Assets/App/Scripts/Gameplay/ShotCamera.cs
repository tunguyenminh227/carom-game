using Carom.Shared;
using UnityEngine;

/// <summary>
/// Camera trong trận có hai góc: góc ngắm (Transform đặt sẵn trong scene) và góc cao nhìn thẳng
/// xuống giữa bàn. Bắn (thật hoặc xem lại) thì chuyển lên góc cao và đứng yên ở đó, không chạy
/// theo bi; phát xong thì chuyển về góc ngắm.
/// Đèn treo trên bàn (<see cref="hiddenRenderers"/>) không được vẽ trong suốt trận.
/// </summary>
public class ShotCamera : MonoBehaviour
{
    [Header("Tham chiếu cảnh")]
    [SerializeField] ShotPlayer shotPlayer;
    [Tooltip("Không vẽ trong trận vì che khung hình (đèn treo trên bàn). Chỉ tắt lúc chạy, nên bake ánh sáng và nền Menu vẫn có đèn")]
    [SerializeField] Renderer[] hiddenRenderers;

    [Header("Góc cao")]
    [Tooltip("Bàn (tính cả thành gỗ) chiếm tối đa bao nhiêu phần chiều cao màn hình. 0,69 là vừa dưới hàng nút trên cùng")]
    [SerializeField, Range(0.3f, 1f)] float topDownMaxHeight = 0.69f;
    [Tooltip("Bàn (tính cả thành gỗ) chiếm tối đa bao nhiêu phần bề rộng màn hình.")]
    [SerializeField, Range(0.3f, 1f)] float topDownMaxWidth = 0.8f;

    [Header("Chuyển góc")]
    [Tooltip("Thời gian từ góc ngắm lên góc cao (giây)")]
    [SerializeField, Min(0.05f)] float toTopDuration = 1f;
    [Tooltip("Thời gian từ góc cao về góc ngắm (giây)")]
    [SerializeField, Min(0.05f)] float toAimDuration = 0.9f;

    [Header("Cắt trần nhà")]
    [Tooltip("Khi camera lên cao hơn độ cao này (m) thì cắt bỏ mọi thứ phía trên nó. Phải thấp hơn đèn gắn trần (3,19)")]
    [SerializeField] float ceilingClipHeight = 3.15f;

    // Nửa kích thước ngoài của thành gỗ và độ cao mặt trên của nó (m), đo từ model CaromTable.
    const float RailHalfLength = 1.54f, RailHalfWidth = 0.83f, RailTopHeight = 0.80f;
    static readonly Vector3 TableCenter = new Vector3(0f, RailTopHeight, 0f);

    // Một khung hình bị khựng (máy tính cú đánh đúng lúc bắn) không được làm camera nhảy một đoạn dài.
    const float MaxStep = 0.05f;

    Vector3 aimPosition;
    Quaternion aimRotation;
    Camera cam;
    TableCameraFit fit;
    float defaultNearClip;

    // Tiến trình chuyển góc: 0 là góc ngắm, 1 là góc cao. Mỗi đoạn là một đường cong bậc ba từ
    // (startBlend, startVelocity) tới (targetBlend, 0). Bắt đầu từ lúc đứng yên thì đó đúng là
    // smoothstep; đổi chiều giữa chừng thì camera hãm dần rồi quay lại, không giật.
    float blend, velocity;
    float startBlend, startVelocity, targetBlend;
    float elapsed, duration;

    void Awake()
    {
        aimPosition = transform.position;
        aimRotation = transform.rotation;
        cam = GetComponent<Camera>();
        fit = GetComponent<TableCameraFit>();
        defaultNearClip = cam.nearClipPlane;
    }

    void OnEnable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted += HandleShotStarted;
            shotPlayer.OnShotEnded += HandleShotEnded;
        }
        SetHidden(true);
    }

    void OnDisable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted -= HandleShotStarted;
            shotPlayer.OnShotEnded -= HandleShotEnded;
        }
        SetHidden(false);
        cam.nearClipPlane = defaultNearClip;
    }

    void SetHidden(bool hidden)
    {
        if (hiddenRenderers == null) return;
        foreach (Renderer r in hiddenRenderers)
            if (r != null) r.forceRenderingOff = hidden;
    }

    void HandleShotStarted(ShotResult _) => MoveTo(1f, toTopDuration);

    void HandleShotEnded() => MoveTo(0f, toAimDuration);

    void MoveTo(float target, float seconds)
    {
        if (Mathf.Approximately(target, targetBlend)) return;
        startBlend = blend;
        startVelocity = velocity;
        targetBlend = target;
        elapsed = 0f;
        duration = seconds;
    }

    void LateUpdate()
    {
        Advance(Mathf.Min(Time.deltaTime, MaxStep));

        // Góc cao tính lại mỗi khung hình theo FOV và tỷ lệ màn hình lúc đó, nên đổi cỡ màn vẫn đúng.
        if (fit != null) fit.Apply();
        // Nhìn thẳng xuống, +Z thế giới là "lên" trên màn hình (góc 0° = +x, tăng về +z).
        Quaternion topRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        // Đi theo cung tròn quanh tâm bàn. Đi thẳng thì giữa đường camera sát bàn hơn cả hai đầu,
        // bàn phình ra chạm cột điều khiển vừa hiện lại.
        transform.SetPositionAndRotation(
            TableCenter + Vector3.Slerp(aimPosition - TableCenter, Vector3.up * TopDownDistance(), blend),
            Quaternion.Slerp(aimRotation, topRotation, blend));
        ClipCeiling();
    }

    void Advance(float deltaTime)
    {
        if (elapsed >= duration) return;

        elapsed += deltaTime;
        float s = elapsed / duration;
        if (s >= 1f)
        {
            blend = targetBlend;
            velocity = 0f;
            return;
        }

        float pull = s * s * (3f - 2f * s);
        float carry = s * (1f - s) * (1f - s) * duration;
        blend = Mathf.Clamp01(Mathf.Lerp(startBlend, targetBlend, pull) + startVelocity * carry);
        velocity = (targetBlend - startBlend) * 6f * s * (1f - s) / duration
            + startVelocity * (1f - s) * (1f - 3f * s);
    }

    // Khoảng cách từ camera góc cao tới mặt bàn, vừa đủ để cả bàn lọt trong phần màn hình cho phép.
    float TopDownDistance()
    {
        float tanVertical = TanHalfFov();
        return Mathf.Max(
            RailHalfWidth / (tanVertical * topDownMaxHeight),
            RailHalfLength / (tanVertical * cam.aspect * topDownMaxWidth));
    }

    float TanHalfFov() => Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

    // Góc cao nằm trên trần nhà. Đẩy near clip plane ra vừa đủ để mọi tia nhìn, kể cả mép trên
    // khung hình, đã xuống dưới ceilingClipHeight. Camera còn dưới mức đó thì near giữ nguyên, nên
    // near đổi liên tục. Dùng ma trận chiếu thường, không dùng oblique: SSAO và bóng đổ tính sai
    // với ma trận xiên, ảnh nhảy sáng tối khi bật/tắt.
    void ClipCeiling()
    {
        float above = transform.position.y - ceilingClipHeight;
        float topRayDrop = -transform.forward.y - transform.up.y * TanHalfFov();
        cam.nearClipPlane = above > 0f && topRayDrop > 0f
            ? Mathf.Max(defaultNearClip, above / topRayDrop)
            : defaultNearClip;
    }
}
