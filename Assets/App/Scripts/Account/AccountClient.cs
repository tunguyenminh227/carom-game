using System;
using UnityEngine;

/// <summary>
/// Chỗ duy nhất chọn nguồn tài khoản, sống qua các lần chuyển scene (task 71). Server chưa có tài khoản (task 59)
/// nên chỉ Editor và Development Build mới có đăng nhập, dùng <see cref="FakeAccountService"/>. Bản phát hành không
/// hiện màn đăng nhập, không có dòng tài khoản trong Cài đặt.
/// </summary>
public class AccountClient : MonoBehaviour
{
    const string GuestKey = "Account.Guest";
    // Máy khựng hoặc vừa quay lại từ nền: không để đồng hồ nhảy một đoạn dài.
    const float MaxStep = 0.33f;

    static IAccountService service;

    public static event Action Changed;

    public static bool Available => Application.isEditor || Debug.isDebugBuild;

    /// <summary>Chỉ gọi khi <see cref="Available"/>.</summary>
    public static IAccountService Service
    {
        get
        {
            if (service != null) return service;
            service = new FakeAccountService();
            service.Changed += () => Changed?.Invoke();
            DontDestroyOnLoad(new GameObject("AccountClient", typeof(AccountClient)));
            return service;
        }
    }

    public static bool IsSignedIn => Available && Service.Current != null;

    /// <summary>Đã chọn Chơi khách. Còn nhớ qua các lần mở app, tới khi đăng nhập.</summary>
    public static bool IsGuest
    {
        get => PlayerPrefs.GetInt(GuestKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(GuestKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Mở app thì hỏi đăng nhập. Hết phiên thì không chặn ở đây, chỉ báo khi vào Đấu hạng.</summary>
    public static bool NeedsLogin => Available && !IsSignedIn && !IsGuest && !Service.IsExpired;

    // Tắt Domain Reload trong Editor thì biến static còn nguyên từ lần Play trước.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        service = null;
        Changed = null;
    }

    void Update() => service?.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxStep));
}
