using System;
using UnityEngine;

/// <summary>
/// Tài khoản giả để đi hết luồng đăng nhập (task 71). Không nối mạng, không gửi gì đi: hộp chọn tài khoản là
/// <see cref="AccountDialogs"/> của game, kết quả lưu PlayerPrefs. Chỉ dùng trong Editor và Development Build.
/// </summary>
public class FakeAccountService : IAccountService
{
    const string ProviderKey = "Account.Fake.Provider", ExpiredKey = "Account.Fake.Expired";
    const string PlayerName = "Player 4821"; // trùng tên trong FakeRankedService
    const float SignInSeconds = 1.2f, DeleteSeconds = 1.5f;

    public event Action Changed;

    public bool IsOnline => !ForceOffline && Application.internetReachability != NetworkReachability.NotReachable;
    public AccountInfo Current { get; private set; }
    public bool IsExpired => PlayerPrefs.GetInt(ExpiredKey, 0) == 1;
    public bool IsChoosing { get; private set; }

    // Để thử trong Editor (AccountTestMenu).
    public bool ForceOffline;
    /// <summary>Server không bao giờ trả lời, để thử giờ chờ.</summary>
    public bool NeverAnswer;

    AccountProvider provider;
    Action<SignInResult> signIn;
    Action<bool> delete;
    float timer;

    public FakeAccountService()
    {
        if (PlayerPrefs.HasKey(ProviderKey)) Current = Account((AccountProvider)PlayerPrefs.GetInt(ProviderKey));
    }

    static AccountInfo Account(AccountProvider provider) => new AccountInfo { name = PlayerName, provider = provider };

    public void SignIn(AccountProvider chosen, Action<SignInResult> done)
    {
        provider = chosen;
        signIn = done;
        IsChoosing = true;
        AccountDialogs.ShowFakePicker(OnPicked);
    }

    void OnPicked(SignInResult result)
    {
        if (signIn == null) return;
        IsChoosing = false;
        if (result == SignInResult.Success) timer = SignInSeconds;
        else AnswerSignIn(result);
    }

    public void CancelSignIn()
    {
        signIn = null;
        IsChoosing = false;
    }

    void AnswerSignIn(SignInResult result)
    {
        Action<SignInResult> done = signIn;
        signIn = null;
        done(result);
    }

    public void Tick(float deltaTime)
    {
        if (NeverAnswer || IsChoosing || (signIn == null && delete == null)) return;
        timer -= deltaTime;
        if (timer > 0f) return;

        if (signIn != null)
        {
            if (IsOnline) Set(provider, false);
            AnswerSignIn(IsOnline ? SignInResult.Success : SignInResult.Failed);
        }
        else
        {
            Action<bool> done = delete;
            delete = null;
            bool deleted = IsOnline;
            if (deleted) Set(null, false);
            done(deleted);
        }
    }

    public void SignOut() => Set(null, false);

    public void DeleteAccount(Action<bool> done)
    {
        delete = done;
        timer = DeleteSeconds;
    }

    /// <summary>Như khi người chơi thu hồi quyền trong tài khoản Google hay Facebook.</summary>
    public void Expire() => Set(null, true);

    void Set(AccountProvider? signedIn, bool expired)
    {
        Current = signedIn.HasValue ? Account(signedIn.Value) : null;
        if (signedIn.HasValue) PlayerPrefs.SetInt(ProviderKey, (int)signedIn.Value); else PlayerPrefs.DeleteKey(ProviderKey);
        PlayerPrefs.SetInt(ExpiredKey, expired ? 1 : 0);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
