using System;
using System.Collections.Generic;
using Carom.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Điều khiển chạm cho một cú đánh: kéo trên bàn để ngắm hướng, kéo thanh lực để chỉnh tốc
/// độ, kéo chấm trên <see cref="ContactPointPicker"/> để chọn điểm chạm (xoáy). Bấm nút bắn
/// để dựng <see cref="Shot"/> và đưa cho <see cref="ShotPlayer"/>.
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
    [Tooltip("Nâng cơ lên khỏi mặt bàn thêm bao nhiêu mét, chỉnh nếu cơ bị lún vào bàn")]
    [SerializeField] float cueHeightOffset = 0.03f;

    [Header("Lực đánh")]
    [SerializeField] Slider powerSlider; // 0..1
    [Tooltip("m/s, tối thiểu > 0 vì Shot.IsValid() đòi speed > 0")]
    [SerializeField] float minSpeed = 0.5f;

    [Header("Điểm chạm (xoáy)")]
    [SerializeField] ContactPointPicker contactPicker;

    double aimAngle;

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
    }

    void OnDisable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted -= HandleShotStarted;
            shotPlayer.OnShotEnded -= HandleShotEnded;
        }
    }

    // OnShotStarted bắn cho cả cú đánh thật lẫn xem lại (ReplayLastShot): ẩn cơ trong cả hai
    // trường hợp, tránh cơ đè lên hình lúc xem lại.
    void HandleShotStarted(ShotResult _)
    {
        if (cueVisual != null) cueVisual.gameObject.SetActive(false);
    }

    void HandleShotEnded()
    {
        if (cueVisual != null) cueVisual.gameObject.SetActive(true);
        if (powerSlider != null) powerSlider.value = 0f;
    }

    void Update()
    {
        if (shotPlayer != null && shotPlayer.IsPlaying) return;

        UpdateAimFromPointer();
        UpdateCueVisual();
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

        // Đang kéo UI (thanh lực, điểm chạm, nút Bắn) thì không ngắm, tránh giật hướng.
        // EventSystem.IsPointerOverGameObject() không đáng tin với InputSystemUIInputModule
        // (quy ước pointerId/deviceId không khớp), nên tự raycast UI tại đúng toạ độ con trỏ.
        // Một khi lần nhấn này đã chạm UI dù chỉ 1 khung hình, cả lần nhấn (tới khi thả tay)
        // không tính là ngắm nữa: tránh trường hợp kéo liên tục từ bàn sang nút Bắn, đi ngang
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
        // bàn xuống nút Bắn, đi ngang qua vùng trống phía dưới). Bỏ qua, giữ nguyên hướng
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

    void UpdateCueVisual()
    {
        if (cueVisual == null || cueBallTransform == null) return;

        Vector3 direction = AimDirection();
        // Đầu cơ (gốc prefab) luôn nằm phía đối diện hướng bắn so với tâm bi, không đổi.
        // Prefab Cue thực tế có +Z ngược với giả định ban đầu trong CLAUDE.md (kiểm tra bằng
        // mắt trong Editor thấy thân cơ xuyên qua bi): forward của gốc phải cùng chiều hướng
        // bắn để thân cơ kéo dài ra sau, không xuyên qua bi.
        float restDistance = cueRestDistance + cuePullBackRange * (float)PowerNormalized();
        cueVisual.rotation = Quaternion.LookRotation(direction, Vector3.up);
        cueVisual.position = cueBallTransform.position - direction * restDistance + Vector3.up * cueHeightOffset;
    }

    double PowerNormalized() => powerSlider != null ? Mathf.Clamp01(powerSlider.value) : 1.0;

    double Speed()
    {
        double normalized = PowerNormalized();
        return minSpeed + (TableSpec.MaxSpeed - minSpeed) * normalized;
    }

    /// <summary>Đổi bi cái đang ngắm, dùng khi vào thế bi mới (màn Chọn thế, task 50). Gọi
    /// trước khi người chơi bắt đầu ngắm, không đổi trong lúc đang kéo tay.</summary>
    public void SetCueBall(Transform ballTransform, BallId id)
    {
        cueBallTransform = ballTransform;
        cueBallId = id;
    }

    /// <summary>Gắn vào OnClick() của nút Bắn trong UI.</summary>
    public void OnShootPressed()
    {
        if (shotPlayer == null || shotPlayer.IsPlaying) return;

        Vector2 contact = contactPicker != null ? contactPicker.Offset : Vector2.zero;
        var shot = new Shot
        {
            cueBall = cueBallId,
            angle = aimAngle,
            speed = Speed(),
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
    }
}
