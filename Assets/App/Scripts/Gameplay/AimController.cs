using System;
using System.Collections.Generic;
using Carom.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Điều khiển chạm cho một cú đánh: kéo quanh bi cái để ngắm hướng (góc cao thì bắt đầu ở
/// đâu cũng được, góc nghiêng thì phải chạm cây cơ hoặc vạch ngắm, chỗ khác là xoay camera, xem
/// <see cref="ShotCamera"/>), kéo chấm trên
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

    // Chạm cách cây cơ hay vạch ngắm trong khoảng này thì tính là cầm cơ, theo phần cạnh ngắn màn hình (khoảng 5 mm).
    const float CueGrabDistance = 0.075f;
    // Ngón tay gần tâm bi hơn mức này (m) thì hướng nhảy loạn, nên tạm giữ hướng cũ.
    const float MinGrabRadius = 0.05f;
    // Hai ngón đặt xuống không cùng lúc: ngón đầu lỡ xoay cơ trong lúc này thì trả lại hướng cũ.
    const float PinchGraceSeconds = 0.3f;

    // Bật xoay chậm thì cơ chỉ xoay một phần này của góc ngón tay đi.
    const double SlowAimRatio = 1.0 / 5.0;

    bool pointerWasPressed, grabAnchored;
    double aimAtPress, lastFinger;
    float pressTime;

    /// <summary>Ngón tay đang ngắm (cầm cơ, vạch ngắm, hay bất kỳ đâu ở góc cao), nên camera không xoay theo ngón đó.</summary>
    public bool HoldingCue { get; private set; }

    /// <summary>Xoay cơ chậm để chỉnh tinh (<see cref="SlowAimButton"/>). Giữ qua các cú, vào trận mới thì tắt.</summary>
    public bool SlowAim { get; set; }

    static readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    ShotCamera shotCamera;

    void Awake()
    {
        if (gameCamera != null) shotCamera = gameCamera.GetComponent<ShotCamera>();
    }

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
        if (suspended || (shotPlayer != null && shotPlayer.IsPlaying))
        {
            // Đang giữ tay lúc tới lượt ngắm lại thì phải chạm lại mới cầm cơ.
            HoldingCue = false;
            pointerWasPressed = Pointer.current != null && Pointer.current.press.isPressed;
            return;
        }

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
            pointerWasPressed = HoldingCue = false;
            return;
        }

        Vector2 screenPos = pointer.position.ReadValue();

        // Chạm bắt đầu từ UI (thanh lực, điểm chạm) thì cả lần nhấn không ngắm, tránh giật hướng.
        // Cầm cơ rồi lướt qua UI hay ra ngoài bàn thì vẫn ngắm tiếp.
        // EventSystem.IsPointerOverGameObject() không đáng tin với InputSystemUIInputModule
        // (quy ước pointerId/deviceId không khớp), nên tự raycast UI tại đúng toạ độ con trỏ.
        if (!pointerWasPressed)
        {
            pointerWasPressed = true;
            HoldingCue = !IsPointerOverUI(screenPos) && CanGrab(screenPos);
            grabAnchored = false;
            aimAtPress = aimAngle;
            pressTime = Time.unscaledTime;
        }
        if (!HoldingCue) return;

        Ray ray = gameCamera.ScreenPointToRay(screenPos);
        var tablePlane = new Plane(Vector3.up, cueBallTransform.position);
        if (!tablePlane.Raycast(ray, out float distance)) return;

        Vector3 toFinger = ray.GetPoint(distance) - cueBallTransform.position;
        toFinger.y = 0;
        if (toFinger.sqrMagnitude < MinGrabRadius * MinGrabRadius)
        {
            grabAnchored = false;
            return;
        }

        // Cơ xoay theo góc ngón tay đi thêm quanh bi, nên cầm chỗ nào trên cơ cũng không bị giật.
        double finger = Math.Atan2(toFinger.z, toFinger.x);
        if (!grabAnchored)
        {
            grabAnchored = true;
            lastFinger = finger;
        }
        double moved = Math.IEEERemainder(finger - lastFinger, 2 * Math.PI);
        lastFinger = finger;
        aimAngle = Angles.Normalize(aimAngle + (SlowAim ? moved * SlowAimRatio : moved));
    }

    /// <summary>Bỏ cầm cơ cho tới lần chạm sau, khi ngón thứ hai đặt xuống để zoom.</summary>
    public void ReleaseCue()
    {
        if (!HoldingCue) return;
        HoldingCue = false;
        if (Time.unscaledTime - pressTime < PinchGraceSeconds) aimAngle = aimAtPress;
    }

    /// <summary>Bắt đầu chạm ở đây có ngắm được không.</summary>
    bool CanGrab(Vector2 screenPos)
    {
        // Góc cao không xoay camera nên chạm đâu cũng là ngắm.
        if (shotCamera != null && shotCamera.TopDown) return true;

        Vector3 ball = cueBallTransform.position;
        if (cueVisual != null && cueVisual.gameObject.activeInHierarchy
            && IsNearSegment(screenPos, ball, cueVisual.position - cueVisual.forward * CueLength)) return true;
        return aimLine != null && aimLine.enabled && IsNearSegment(screenPos, ball, aimLine.GetPosition(1));
    }

    /// <summary>Điểm trên màn hình có sát đoạn thẳng này trong cảnh không.</summary>
    bool IsNearSegment(Vector2 screenPos, Vector3 from, Vector3 to)
    {
        // Zoom gần thì cán cơ có thể nằm sau camera, chỉ xét phần ở trước.
        Transform eye = gameCamera.transform;
        float minDepth = gameCamera.nearClipPlane;
        float fromDepth = Vector3.Dot(from - eye.position, eye.forward), toDepth = Vector3.Dot(to - eye.position, eye.forward);
        if (fromDepth < minDepth && toDepth < minDepth) return false;
        if (toDepth < minDepth) to = Vector3.Lerp(from, to, (fromDepth - minDepth) / (fromDepth - toDepth));
        else if (fromDepth < minDepth) from = Vector3.Lerp(to, from, (toDepth - minDepth) / (toDepth - fromDepth));

        Vector2 a = gameCamera.WorldToScreenPoint(from), b = gameCamera.WorldToScreenPoint(to);
        Vector2 along = b - a;
        float t = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(screenPos - a, along) / along.sqrMagnitude) : 0f;
        return Vector2.Distance(screenPos, a + along * t) <= CueGrabDistance * Mathf.Min(Screen.width, Screen.height);
    }

    /// <summary>Có nút hay thanh nào nhận chạm ở điểm này của màn hình không.</summary>
    public static bool IsPointerOverUI(Vector2 screenPos)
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
