using System.Collections.Generic;
using Carom.Shared;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Camera trong trận, người chơi chọn một trong hai góc: góc nghiêng (Transform đặt sẵn trong scene, xoay
/// được quanh bàn) và góc cao nhìn thẳng xuống. Bắn hay xem lại thì giữ nguyên góc đang chọn; đang zoom gần
/// thì lùi ra thấy trọn bàn, bi dừng thì về chỗ cũ.
/// Cử chỉ: hai ngón chụm mở là zoom và dời khung hình. Ở góc nghiêng, một ngón kéo ngang là xoay, kéo dọc là
/// nâng hạ; chạm cây cơ hay vạch ngắm, và một ngón ở góc cao, là ngắm, thuộc <see cref="AimController"/>. Chuột: kéo và lăn.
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

    [Header("Xoay và zoom")]
    [Tooltip("Kéo ngón tay ngang hết màn hình thì xoay bao nhiêu độ")]
    [SerializeField] float degreesPerScreen = 200f;
    [Tooltip("Kéo ngón tay dọc hết màn hình thì nâng hay hạ camera bao nhiêu độ")]
    [SerializeField] float tiltPerScreen = 90f;
    [Tooltip("Camera chúi xuống ít nhất bao nhiêu độ (thấp, gần ngang mặt bàn)")]
    [SerializeField, Range(20f, 45f)] float lowestTilt = 25f;
    [Tooltip("Camera chúi xuống nhiều nhất bao nhiêu độ (cao, gần thẳng đứng)")]
    [SerializeField, Range(46f, 89f)] float highestTilt = 80f;
    [Tooltip("Phóng to tối đa bao nhiêu lần ở góc ban đầu, góc nào phải lùi xa hơn thì được phóng thêm. Thu nhỏ nhất là thấy trọn bàn")]
    [SerializeField, Min(1f)] float maxZoom = 3f;
    [Tooltip("Mép dưới bàn được xuống thấp tới đâu khi xoay (-1 là đáy màn hình). Mép trên giữ như góc ban đầu")]
    [SerializeField, Range(-1f, 0f)] float lowestTableEdge = -0.92f;

    [Header("Chuyển góc")]
    [Tooltip("Thời gian từ góc nghiêng lên góc cao (giây)")]
    [SerializeField, Min(0.05f)] float toTopDuration = 1f;
    [Tooltip("Thời gian từ góc cao về góc nghiêng (giây)")]
    [SerializeField, Min(0.05f)] float toAimDuration = 0.9f;

    [Header("Cắt trần nhà")]
    [Tooltip("Khi camera lên cao hơn độ cao này (m) thì cắt bỏ mọi thứ phía trên nó. Phải thấp hơn đèn gắn trần (3,19)")]
    [SerializeField] float ceilingClipHeight = 3.15f;

    // Nửa kích thước ngoài của thành gỗ và độ cao mặt trên của nó (m), đo từ model CaromTable.
    const float RailHalfLength = 1.54f, RailHalfWidth = 0.83f, RailTopHeight = 0.80f;
    // Hàng trên cùng (khung tên và thanh giờ của trận Ranked là thấp nhất) xuống tới đâu, và lề dưới, theo
    // Canvas 2400 × 1080. Bàn không được chạm vào hàng này.
    const float TopBarHeight = 215f, BottomMargin = 35f;
    static readonly Vector3 TableCenter = new Vector3(0f, RailTopHeight, 0f);

    // Một khung hình bị khựng (máy tính cú đánh đúng lúc bắn) không được làm camera nhảy một đoạn dài.
    const float MaxStep = 0.05f;

    const string TopDownKey = "Camera.TopDown";
    // Lùi ra xem bi chạy, và thu zoom về khi đổi góc: số càng lớn càng nhanh.
    const float OverviewSpeed = 5f;

    AimController aim;
    Vector3 aimPosition;
    Quaternion aimRotation;
    Camera cam;
    TableCameraFit fit;
    float defaultNearClip;

    // Người chơi đang chỉnh. focus là điểm trên bàn nằm giữa khung hình, tính từ tâm bàn (x, z).
    float yaw, zoom = 1f;
    /// <summary>Camera chúi xuống bao nhiêu độ. Ban đầu theo Transform đặt trong scene.</summary>
    float tilt, startTilt;
    Vector2 focus;
    bool resettingZoom;
    // 0 là theo zoom của người chơi, 1 là thấy trọn bàn (bi đang chạy).
    float overview;
    // Đang ở nửa bên kia bàn thì góc cao cũng nhìn từ phía đó, để trái phải không bị đảo khi đổi góc.
    float topYaw;

    // Khoảng cách và độ dời của góc nghiêng để thấy trọn bàn ở hướng này, tính lại khi có gì đổi.
    float baseDistance, fitDistance, fitShift, fitYaw = float.NaN, fitTilt, fitFov, fitAspect;

    const int MouseId = -1;
    struct Finger { public int id; public bool fromUI; public Vector2 position, previous; }
    readonly List<Finger> fingers = new List<Finger>();

    /// <summary>Đang chọn góc cao nhìn thẳng xuống bàn.</summary>
    public bool TopDown => targetBlend > 0.5f;

    // Tiến trình chuyển góc: 0 là góc nghiêng, 1 là góc cao. Mỗi đoạn là một đường cong bậc ba từ
    // (startBlend, startVelocity) tới (targetBlend, 0). Bắt đầu từ lúc đứng yên thì đó đúng là
    // smoothstep; đổi chiều giữa chừng thì camera hãm dần rồi quay lại, không giật.
    float blend, velocity;
    float startBlend, startVelocity, targetBlend;
    float elapsed, duration;

    void Awake()
    {
        aimPosition = transform.position;
        aimRotation = transform.rotation;
        tilt = startTilt = Mathf.Asin(-(aimRotation * Vector3.forward).y) * Mathf.Rad2Deg;
        cam = GetComponent<Camera>();
        fit = GetComponent<TableCameraFit>();
        defaultNearClip = cam.nearClipPlane;
        aim = FindAnyObjectByType<AimController>();
        if (PlayerPrefs.GetInt(TopDownKey, 0) != 0) blend = startBlend = targetBlend = 1f;
    }

    void OnEnable() => SetHidden(true);

    void OnDisable()
    {
        SetHidden(false);
        cam.nearClipPlane = defaultNearClip;
        fingers.Clear();
    }

    void SetHidden(bool hidden)
    {
        if (hiddenRenderers == null) return;
        foreach (Renderer r in hiddenRenderers)
            if (r != null) r.forceRenderingOff = hidden;
    }

    /// <summary>Đổi giữa góc nghiêng và góc cao, thu zoom về thấy trọn bàn. Lần chơi sau vẫn giữ góc này.</summary>
    public void ToggleView()
    {
        bool top = !TopDown;
        if (top) topYaw = Mathf.Cos(yaw * Mathf.Deg2Rad) >= 0f ? 0f : 180f;
        resettingZoom = true;
        MoveTo(top ? 1f : 0f, top ? toTopDuration : toAimDuration);
        PlayerPrefs.SetInt(TopDownKey, top ? 1 : 0);
    }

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
        float step = Mathf.Min(Time.deltaTime, MaxStep);
        Advance(step);
        // Tính lại mỗi khung hình theo FOV và tỷ lệ màn hình lúc đó, nên đổi cỡ màn vẫn đúng.
        if (fit != null) fit.Apply();

        ReadFingers();
        HandleGestures();

        bool ballsMoving = shotPlayer != null && shotPlayer.IsPlaying;
        overview = Mathf.Lerp(overview, ballsMoving ? 1f : 0f, 1f - Mathf.Exp(-OverviewSpeed * step));
        if (resettingZoom)
        {
            zoom = Mathf.Lerp(zoom, 1f, 1f - Mathf.Exp(-OverviewSpeed * step));
            if (zoom < 1.002f) { zoom = 1f; resettingZoom = false; }
        }
        ClampFocus();
        Place();
    }

    // ---------------------------------------------------------------- cử chỉ

    void ReadFingers()
    {
        for (int i = 0; i < fingers.Count; i++)
        {
            Finger f = fingers[i];
            f.previous = f.position;
            fingers[i] = f;
        }

        bool touching = false;
        if (Touchscreen.current != null)
            foreach (TouchControl touch in Touchscreen.current.touches)
            {
                bool pressed = touch.press.isPressed;
                touching |= pressed;
                Track(touch.touchId.ReadValue(), pressed, touch.position.ReadValue());
            }
        // Chuột (Editor, máy tính): như một ngón, với id riêng.
        if (Mouse.current != null)
            Track(MouseId, !touching && Mouse.current.leftButton.isPressed, Mouse.current.position.ReadValue());
        // Ngón đã mất dấu, ví dụ máy huỷ chạm khi có thông báo.
        if (Touchscreen.current != null && !touching) fingers.RemoveAll(f => f.id != MouseId);
    }

    void Track(int id, bool pressed, Vector2 position)
    {
        int index = fingers.FindIndex(f => f.id == id);
        if (!pressed)
        {
            if (index >= 0) fingers.RemoveAt(index);
            return;
        }
        if (index < 0)
        {
            fingers.Add(new Finger { id = id, position = position, previous = position, fromUI = AimController.IsPointerOverUI(position) });
            return;
        }
        Finger finger = fingers[index];
        finger.position = position;
        fingers[index] = finger;
    }

    void HandleGestures()
    {
        int first = -1, second = -1;
        for (int i = 0; i < fingers.Count; i++)
        {
            if (fingers[i].fromUI) continue;
            if (first < 0) first = i;
            else if (second < 0) second = i;
        }

        if (second >= 0)
        {
            // Hai ngón luôn là zoom, kể cả khi một ngón lỡ đặt trúng cây cơ.
            if (aim != null) aim.ReleaseCue();
            Finger a = fingers[first], b = fingers[second];
            float before = Vector2.Distance(a.previous, b.previous), now = Vector2.Distance(a.position, b.position);
            ZoomAndPan(before > 1f ? now / before : 1f, (a.previous + b.previous) / 2f, (a.position + b.position) / 2f);
        }
        else if (first >= 0 && (aim == null || !aim.HoldingCue))
        {
            Finger a = fingers[first];
            if (TopDown) ZoomAndPan(1f, a.previous, a.position);
            else
            {
                // Kéo sang phải thì phần bàn gần người chơi đi sang phải theo ngón tay. Kéo xuống thì camera lên cao.
                yaw = Mathf.Repeat(yaw + (a.position.x - a.previous.x) / Screen.width * degreesPerScreen, 360f);
                tilt = Mathf.Clamp(tilt - (a.position.y - a.previous.y) / Screen.height * tiltPerScreen, lowestTilt, highestTilt);
            }
        }

        if (Mouse.current != null)
        {
            float wheel = Mouse.current.scroll.ReadValue().y;
            Vector2 at = Mouse.current.position.ReadValue();
            if (wheel != 0f && !AimController.IsPointerOverUI(at)) ZoomAndPan(wheel > 0f ? 1.12f : 1f / 1.12f, at, at);
        }
    }

    /// <summary>Phóng theo <paramref name="scale"/> và giữ chỗ trên bàn đang ở <paramref name="from"/> nằm dưới <paramref name="to"/>.</summary>
    void ZoomAndPan(float scale, Vector2 from, Vector2 to)
    {
        if (scale == 1f && from == to) return;
        // Bi đang chạy mà người chơi zoom: bỏ khung toàn bàn tự động, tính tiếp từ khung đang thấy.
        if (overview > 0.001f)
        {
            float shown = ShownZoom();
            focus *= 1f - overview;
            zoom = shown;
            overview = 0f;
        }
        resettingZoom = false;

        Place();
        bool hadPoint = TablePoint(from, out Vector2 point);
        zoom = Mathf.Clamp(zoom * scale, 1f, MaxZoom());
        Place();
        if (hadPoint && TablePoint(to, out Vector2 moved)) focus += point - moved;
        ClampFocus();
    }

    // Gần nhất thì camera cách bàn như nhau ở mọi hướng, kể cả hướng dọc bàn phải lùi xa mới thấy trọn.
    float MaxZoom() => TopDown ? maxZoom : maxZoom * fitDistance / baseDistance;

    bool TablePoint(Vector2 screen, out Vector2 point)
    {
        Ray ray = cam.ScreenPointToRay(screen);
        point = default;
        if (!new Plane(Vector3.up, TableCenter).Raycast(ray, out float distance)) return false;
        Vector3 hit = ray.GetPoint(distance);
        point = new Vector2(hit.x, hit.z);
        return true;
    }

    // Càng phóng to càng được dời xa tâm. Thu nhỏ hết thì bàn tự về giữa màn hình.
    void ClampFocus()
    {
        float free = 1f - 1f / zoom;
        focus.x = Mathf.Clamp(focus.x, -RailHalfLength * free, RailHalfLength * free);
        focus.y = Mathf.Clamp(focus.y, -RailHalfWidth * free, RailHalfWidth * free);
    }

    // ---------------------------------------------------------------- đặt camera

    float ShownZoom() => 1f / Mathf.Lerp(1f / zoom, 1f, overview);

    void Place()
    {
        FitTable();
        float shownZoom = ShownZoom();
        Vector3 center = TableCenter + new Vector3(focus.x, 0f, focus.y) * (1f - overview);

        Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
        Quaternion tilted = turn * TiltedRotation();
        Vector3 fromCenter = (turn * Ahead() * fitShift - tilted * Vector3.forward * fitDistance) / shownZoom;

        // Nhìn thẳng xuống. topYaw = 0 thì +Z thế giới là "lên" trên màn hình (góc 0° = +x, tăng về +z).
        Quaternion top = Quaternion.AngleAxis(topYaw, Vector3.up) * Quaternion.LookRotation(Vector3.down, Vector3.forward);
        // Dời camera lên phía trên màn hình để bàn nằm giữa khoảng trống dưới hàng khung tên.
        float topDistance = TopDownDistance() / shownZoom;
        Vector3 fromAbove = Vector3.up * topDistance
            + top * Vector3.up * ((TopBarHeight - BottomMargin) * CanvasUnit() * TanHalfFov() * topDistance);
        // Đi theo cung tròn quanh tâm. Đi thẳng thì giữa đường camera sát bàn hơn cả hai đầu,
        // bàn phình ra chạm cột điều khiển.
        transform.SetPositionAndRotation(
            center + Vector3.Slerp(fromCenter, fromAbove, blend),
            Quaternion.Slerp(tilted, top, blend));
        // Làm ngay tại đây: TablePoint bắn tia từ mặt cắt gần, mặt cắt cũ có thể đã nằm dưới bàn.
        ClipCeiling();
    }

    /// <summary>Góc nghiêng khi chưa xoay quanh bàn (yaw = 0).</summary>
    Quaternion TiltedRotation() => Quaternion.AngleAxis(tilt - startTilt, aimRotation * Vector3.right) * aimRotation;

    /// <summary>Hướng nhìn của góc nghiêng trong scene, nằm ngang.</summary>
    Vector3 Ahead()
    {
        Vector3 forward = aimRotation * Vector3.forward;
        forward.y = 0f;
        return forward.normalized;
    }

    /// <summary>
    /// Tìm chỗ đứng gần nhất mà vẫn thấy trọn bàn ở hướng <see cref="yaw"/> và độ nghiêng <see cref="tilt"/>. Góc ban đầu gần đúng
    /// vị trí đặt trong scene, chỉ thấp hơn trên màn hình một chút để tránh hàng khung tên; nhìn dọc bàn thì phải lùi xa hơn. Bàn không được lấn vào hàng nút trên
    /// cùng và hai bên.
    /// </summary>
    void FitTable()
    {
        if (yaw == fitYaw && tilt == fitTilt && cam.fieldOfView == fitFov && cam.aspect == fitAspect) return;
        fitYaw = yaw;
        fitTilt = tilt;
        Quaternion rotation = TiltedRotation();
        fitFov = cam.fieldOfView;
        fitAspect = cam.aspect;

        Vector3 forward = aimRotation * Vector3.forward;
        baseDistance = (TableCenter.y - aimPosition.y) / forward.y;
        float baseShift = Vector3.Dot(aimPosition + forward * baseDistance - TableCenter, Ahead());
        TableBounds(aimRotation, 0f, baseDistance, baseShift, out float side, out float top, out float bottom);
        float middle = (top + bottom) / 2f;
        top = 1f - 2f * TopBarHeight * CanvasUnit();

        float near = baseDistance, far = baseDistance * 3f;
        if (Fits(near, out fitShift)) { fitDistance = near; return; }
        for (int i = 0; i < 13; i++)
        {
            float mid = (near + far) / 2f;
            if (Fits(mid, out _)) far = mid; else near = mid;
        }
        fitDistance = far;
        Fits(far, out fitShift);

        bool Fits(float distance, out float shift)
        {
            // Dời camera tới trước thì bàn tụt xuống trên màn hình.
            float back = -3f, ahead = 3f;
            float highest = 0f, lowest = 0f, widest = 0f;
            shift = 0f;
            for (int i = 0; i < 16; i++)
            {
                shift = (back + ahead) / 2f;
                TableBounds(rotation, yaw, distance, shift, out widest, out highest, out lowest);
                if ((highest + lowest) / 2f > middle || highest > top) back = shift; else ahead = shift;
            }
            const float slack = 0.001f;
            return widest <= side + slack && highest <= top + slack && lowest >= Mathf.Min(bottom, lowestTableEdge) - slack;
        }
    }

    // Bàn (mép ngoài thành gỗ) chiếm tới đâu trên màn hình, -1..1, khi camera đứng ở chỗ này.
    void TableBounds(Quaternion rotation, float yawDegrees, float distance, float shift, out float side, out float top, out float bottom)
    {
        // Xoay bàn ngược lại thay vì xoay camera, kết quả như nhau.
        Quaternion back = Quaternion.AngleAxis(-yawDegrees, Vector3.up);
        Vector3 forward = rotation * Vector3.forward, up = rotation * Vector3.up, right = rotation * Vector3.right;
        Vector3 camera = Ahead() * shift - forward * distance;
        float tanVertical = TanHalfFov(), tanHorizontal = tanVertical * cam.aspect;
        side = 0f;
        top = float.MinValue;
        bottom = float.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? -RailHalfLength : RailHalfLength, 0f, (i & 2) == 0 ? -RailHalfWidth : RailHalfWidth);
            Vector3 to = back * corner - camera;
            float depth = Mathf.Max(0.01f, Vector3.Dot(to, forward));
            float y = Vector3.Dot(to, up) / (depth * tanVertical);
            side = Mathf.Max(side, Mathf.Abs(Vector3.Dot(to, right)) / (depth * tanHorizontal));
            top = Mathf.Max(top, y);
            bottom = Mathf.Min(bottom, y);
        }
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

    // Một đơn vị Canvas (2400 × 1080, kiểu Expand) bằng bao nhiêu phần chiều cao màn hình.
    float CanvasUnit() => Mathf.Min(cam.pixelWidth / 2400f, cam.pixelHeight / 1080f) / cam.pixelHeight;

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
