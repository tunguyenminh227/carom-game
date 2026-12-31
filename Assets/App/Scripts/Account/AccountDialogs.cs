using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Các hộp thoại về tài khoản và dòng báo ngắn (task 71), theo prototype docs/menu-ui/prototype/login. Prefab trong
/// Resources, tự tạo khi cần và nằm trên mọi màn khác.
/// </summary>
public class AccountDialogs : MonoBehaviour
{
    enum View { None, Offline, LogOut, Delete, Deleting, DeleteFailed, FakePicker }

    const string PrefabPath = "Account/AccountDialogs";
    /// <summary>Server không trả lời quá mức này thì coi là hỏng, không để quay mãi.</summary>
    public const float TimeoutSeconds = 15f;
    const float ToastSeconds = 4f, ToastFade = 0.25f;

    [SerializeField] GameObject dim;
    [Tooltip("Theo thứ tự của View, bỏ None")]
    [SerializeField] GameObject[] views;
    [SerializeField] TextMeshProUGUI deleteLabel;
    [SerializeField] CanvasGroup toast;
    [SerializeField] TextMeshProUGUI toastLabel;

    static AccountDialogs instance;
    static int closedFrame = -1;

    View view;
    Action confirmed;
    Action<SignInResult> picked;
    bool armed;
    float waited, toastTime = ToastSeconds;

    /// <summary>Có hộp đang mở, hoặc vừa đóng trong khung hình này: màn phía dưới không nhận nút quay lại.</summary>
    public static bool IsOpen => (instance != null && instance.view != View.None) || Time.frameCount == closedFrame;

    static AccountDialogs Get()
    {
        if (instance == null)
        {
            instance = Instantiate(Resources.Load<GameObject>(PrefabPath)).GetComponent<AccountDialogs>();
            instance.name = "AccountDialogs";
        }
        return instance;
    }

    void Awake()
    {
        Show(View.None);
        toast.alpha = 0f;
    }

    public static void ShowOffline(Action retry) => Get().Ask(View.Offline, retry);

    /// <summary>Hỏi rồi đăng xuất. <paramref name="done"/> chỉ gọi khi đã đăng xuất.</summary>
    public static void ShowLogOut(Action done) => Get().Ask(View.LogOut, done);

    /// <summary>Hỏi rồi xoá tài khoản. <paramref name="done"/> chỉ gọi khi server đã xoá xong.</summary>
    public static void ShowDelete(Action done) => Get().Ask(View.Delete, done);

    /// <summary>Thay cho hộp chọn tài khoản của Google hoặc Facebook, chỉ <see cref="FakeAccountService"/> dùng.</summary>
    public static void ShowFakePicker(Action<SignInResult> done)
    {
        Get().picked = done;
        instance.Show(View.FakePicker);
    }

    public static void Toast(string text)
    {
        Get().toastLabel.text = text;
        instance.toastTime = 0f;
    }

    void Ask(View next, Action onConfirmed)
    {
        confirmed = onConfirmed;
        Show(next);
    }

    void Show(View next)
    {
        if (view != View.None && next == View.None) closedFrame = Time.frameCount;
        view = next;
        dim.SetActive(view != View.None);
        for (int i = 0; i < views.Length; i++) views[i].SetActive((int)view == i + 1);
        SetArmed(false);
    }

    void SetArmed(bool value)
    {
        armed = value;
        deleteLabel.text = armed ? UiText.Pick("Tap Again to Delete", "Bấm lần nữa để xoá") : UiText.Pick("Delete Account", "Xoá tài khoản");
    }

    void Update()
    {
        if (toastTime < ToastSeconds)
        {
            toastTime += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            toast.alpha = Mathf.Min(toastTime / ToastFade, (ToastSeconds - toastTime) / ToastFade);
        }

        if (view == View.Deleting)
        {
            waited += Time.unscaledDeltaTime;
            if (waited >= TimeoutSeconds) Show(View.DeleteFailed);
        }
        else if (view != View.None && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnCloseClicked();
    }

    /// <summary>Gắn vào OnClick() nút "Đóng", "Huỷ", "Giữ tài khoản" và nút quay lại của Android.</summary>
    public void OnCloseClicked()
    {
        if (view == View.FakePicker) Pick(SignInResult.Cancelled);
        else Show(View.None);
    }

    /// <summary>Gắn vào OnClick() nút "Thử lại" khi không có mạng.</summary>
    public void OnRetryClicked()
    {
        Show(View.None);
        confirmed?.Invoke();
    }

    public void OnLogOutClicked()
    {
        Show(View.None);
        AccountClient.Service.SignOut();
        confirmed?.Invoke();
    }

    /// <summary>Nút đỏ: lần đầu chỉ đổi chữ, lần thứ hai mới xoá. Nút "Thử lại" gọi <see cref="StartDelete"/>.</summary>
    public void OnDeleteClicked()
    {
        if (armed) StartDelete();
        else SetArmed(true);
    }

    public void StartDelete()
    {
        waited = 0f;
        Show(View.Deleting);
        AccountClient.Service.DeleteAccount(OnDeleted);
    }

    void OnDeleted(bool deleted)
    {
        // Trả lời trễ sau khi đã báo hỏng: xoá xong thì vẫn đóng hộp và báo đúng, hỏng thì đang báo hỏng rồi.
        bool asking = view == View.Deleting || view == View.DeleteFailed;
        if (deleted)
        {
            if (asking) Show(View.None);
            Toast(UiText.Pick("Account deleted", "Đã xoá tài khoản"));
            confirmed?.Invoke();
        }
        else if (asking) Show(View.DeleteFailed);
    }

    public void OnPickClicked() => Pick(SignInResult.Success);
    public void OnPickErrorClicked() => Pick(SignInResult.Failed);

    void Pick(SignInResult result)
    {
        Show(View.None);
        picked?.Invoke(result);
    }
}
