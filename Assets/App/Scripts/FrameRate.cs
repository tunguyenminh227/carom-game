using UnityEngine;

/// <summary>
/// Đặt mức khung hình trên điện thoại. Không đặt thì Unity chạy 30 FPS.
/// Đo trên Samsung SM-F761B: mức 120 làm máy nóng lên 43°C rồi tụt còn 64-81 trong trận, nên giữ 60.
/// </summary>
static class FrameRate
{
    const int MobileTarget = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        if (Application.isMobilePlatform) Application.targetFrameRate = MobileTarget;
    }
}
