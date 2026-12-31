using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Màn đăng nhập (task 71), theo prototype docs/menu-ui/prototype/login. Nằm trên scene Menu: nút của Menu mờ đi, phòng
/// bida ở lại làm nền. Logo trượt lên giữa, form trượt xuống từ sau logo, mép trên form ngang giữa logo. Đăng nhập xong
/// hoặc chọn chơi khách thì form rút lên, logo bay về góc Menu.
///
/// Mở từ <see cref="LogoIntro"/> khi mở app, từ nút Đấu hạng và từ Cài đặt. Prefab trong Resources nên không sửa scene Menu.
/// </summary>
public class LoginScreen : MonoBehaviour
{
    enum Phase { Entering, Idle, Leaving }
    enum Message { None, Cancelled, Failed, Expired }

    const string PrefabPath = "Account/Login";
    const string PrivacyUrl = "https://carom3cushion.web.app/privacy";
    const float MaxStep = 0.05f;

    // Tâm logo cao hơn tâm màn 315 (cách mép trên khung 1080 là 225), cũng là mép trên của form.
    static readonly Vector2 LogoCenter = new Vector2(0f, 315f);
    const float LogoScale = 0.56f;

    // Giây.
    const float FlySeconds = 0.5f, DropDelay = 0.4f, DropSeconds = 0.5f, EnterSeconds = DropDelay + DropSeconds;
    const float LiftSeconds = 0.25f, FlyBackDelay = 0.15f, LeaveSeconds = FlyBackDelay + FlySeconds;
    const float MenuFade = 0.2f;

    const float FormHeight = 700f, MessageSpace = 100f;

    [SerializeField] CanvasGroup dim;
    [SerializeField] RectTransform logo;
    [SerializeField] RectTransform form;
    [SerializeField] CanvasGroup formGroup;
    [Tooltip("Các nút, dời xuống khi có dòng báo")]
    [SerializeField] RectTransform buttons;
    [SerializeField] GameObject busy;
    [SerializeField] GameObject message;
    [SerializeField] Image messageLine, messageFill;
    [SerializeField] TextMeshProUGUI messageLabel;
    [SerializeField] Color noteLine, noteFill, errorLine, errorFill;

    static LoginScreen screen;

    Canvas canvas;
    Image menuLogo;
    CanvasGroup menu;
    Vector2 fromCenter;
    float fromScale;
    bool fromMenu, waiting;
    Phase phase;
    float time, waited;

    public static bool IsOpen => screen != null;

    /// <summary>Mở từ Menu: logo bay lên từ góc Menu.</summary>
    public static void Open()
    {
        if (!Create()) return;
        screen.fromMenu = true;
        screen.MenuPose(out screen.fromCenter, out screen.fromScale);
        screen.Pose();
    }

    /// <summary>Mở từ màn logo: logo đang đứng ở <paramref name="center"/> (tính từ tâm màn), cỡ <paramref name="scale"/>.</summary>
    public static bool Open(Vector2 center, float scale)
    {
        if (!Create()) return false;
        screen.fromCenter = center;
        screen.fromScale = scale;
        screen.menu.alpha = 0f;
        screen.Pose();
        return true;
    }

    static bool Create()
    {
        if (IsOpen || !AccountClient.Available) return false;
        Image found = LogoIntro.FindMenuLogo();
        var prefab = Resources.Load<GameObject>(PrefabPath);
        if (found == null || prefab == null)
        {
            Debug.LogError("LoginScreen: thiếu SafeArea/Logo trong scene hoặc Resources/" + PrefabPath + " (chạy Carom/Tài khoản/Dựng giao diện).");
            return false;
        }
        screen = Instantiate(prefab).GetComponent<LoginScreen>();
        screen.name = "Login";
        screen.Begin(found);
        return true;
    }

    void Begin(Image found)
    {
        canvas = GetComponent<Canvas>();
        Canvas.ForceUpdateCanvases();
        menuLogo = found;
        GameObject area = menuLogo.transform.parent.gameObject;
        if (!area.TryGetComponent(out menu)) menu = area.AddComponent<CanvasGroup>();
        menu.interactable = menu.blocksRaycasts = false;
        ShowMessage(AccountClient.Service.IsExpired ? Message.Expired : Message.None);
        busy.SetActive(false);
    }

    void OnDestroy()
    {
        if (waiting) AccountClient.Service.CancelSignIn();
        if (menuLogo != null) menuLogo.enabled = true;
        if (menu == null) return;
        menu.alpha = 1f;
        menu.interactable = menu.blocksRaycasts = true;
    }

    // ---------------------------------------------------------------- đăng nhập

    public void OnGoogleClicked() => SignIn(AccountProvider.Google);
    public void OnFacebookClicked() => SignIn(AccountProvider.Facebook);

    void SignIn(AccountProvider provider)
    {
        if (phase != Phase.Idle || waiting) return;
        if (!AccountClient.Service.IsOnline)
        {
            AccountDialogs.ShowOffline(() => SignIn(provider));
            return;
        }
        ShowMessage(Message.None);
        waiting = true;
        waited = 0f;
        AccountClient.Service.SignIn(provider, OnSignedIn);
    }

