using System;
using System.Collections.Generic;
using Carom.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Điều khiển chạm cho một cú đánh: kéo trên bàn để ngắm hướng, kéo chấm trên
/// <see cref="ContactPointPicker"/> để chọn điểm chạm (xoáy), kéo <see cref="PowerPullBar"/>
/// xuống để lấy lực rồi thả tay là bắn: dựng <see cref="Shot"/> và đưa cho <see cref="ShotPlayer"/>.
/// </summary>
public class AimController : MonoBehaviour
{
    [Header("Tham chiếu cảnh")]
    [SerializeField] Camera gameCamera;
    [SerializeField] Transform cueBallTransform;
    [SerializeField] BallId cueBallId = BallId.White;
    [SerializeField] ShotPlayer shotPlayer;

    [Header("Cơ (xem Quy tắc model 3D trong CLAUDE.md)")]
    [SerializeField] Transform cueVisual;
    [Tooltip("Khoảng cách từ đầu cơ tới tâm bi lúc lực = 0, mét")]
    [SerializeField] float cueRestDistance = 0.15f;
    [Tooltip("Lùi thêm bao nhiêu mét khi kéo lực tối đa, mét")]
    [SerializeField] float cuePullBackRange = 0.25f;
    [Tooltip("Mặt trên thành bàn cao hơn mặt vải bao nhiêu mét, cơ chếch lên vừa đủ để qua")]
    [SerializeField] float railTopHeight = 0.042f;
    [Tooltip("Khe hở tối thiểu giữa thân cơ và thành bàn, mét")]
    [SerializeField] float railClearance = 0.004f;
    [Tooltip("Cơ chếch tối đa bao nhiêu độ. Bi sát băng mà vẫn vướng thì nâng mũi cơ lên")]
    [SerializeField] float maxCuePitch = 20f;

    // Cơ dài 1.40, đầu Ø 0.0118, cán Ø 0.029 (CLAUDE.md).
    const float CueLength = 1.4f, CueTipRadius = 0.0059f, CueButtRadius = 0.0145f;

    [Header("Lực đánh")]
    [SerializeField] PowerPullBar powerBar;
    [Tooltip("m/s, tối thiểu > 0 vì Shot.IsValid() đòi speed > 0")]
    [SerializeField] float minSpeed = 0.5f;

    [Header("Điểm chạm (xoáy)")]
    [SerializeField] ContactPointPicker contactPicker;

    [Header("Đường ngắm (tuỳ chọn)")]
    [Tooltip("Vạch thẳng từ bi cái tới bi hoặc băng chạm đầu tiên, không đoán đường đi sau đó")]
    [SerializeField] LineRenderer aimLine;
    [Tooltip("Ba bi trên bàn xếp theo BallId, để vạch dừng đúng chỗ bi cái chạm bi")]
    [SerializeField] Transform[] balls;
    [Tooltip("Khung xem hai bi chạm nhau dày hay mỏng")]
    [SerializeField] ContactPreview contactPreview;

    double aimAngle;

    // Màn kết quả của task 21 đang hiện: không ngắm, ẩn cơ và vạch ngắm.
    bool suspended;

    bool pointerWasPressed;
    bool suppressAimThisPress;

