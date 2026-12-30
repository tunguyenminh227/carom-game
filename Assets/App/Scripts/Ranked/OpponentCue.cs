using Carom.Shared;
using UnityEngine;

/// <summary>
/// Cây cơ của đối thủ lúc họ ngắm (task 66): xoay theo hướng, điểm chạm và lực kéo nhận từ
/// <see cref="IRankedService.OpponentAimed"/>. Tin tới thưa hơn khung hình nên cơ trượt mượt tới tin mới nhất.
/// Chỉ là hình, không liên quan tới cú đánh. Cách đặt cơ giống <see cref="AimController"/>, viết riêng ở đây
/// để không phải sửa file đó.
/// </summary>
public class OpponentCue : MonoBehaviour
{
    // Cùng số với AimController và CLAUDE.md, mét.
    const float RestDistance = 0.15f, PullBackRange = 0.25f;
    const float RailTopHeight = 0.042f, RailClearance = 0.004f, MaxPitch = 20f;
    const float CueLength = 1.4f, TipRadius = 0.0059f, ButtRadius = 0.0145f;
    const float SmoothTime = 0.12f;

    Transform cue, ball;
    Shot target;
    float targetPower, angle, angleSpeed, power, powerSpeed;
    Vector2 offset, offsetSpeed;

    public static OpponentCue Create(Transform parent, string cueId, Transform cueBall)
    {
        CueCatalog.Cue skin = CueCatalog.Find(cueId) ?? CueCatalog.Find(CueCatalog.DefaultId);
        var script = new GameObject("OpponentCue").AddComponent<OpponentCue>();
        script.transform.SetParent(parent, false);
        script.ball = cueBall;
        script.cue = Instantiate(CueCatalog.LoadPrefab(skin), script.transform).transform;
        script.gameObject.SetActive(false);
        return script;
    }

    /// <summary>Đầu lượt đối thủ: hiện cơ ở hướng này ngay, không trượt từ lượt trước.</summary>
    public void Show(double startAngle)
    {
        target = new Shot { angle = startAngle };
        angle = (float)startAngle * Mathf.Rad2Deg;
        targetPower = power = 0f;
        offset = Vector2.zero;
        angleSpeed = powerSpeed = 0f;
        offsetSpeed = Vector2.zero;
        gameObject.SetActive(true);
        Place();
    }

    /// <param name="power01">Lực đang kéo, 0..1.</param>
    public void Aim(Shot aim, float power01)
    {
        target = aim;
        targetPower = power01;
    }

    public void Hide() => gameObject.SetActive(false);

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        angle = Mathf.SmoothDampAngle(angle, (float)target.angle * Mathf.Rad2Deg, ref angleSpeed, SmoothTime, Mathf.Infinity, dt);
        offset = Vector2.SmoothDamp(offset, new Vector2((float)target.sideSpin, (float)target.topSpin), ref offsetSpeed, SmoothTime, Mathf.Infinity, dt);
        power = Mathf.SmoothDamp(power, targetPower, ref powerSpeed, SmoothTime, Mathf.Infinity, dt);
        Place();
    }

    void Place()
    {
        float radians = angle * Mathf.Deg2Rad, radius = (float)TableSpec.BallRadius;
        var direction = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
        float distance = RestDistance + PullBackRange * power;
        Vector3 center = ball.position;
        Vector3 contact = center + (Vector3.Cross(Vector3.up, direction) * offset.x + Vector3.up * offset.y) * radius;

        // Đuôi cơ chếch lên vừa đủ để qua thành bàn phía sau bi.
        float toRail = Mathf.Max(DistanceToRail(contact, -direction), 0.001f);
        float cueRadius = Mathf.Lerp(TipRadius, ButtRadius, (toRail - distance) / CueLength);
        float axisHeight = center.y - radius + RailTopHeight + RailClearance + cueRadius;
        contact.y = Mathf.Max(contact.y, axisHeight - toRail * Mathf.Tan(MaxPitch * Mathf.Deg2Rad));
        float pitch = Mathf.Atan2(Mathf.Max(0f, axisHeight - contact.y), toRail);

        Vector3 forward = direction * Mathf.Cos(pitch) + Vector3.down * Mathf.Sin(pitch);
        cue.SetPositionAndRotation(contact - forward * distance, Quaternion.LookRotation(forward, Vector3.up));
    }

    static float DistanceToRail(Vector3 from, Vector3 direction)
    {
        float distance = float.MaxValue;
        if (Mathf.Abs(direction.x) > 1e-5f)
            distance = Mathf.Min(distance, ((float)TableSpec.Length / 2f * Mathf.Sign(direction.x) - from.x) / direction.x);
        if (Mathf.Abs(direction.z) > 1e-5f)
            distance = Mathf.Min(distance, ((float)TableSpec.Width / 2f * Mathf.Sign(direction.z) - from.z) / direction.z);
        return distance;
    }
}
