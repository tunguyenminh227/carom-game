using System;
using System.Collections;
using Carom.Core;
using Carom.Shared;
using UnityEngine;

/// <summary>
/// Nối lõi vật lý thuần C# (Assets/Core) vào ba bi trong scene. Đọc vị trí hiện tại,
/// gọi <see cref="ShotSimulator.Run"/>, rồi phát lại đường đi theo thời gian thực.
/// </summary>
public class ShotPlayer : MonoBehaviour
{
    [Header("Bi (world space, khớp Assets/Shared)")]
    [SerializeField] Transform whiteBall;
    [SerializeField] Transform yellowBall;
    [SerializeField] Transform redBall;

    public bool IsPlaying { get; private set; }

    /// <summary>Bắn khi phát lại xong và cú đánh hợp lệ. Tham số là kết quả Core trả về.</summary>
    public event Action<ShotResult> OnShotFinished;

    /// <summary>
    /// Bắn khi PlayShot kết thúc, dù thành công hay cú đánh bị từ chối. Dùng việc không phụ
    /// thuộc kết quả (ví dụ hiện lại cây cơ) nên đăng ký cái này, không phải OnShotFinished.
    /// </summary>
    public event Action OnShotEnded;

    /// <summary>Gọi từ UI/điều khiển chạm. Bỏ qua nếu đang phát cú trước.</summary>
    public void Shoot(Shot shot)
    {
        if (IsPlaying) return;
        StartCoroutine(PlayShot(shot));
    }

    IEnumerator PlayShot(Shot shot)
    {
        IsPlaying = true;

        // ShotSimulator.Run không được ném lỗi bên trong try/catch có yield (C# cấm), nên
        // tách riêng ra một hàm thường.
        if (!TryRun(shot, out ShotResult result))
        {
            IsPlaying = false;
            OnShotEnded?.Invoke();
            yield break;
        }

        double duration = Math.Max(Duration(result.whitePath),
            Math.Max(Duration(result.yellowPath), Duration(result.redPath)));

        double t = 0;
        while (t < duration)
        {
            Apply(whiteBall, result.whitePath, t);
            Apply(yellowBall, result.yellowPath, t);
            Apply(redBall, result.redPath, t);
            yield return null;
            t += Time.deltaTime;
        }

        // Gán đúng vị trí cuối, tránh lệch nhỏ do nội suy khung hình.
        SetPosition(whiteBall, result.finalLayout.white);
        SetPosition(yellowBall, result.finalLayout.yellow);
        SetPosition(redBall, result.finalLayout.red);

        IsPlaying = false;
        OnShotFinished?.Invoke(result);
        OnShotEnded?.Invoke();
    }

    bool TryRun(Shot shot, out ShotResult result)
    {
        try
        {
            BallLayout layout = ReadLayoutFromScene();
            result = ShotSimulator.Run(layout, shot);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Cú đánh không hợp lệ, bỏ qua: {e.Message}");
            result = default;
            return false;
        }
    }

    static double Duration(PathPoint[] path) => path.Length == 0 ? 0 : path[path.Length - 1].time;

    static void Apply(Transform ball, PathPoint[] path, double t)
    {
        if (ball == null || path.Length == 0) return;
        Sample(path, t, out Vector3 pos, out Quaternion rot);
        ball.position = pos;
        ball.rotation = rot;
    }

    static void Sample(PathPoint[] path, double t, out Vector3 pos, out Quaternion rot)
    {
        if (t <= path[0].time)
        {
            pos = ToWorld(path[0].position);
            rot = ToUnity(path[0].rotation);
            return;
        }
        var last = path[path.Length - 1];
        if (t >= last.time)
        {
            pos = ToWorld(last.position);
            rot = ToUnity(last.rotation);
            return;
        }

        // Nhị phân, vì path xếp theo thời gian tăng dần.
        int lo = 0, hi = path.Length - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (path[mid].time <= t) lo = mid; else hi = mid;
        }
        var a = path[lo];
        var b = path[hi];
        double span = b.time - a.time;
        float f = span > 0 ? (float)((t - a.time) / span) : 0f;
        pos = Vector3.Lerp(ToWorld(a.position), ToWorld(b.position), f);
        rot = Quaternion.Slerp(ToUnity(a.rotation), ToUnity(b.rotation), f);
    }

    static void SetPosition(Transform ball, Vec3 position)
    {
        if (ball != null) ball.position = ToWorld(position);
    }

    // Vec3/Quat của Shared đã theo quy ước của Unity (xem CLAUDE.md, mục Quy tắc dữ liệu
    // chung): y trong Shared là độ cao so với lúc bi nằm trên vải, world y cộng thêm
    // TableSpec.BallCenterHeight. Giả định bàn (gốc BallLayout) đặt đúng tại world (0,0,0).
    static Vector3 ToWorld(Vec3 v) =>
        new Vector3((float)v.x, (float)(v.y + TableSpec.BallCenterHeight), (float)v.z);

    static Quaternion ToUnity(Quat q) => new Quaternion((float)q.x, (float)q.y, (float)q.z, (float)q.w);

    BallLayout ReadLayoutFromScene() => new BallLayout(
        FromWorld(whiteBall.position),
        FromWorld(yellowBall.position),
        FromWorld(redBall.position));

    // y luôn bằng 0 ở bản đầu (CLAUDE.md, Quy tắc dữ liệu chung): không suy ra từ world y,
    // vì sai số làm tròn float phá điều kiện "p.y == 0" (không có sai số) của ShotSimulator,
    // khiến cú đánh sau cú đầu luôn bị từ chối.
    static Vec3 FromWorld(Vector3 p) => new Vec3(p.x, 0, p.z);
}