    static readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    void OnEnable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted += HandleShotStarted;
            shotPlayer.OnShotEnded += HandleShotEnded;
        }
        if (powerBar != null) powerBar.Released += Fire;
    }

    void OnDisable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted -= HandleShotStarted;
            shotPlayer.OnShotEnded -= HandleShotEnded;
        }
        if (powerBar != null) powerBar.Released -= Fire;
    }

    // OnShotStarted bắn cho cả cú đánh thật lẫn xem lại (ReplayLastShot): ẩn cơ trong cả hai
    // trường hợp, tránh cơ đè lên hình lúc xem lại.
    void HandleShotStarted(ShotResult _)
    {
        if (cueVisual != null) cueVisual.gameObject.SetActive(false);
        if (aimLine != null) aimLine.enabled = false;
    }

    void HandleShotEnded()
    {
        if (suspended) return;
        if (cueVisual != null) cueVisual.gameObject.SetActive(true);
        if (aimLine != null) aimLine.enabled = true;
    }

    void Update()
    {
        if (suspended || (shotPlayer != null && shotPlayer.IsPlaying)) return;

        UpdateAimFromPointer();
        UpdateCueVisual();
        UpdateAimLine();
    }

    void UpdateAimFromPointer()
    {
        var pointer = Pointer.current;
        if (pointer == null || gameCamera == null || cueBallTransform == null) return;

        if (!pointer.press.isPressed)
        {
            pointerWasPressed = false;
            suppressAimThisPress = false;
            return;
        }

        Vector2 screenPos = pointer.position.ReadValue();

        // Đang kéo UI (thanh lực, điểm chạm) thì không ngắm, tránh giật hướng.
        // EventSystem.IsPointerOverGameObject() không đáng tin với InputSystemUIInputModule
        // (quy ước pointerId/deviceId không khớp), nên tự raycast UI tại đúng toạ độ con trỏ.
        // Một khi lần nhấn này đã chạm UI dù chỉ 1 khung hình, cả lần nhấn (tới khi thả tay)
        // không tính là ngắm nữa: tránh trường hợp kéo liên tục từ bàn sang thanh lực, đi ngang
        // qua vùng bàn trống giữa đường rồi ghi đè mất hướng ngắm thật.
        if (!pointerWasPressed)
        {
            pointerWasPressed = true;
            suppressAimThisPress = IsPointerOverUI(screenPos);
        }
        else if (!suppressAimThisPress && IsPointerOverUI(screenPos))
        {
            suppressAimThisPress = true;
        }

        if (suppressAimThisPress) return;

        Ray ray = gameCamera.ScreenPointToRay(screenPos);
        var tablePlane = new Plane(Vector3.up, cueBallTransform.position);
        if (!tablePlane.Raycast(ray, out float distance)) return;

        Vector3 hit = ray.GetPoint(distance);

        // Điểm chạm ngoài rìa bàn: chắc chắn không phải đang ngắm (ví dụ đang kéo tay từ
        // bàn sang cột điều khiển, đi ngang qua vùng trống). Bỏ qua, giữ nguyên hướng
        // ngắm gần nhất còn hợp lệ.
        if (Math.Abs(hit.x) > TableSpec.Length / 2 || Math.Abs(hit.z) > TableSpec.Width / 2) return;

        Vector3 toTarget = hit - cueBallTransform.position;
        toTarget.y = 0;
        if (toTarget.sqrMagnitude < 0.0001f) return;

        // Chạm/kéo về phía nào trên bàn, bi bắn về phía đó (cơ tự nằm phía đối diện).
        aimAngle = Angles.Normalize(Math.Atan2(toTarget.z, toTarget.x));
    }

    static bool IsPointerOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;

        var pointerData = new PointerEventData(EventSystem.current) { position = screenPos };
        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, uiRaycastResults);
        return uiRaycastResults.Count > 0;
    }

    Vector3 AimDirection() => new Vector3((float)Math.Cos(aimAngle), 0, (float)Math.Sin(aimAngle));

    /// <summary>Đặt cơ chỉ vào đúng điểm chạm đang chọn trên mặt bi, đuôi cơ chếch lên vừa đủ
    /// để qua thành bàn. Chỉ là hình: cú đánh vẫn tính với elevation = 0.</summary>
    void UpdateCueVisual()
    {
        if (cueVisual == null || cueBallTransform == null) return;

        Vector3 direction = AimDirection();
        float restDistance = cueRestDistance + cuePullBackRange * (powerBar != null ? powerBar.Value : 0f);

        // Cùng quy ước với Fire và CueStrike: x dương là bên phải hướng bắn, y dương là phía trên.
        Vector2 offset = contactPicker != null ? contactPicker.Offset : Vector2.zero;
        float spinRadius = (float)(TableSpec.MaxSpinOffset * TableSpec.BallRadius);
        Vector3 center = cueBallTransform.position;
        Vector3 right = Vector3.Cross(Vector3.up, direction);
        Vector3 contact = center + (right * offset.x + Vector3.up * offset.y) * spinRadius;

        // Trục cơ phải cao tới đâu tại mép băng phía sau bi thì thân cơ mới không chạm thành bàn.
        float toRail = Mathf.Max(DistanceToRail(contact, -direction), 0.001f);
        float cueRadius = Mathf.Lerp(CueTipRadius, CueButtRadius, (toRail - restDistance) / CueLength);
        float axisHeight = center.y - (float)TableSpec.BallRadius + railTopHeight + railClearance + cueRadius;
        float maxRise = toRail * Mathf.Tan(maxCuePitch * Mathf.Deg2Rad);
        contact.y = Mathf.Max(contact.y, axisHeight - maxRise);
        float pitch = Mathf.Atan2(Mathf.Max(0f, axisHeight - contact.y), toRail);

        // Gốc prefab là đầu cơ, +Z cùng chiều hướng bắn nên thân cơ kéo dài ra sau.
        Vector3 forward = direction * Mathf.Cos(pitch) + Vector3.down * Mathf.Sin(pitch);
        cueVisual.rotation = Quaternion.LookRotation(forward, Vector3.up);
        cueVisual.position = contact - forward * restDistance;
    }

    /// <summary>Đi thẳng từ một điểm trên bàn bao xa thì tới mép băng.</summary>
    static float DistanceToRail(Vector3 from, Vector3 direction)
    {
        float distance = float.MaxValue;
        if (Mathf.Abs(direction.x) > 1e-5f)
            distance = Mathf.Min(distance, ((float)TableSpec.Length / 2f * Mathf.Sign(direction.x) - from.x) / direction.x);
        if (Mathf.Abs(direction.z) > 1e-5f)
            distance = Mathf.Min(distance, ((float)TableSpec.Width / 2f * Mathf.Sign(direction.z) - from.z) / direction.z);
        return distance;
    }

    void UpdateAimLine()
    {
        if (cueBallTransform == null) return;

        Vector3 from = cueBallTransform.position;
        Vector3 direction = AimDirection();
        float length = DistanceToFirstContact(from, direction, out int hitBall, out float side);

        if (contactPreview != null)
        {
            if (hitBall >= 0) contactPreview.Show(cueBallId, (BallId)hitBall, side);
            else contactPreview.Hide();
        }

        if (aimLine == null) return;
        // Bắt đầu từ mép bi để vạch không vẽ đè lên bi cái.
        float start = Mathf.Min((float)TableSpec.BallRadius * 1.3f, length);
        aimLine.SetPosition(0, from + direction * start);
        aimLine.SetPosition(1, from + direction * length);
    }

    /// <summary>Tâm bi cái đi được bao xa theo hướng thẳng thì chạm bi khác hoặc băng.</summary>
    /// <param name="hitBall">Vị trí trong <see cref="balls"/> của bi chạm đầu tiên, -1 nếu là băng.</param>
    /// <param name="side">Tâm bi đó lệch sang phải hướng ngắm bao nhiêu đường kính bi (trái là âm).</param>
    float DistanceToFirstContact(Vector3 from, Vector3 direction, out int hitBall, out float side)
    {
        hitBall = -1;
        side = 0f;
        float distance = float.MaxValue;
        if (Mathf.Abs(direction.x) > 1e-5f)
            distance = Mathf.Min(distance, ((float)TableSpec.MaxBallX * Mathf.Sign(direction.x) - from.x) / direction.x);
        if (Mathf.Abs(direction.z) > 1e-5f)
            distance = Mathf.Min(distance, ((float)TableSpec.MaxBallZ * Mathf.Sign(direction.z) - from.z) / direction.z);

        if (balls != null)
        {
            float contact = 2f * (float)TableSpec.BallRadius;
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            for (int i = 0; i < balls.Length; i++)
            {
                Transform ball = balls[i];
                if (ball == null || ball == cueBallTransform) continue;
                Vector3 to = ball.position - from;
                to.y = 0;
                float along = Vector3.Dot(to, direction);
                float offSqr = to.sqrMagnitude - along * along;
                if (along <= 0 || offSqr >= contact * contact) continue;
                float toContact = along - Mathf.Sqrt(contact * contact - offSqr);
                if (toContact >= distance) continue;
                distance = toContact;
                hitBall = i;
                side = Vector3.Dot(to, right) / contact;
            }
        }
        return Mathf.Max(0f, distance);
    }

    /// <summary>Lực kéo 0..1 đổi ra tốc độ bi cái, m/s.</summary>
    double Speed(float power) => minSpeed + (TableSpec.MaxSpeed - minSpeed) * Mathf.Clamp01(power);

    /// <summary>Đổi bi cái đang ngắm, dùng khi vào thế bi mới (màn Chọn thế, task 50). Gọi
    /// trước khi người chơi bắt đầu ngắm, không đổi trong lúc đang kéo tay.</summary>
    public void SetCueBall(Transform ballTransform, BallId id)
    {
        cueBallTransform = ballTransform;
        cueBallId = id;
    }

    /// <summary>Gốc prefab cây cơ đang điều khiển. Màn Cây cơ (task 61) đổi cây bằng cách thay cả
    /// gốc prefab (<see cref="CueSkinSwapper"/>); cách đặt cơ và mũi cơ giữ nguyên.</summary>
    public Transform CueVisual
    {
        get => cueVisual;
        set
        {
            cueVisual = value;
            if (cueVisual != null && !suspended && (shotPlayer == null || !shotPlayer.IsPlaying)) UpdateCueVisual();
        }
    }

    /// <summary>Lực kéo 0..1 ứng với tốc độ bi cái (m/s), ngược với <see cref="Speed"/>.</summary>
    public float PowerForSpeed(double speed) =>
        Mathf.Clamp01((float)((speed - minSpeed) / (TableSpec.MaxSpeed - minSpeed)));

    /// <summary>
    /// Tạm ngưng ngắm khi màn kết quả (task 21) đang hiện: ẩn cơ, vạch ngắm, bỏ qua chạm lên bàn.
    /// Không đổi cách ngắm.
    /// </summary>
    public void SetSuspended(bool value)
    {
        suspended = value;
        bool showAim = !value && (shotPlayer == null || !shotPlayer.IsPlaying);
        if (cueVisual != null) cueVisual.gameObject.SetActive(showAim);
        if (aimLine != null) aimLine.enabled = showAim;
        if (value && contactPreview != null) contactPreview.Hide();
        if (value && contactPicker != null) contactPicker.ResetOffset();
    }

    /// <summary>Đặt sẵn hướng ngắm và điểm chạm, dùng cho gợi ý (task 21). Người chơi vẫn chỉnh
    /// lại được như thường.</summary>
    public void SetAim(double angle, Vector2 contactOffset)
    {
        aimAngle = Angles.Normalize(angle);
        if (contactPicker != null) contactPicker.SetOffset(contactOffset);
    }

    /// <summary>Thả thanh lực là bắn (không có nút Bắn riêng).</summary>
    void Fire(float power)
    {
        if (shotPlayer == null || shotPlayer.IsPlaying) return;

        Vector2 contact = contactPicker != null ? contactPicker.Offset : Vector2.zero;
        var shot = new Shot
        {
            cueBall = cueBallId,
            angle = aimAngle,
            speed = Speed(power),
            sideSpin = contact.x * TableSpec.MaxSpinOffset,
            topSpin = contact.y * TableSpec.MaxSpinOffset,
            elevation = 0
        };

        if (!shot.IsValid())
        {
            Debug.LogWarning("Cú đánh ngoài giới hạn hợp lệ, bỏ qua.");
            return;
        }

        // Không cần tự ẩn cơ ở đây: HandleShotStarted (đăng ký OnShotStarted) đã lo việc đó.
        shotPlayer.Shoot(shot);
        if (contactPicker != null) contactPicker.ResetOffset();
    }
}