    void OnSignedIn(SignInResult result)
    {
        waiting = false;
        ShowBusy(false);
        if (result == SignInResult.Success)
        {
            AccountClient.IsGuest = false;
            AccountDialogs.Toast(UiText.Pick("Logged in", "Đã đăng nhập"));
            Leave();
        }
        else ShowMessage(result == SignInResult.Cancelled ? Message.Cancelled : Message.Failed);
    }

    /// <summary>Gắn vào OnClick() nút "Huỷ" lúc đang đăng nhập.</summary>
    public void OnCancelClicked() => Stop(Message.Cancelled);

    void Stop(Message reason)
    {
        if (!waiting) return;
        AccountClient.Service.CancelSignIn();
        waiting = false;
        ShowBusy(false);
        ShowMessage(reason);
    }

    public void OnGuestClicked()
    {
        if (phase != Phase.Idle || waiting) return;
        AccountClient.IsGuest = true;
        Leave();
    }

    public void OnPrivacyClicked() => Application.OpenURL(PrivacyUrl);

    void ShowBusy(bool value)
    {
        if (busy.activeSelf == value) return;
        busy.SetActive(value);
        buttons.gameObject.SetActive(!value);
    }

    void ShowMessage(Message value)
    {
        bool shown = value != Message.None, error = value == Message.Failed;
        message.SetActive(shown);
        buttons.anchoredPosition = new Vector2(0f, shown ? -MessageSpace : 0f);
        form.sizeDelta = new Vector2(form.sizeDelta.x, FormHeight + (shown ? MessageSpace : 0f));
        messageLine.color = error ? errorLine : noteLine;
        messageFill.color = error ? errorFill : noteFill;
        switch (value)
        {
            case Message.Cancelled: messageLabel.text = UiText.Pick("Login cancelled", "Đã huỷ đăng nhập"); break;
            case Message.Failed: messageLabel.text = UiText.Pick("Could not log in. Try again.", "Không đăng nhập được, hãy thử lại"); break;
            case Message.Expired: messageLabel.text = UiText.Pick("Session expired. Log in again.", "Hết phiên, hãy đăng nhập lại"); break;
        }
    }

    // ---------------------------------------------------------------- chuyển động

    void Leave()
    {
        phase = Phase.Leaving;
        time = 0f;
        menuLogo.enabled = false; // logo của màn này bay về đúng chỗ đó
    }

    void Update()
    {
        if (phase != Phase.Idle)
        {
            time += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (phase == Phase.Leaving && time >= LeaveSeconds)
            {
                Destroy(gameObject);
                return;
            }
            if (phase == Phase.Entering && time >= EnterSeconds) phase = Phase.Idle;
            Pose();
        }

        if (waiting)
        {
            // Hộp chọn tài khoản còn mở thì chưa tính giờ.
            bool choosing = AccountClient.Service.IsChoosing;
            ShowBusy(!choosing);
            if (!choosing) waited += Time.unscaledDeltaTime;
            if (waited >= AccountDialogs.TimeoutSeconds) Stop(Message.Failed);
        }

        // Nút quay lại của Android (Esc trong Editor).
        if (phase != Phase.Idle || AccountDialogs.IsOpen || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (waiting) OnCancelClicked();
        else if (fromMenu) Leave();
    }

    void Pose()
    {
        formGroup.blocksRaycasts = phase == Phase.Idle;
        if (phase == Phase.Leaving)
        {
            float back = EaseInOut(Seg(time, FlyBackDelay, LeaveSeconds));
            MenuPose(out Vector2 center, out float scale);
            PlaceLogo(Vector2.Lerp(LogoCenter, center, back), Mathf.Lerp(LogoScale, scale, back));
            float lift = Seg(time, 0f, LiftSeconds);
            SlideForm(lift * lift);
            dim.alpha = 1f - back;
            menu.alpha = back;
            return;
        }
        float fly = EaseInOut(Seg(time, 0f, FlySeconds));
        PlaceLogo(Vector2.Lerp(fromCenter, LogoCenter, fly), Mathf.Lerp(fromScale, LogoScale, fly));
        SlideForm(Mathf.Pow(1f - Seg(time, DropDelay, EnterSeconds), 3f));
        dim.alpha = fly;
        if (fromMenu) menu.alpha = 1f - Seg(time, 0f, MenuFade);
    }

    void PlaceLogo(Vector2 center, float scale)
    {
        logo.anchoredPosition = center;
        logo.localScale = Vector3.one * scale;
    }

    /// <summary>0 là đúng chỗ, 1 là nấp hết sau mép trên. RectMask2D của cha cắt phần nhô lên.</summary>
    void SlideForm(float hidden) => form.anchoredPosition = new Vector2(form.anchoredPosition.x, hidden * (form.sizeDelta.y + 20f));

    void MenuPose(out Vector2 center, out float scale) => LogoIntro.MenuLogoPose(menuLogo, canvas, logo.rect.size, out center, out scale);

    static float Seg(float x, float a, float b) => Mathf.Clamp01((x - a) / (b - a));
    static float EaseInOut(float p) => p < 0.5f ? 4f * p * p * p : 1f - Mathf.Pow(2f - 2f * p, 3f) / 2f;
}
