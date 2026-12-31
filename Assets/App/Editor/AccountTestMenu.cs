using UnityEditor;
using UnityEngine;

/// <summary>Các tình huống khó gặp của đăng nhập (task 71), bấm lúc đang Play. Chỉ chạy với tài khoản giả.</summary>
public static class AccountTestMenu
{
    const string Root = "Carom/Tài khoản/";
    const string OfflinePath = Root + "Thử khi đang Play/Mất mạng (bấm lại để có mạng)", SilentPath = Root + "Thử khi đang Play/Server không trả lời",
        ExpirePath = Root + "Thử khi đang Play/Hết phiên đăng nhập";

    static FakeAccountService Fake => Application.isPlaying ? AccountClient.Service as FakeAccountService : null;

    [MenuItem(OfflinePath)] static void ToggleOffline() => Fake.ForceOffline = !Fake.ForceOffline;
    [MenuItem(SilentPath)] static void ToggleSilent() => Fake.NeverAnswer = !Fake.NeverAnswer;
    [MenuItem(ExpirePath)] static void Expire() => Fake.Expire();

    [MenuItem(OfflinePath, true)] static bool CanToggleOffline() => Check(OfflinePath, Fake != null && Fake.ForceOffline);
    [MenuItem(SilentPath, true)] static bool CanToggleSilent() => Check(SilentPath, Fake != null && Fake.NeverAnswer);
    [MenuItem(ExpirePath, true)] static bool CanExpire() => Fake != null && Fake.Current != null;

    static bool Check(string path, bool on)
    {
        Menu.SetChecked(path, on);
        return Fake != null;
    }

    /// <summary>Quên mọi lựa chọn, để lần Play sau từ scene Logo hiện lại màn đăng nhập. Không đụng cây cơ hay tiến độ.</summary>
    [MenuItem(Root + "Quên đăng nhập trên máy này")]
    static void Forget()
    {
        foreach (string key in new[] { "Account.Guest", "Account.Fake.Provider", "Account.Fake.Expired" }) PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }
}
