using System;

public enum AccountProvider { Google, Facebook }

public enum SignInResult { Success, Cancelled, Failed }

public class AccountInfo
{
    public string name;
    public AccountProvider provider;
}

/// <summary>
/// Mọi thứ giao diện cần từ phần tài khoản (task 71). Giao diện chỉ gọi lớp này, nên khi server có tài khoản
/// (task 59) thì viết một bản nối thật rồi thay <see cref="FakeAccountService"/> trong <see cref="AccountClient"/>.
/// Mọi sự kiện và hàm trả lời phải chạy trên luồng chính.
/// </summary>
public interface IAccountService
{
    bool IsOnline { get; }

    /// <summary>Tài khoản đang đăng nhập, còn nguyên sau khi tắt mở app. null là chưa đăng nhập.</summary>
    AccountInfo Current { get; }

    /// <summary>Từng đăng nhập nhưng phiên không còn dùng được, <see cref="Current"/> lúc này là null.</summary>
    bool IsExpired { get; }

    /// <summary>Đang mở hộp chọn tài khoản của Google hoặc Facebook: người chơi còn đang chọn, không tính vào giờ chờ.</summary>
    bool IsChoosing { get; }

    /// <summary>Trả lời đúng một lần, trừ khi <see cref="CancelSignIn"/> được gọi trước.</summary>
    void SignIn(AccountProvider provider, Action<SignInResult> done);
    /// <summary>Bỏ lần đăng nhập đang chờ. Sau đó không trả lời nữa và không được tự đăng nhập xong.</summary>
    void CancelSignIn();

    void SignOut();
    /// <summary>Xoá hẳn tài khoản trên server. Chỉ báo true khi server đã xoá xong.</summary>
    void DeleteAccount(Action<bool> done);

    /// <summary>Gọi mỗi khung hình.</summary>
    void Tick(float deltaTime);

    /// <summary>Đăng nhập, đăng xuất, hết phiên hoặc xoá tài khoản.</summary>
    event Action Changed;
}
