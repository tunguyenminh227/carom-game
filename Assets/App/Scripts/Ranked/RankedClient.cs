using UnityEngine;

/// <summary>
/// Chỗ duy nhất chọn nguồn dữ liệu Ranked, sống qua các lần chuyển scene. Chưa có server thật (task 67) nên
/// chỉ Editor và bản Development Build mới có Ranked, chơi với <see cref="FakeRankedService"/>; bản phát
/// hành ẩn hẳn nút Ranked ở Menu.
/// </summary>
public class RankedClient : MonoBehaviour
{
    // Máy khựng hoặc vừa quay lại từ nền: không để đồng hồ nhảy một đoạn dài.
    const float MaxStep = 0.33f;

    static IRankedService service;

    public static bool Available => Application.isEditor || Debug.isDebugBuild;

    /// <summary>Trận đang chơi, đặt khi ghép xong.</summary>
    public static MatchStart Match { get; private set; }

    public static IRankedService Service
    {
        get
        {
            if (service != null) return service;
            service = new FakeRankedService();
            service.Found += match => Match = match;
            var go = new GameObject("RankedClient", typeof(RankedClient));
            DontDestroyOnLoad(go);
            return service;
        }
    }

    // Tắt Domain Reload trong Editor thì biến static còn nguyên từ lần Play trước.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        service = null;
        Match = null;
    }

    void Update() => service?.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxStep));
}
