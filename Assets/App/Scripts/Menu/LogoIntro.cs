using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Màn logo lúc mở app (task 70), sống trong scene <c>Logo</c>, scene đầu tiên của build. Về Menu từ
/// trận hay từ nền không qua scene này nên không hiện lại.
///
/// Theo prototype ở docs/menu-ui/prototype/logo-dau-game: bi trắng và bi đỏ lăn vào chạm bi vàng (một
/// tiếng bi), bảng logo bật ra, bi nảy lên đỉnh bảng, vệt sáng quét qua. Menu tải ngầm trong lúc đó. Tải
/// xong thì logo bay về đúng chỗ logo của Menu, nền mờ dần. Chạm để bỏ qua. Menu chưa tải xong thì
/// logo đứng yên và hiện thanh tải. Chưa đăng nhập (task 71) thì logo không bay về Menu mà giao cho <see cref="LoginScreen"/>,
/// nền thảm mờ đi để lộ phòng bida. Thời gian viết theo bản 2 giây, co giãn theo <see cref="duration"/>.
/// </summary>
public class LogoIntro : MonoBehaviour
{
    // Cùng key với SettingsPanel ("Tiếng bi").
    const string VolumeKey = "Sound.BallVolume";
    const float DefaultVolume = 0.8f;

    const float BaseDuration = 2f;
    const float HitTime = 0.5f;        // giây (bản 2 giây) lúc bi chạm nhau
    const float MaxStep = 0.05f;       // khung hình đầu rất dài, không để nó nuốt mất phần bi lăn
    const float BallRadius = 49.6f;    // bán kính bi trong ảnh logo
    const float BallScale = 1.45f;     // bi to hơn lúc còn lăn
    const float BallRollY = -20f;
    const float CueAngle = 25.278f;    // độ, góc cây cơ trong logo
    const float LoginFadeSeconds = 0.6f; // nền thảm mờ đi khi sang màn đăng nhập
    const int SettleFrames = 3;        // chờ Menu vẽ vài khung hình rồi mới mở màn

    [Tooltip("Giây từ lúc bắt đầu tới lúc logo bay về Menu")]
    [SerializeField] float duration = 2f;
    [SerializeField] float exitSeconds = 0.5f;
    [Tooltip("Khi người chơi chạm để bỏ qua")]
    [SerializeField] float skipExitSeconds = 0.3f;
    [Tooltip("Tỉ lệ logo khi đứng giữa màn")]
    [SerializeField] float holdScale = 0.95f;
    [SerializeField] AudioClip hitClip;

    [Header("Nền")]
    [SerializeField] CanvasGroup background;
    [SerializeField] RawImage carpet;
    [SerializeField] float carpetTile = 750f;
    [SerializeField] RawImage backdrop;
    [SerializeField] RectTransform particleLayer;
    [Tooltip("Màu trùng ảnh nền Android hiện lúc mở app, mờ dần để lộ thảm")]
    [SerializeField] Image cover;
    [SerializeField] RawImage flash;
    [SerializeField] CanvasGroup progressGroup;
    [SerializeField] Slider progressBar;

    [Header("Logo")]
    [SerializeField] RectTransform logoRoot;
    [Tooltip("Logo nguyên tấm, giống hệt logo ở Menu. Dùng lúc bay về Menu và lúc bỏ qua")]
    [SerializeField] Image wholeLogo;
    [SerializeField] GameObject layers;
    [SerializeField] Image cueLeft, cueRight, plate, letters, ribbon;
    [Tooltip("Trắng, vàng, đỏ. Vị trí trong scene là chỗ đậu trên logo")]
    [SerializeField] Image[] balls;
    [SerializeField] GameObject shineMask;
    [SerializeField] RectTransform shine;

    Vector2[] ballSeats;
    Vector2 cueLeftSeat, cueRightSeat, logoCenter;
    Canvas canvas;
    GoldDust dust;
    Texture2D backdropTexture, flashTexture;
    AudioSource source;
    AsyncOperation loading;
    Image menuLogo;
    float time;
    bool hitPlayed, skipped;

    void Awake()
    {
        canvas = GetComponent<Canvas>();
        DontDestroyOnLoad(gameObject); // còn phủ lên Menu trong lúc chuyển
        ballSeats = Array.ConvertAll(balls, b => b.rectTransform.anchoredPosition);
        cueLeftSeat = cueLeft.rectTransform.anchoredPosition;
        cueRightSeat = cueRight.rectTransform.anchoredPosition;
        logoCenter = logoRoot.anchoredPosition;
        logoRoot.localScale = Vector3.one * holdScale;
        wholeLogo.enabled = false;
        progressGroup.alpha = 0f;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    IEnumerator Start()
    {
        Canvas.ForceUpdateCanvases();
        LoungeBackdrop.FitCarpet(carpet, carpetTile);
        backdropTexture = LoungeBackdrop.CreateTexture();
        backdrop.texture = backdropTexture;
        backdrop.color = Color.white;
        flashTexture = GoldDust.MakeDotTexture(64);
        flash.texture = flashTexture;
        dust = new GoldDust(particleLayer, 22);
        Pose(0f);
        yield return null; // hiện khung hình đầu rồi mới bắt đầu tải

        loading = SceneManager.LoadSceneAsync(SceneFlow.MenuScene);
        loading.allowSceneActivation = false;

        // progress dừng ở 0.9 khi scene đã tải xong và chờ kích hoạt.
        while (loading.progress < 0.9f || (!skipped && time < duration))
        {
            yield return null;
            Step();
        }

        // Kích hoạt scene làm khựng một nhịp, nên chỉ làm khi logo đã đứng yên.
        ShowWholeLogo();
        yield return null;
        loading.allowSceneActivation = true;
        while (!loading.isDone) yield return null;
        bool login = AccountClient.NeedsLogin && LoginScreen.Open(logoCenter, holdScale);
        if (login) logoRoot.gameObject.SetActive(false); // màn đăng nhập vẽ tiếp logo ở đúng chỗ này
        else
        {
            // Không thấy thì logo chỉ mờ dần tại chỗ.
            menuLogo = FindMenuLogo();
            if (menuLogo != null) menuLogo.enabled = false;
        }
        for (int i = 0; i < SettleFrames; i++) yield return null;

        if (login) yield return FadeToRoom();
        else yield return Exit(skipped ? skipExitSeconds : exitSeconds);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (menuLogo != null) menuLogo.enabled = true;
        dust?.Dispose();
        if (backdropTexture != null) Destroy(backdropTexture);
        if (flashTexture != null) Destroy(flashTexture);
    }

    void Step()
    {
        time += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
        var pointer = Pointer.current;
        if (!skipped && pointer != null && pointer.press.wasPressedThisFrame)
        {
            skipped = true;
            ShowWholeLogo();
        }
        Pose(time);
        ShowProgress();
    }

    void ShowWholeLogo()
    {
        wholeLogo.enabled = true;
        layers.SetActive(false);
        shineMask.SetActive(false);
        flash.enabled = false;
        logoRoot.anchoredPosition = logoCenter;
    }

    // Chỉ hiện khi logo đã xong (hoặc bị bỏ qua) mà Menu vẫn chưa tải xong.
    void ShowProgress()
    {
        progressBar.value = Mathf.Clamp01(loading.progress / 0.9f);
        bool waiting = loading.progress < 0.9f && (skipped || time > duration + 0.15f);
        progressGroup.alpha = Mathf.MoveTowards(progressGroup.alpha, waiting ? 1f : 0f, Time.unscaledDeltaTime / 0.3f);
    }

    // ---------- Chuyển sang Menu ----------

    /// <summary>Logo của Menu, null nếu không thấy. Tìm theo tên để không phải sửa scene Menu.</summary>
    public static Image FindMenuLogo()
    {
        foreach (SafeArea area in FindObjectsByType<SafeArea>(FindObjectsInactive.Exclude))
        {
            Transform found = area.transform.Find("Logo");
            if (found != null && found.TryGetComponent(out Image image)) return image;
        }
        Debug.LogWarning("LogoIntro: không thấy SafeArea/Logo trong scene Menu.");
        return null;
    }

    IEnumerator FadeToRoom()
    {
        float fromProgress = progressGroup.alpha;
        for (float t = 0f; t < LoginFadeSeconds;)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            time += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            float left = 1f - Mathf.SmoothStep(0f, 1f, t / LoginFadeSeconds);
            dust.Animate(time);
            background.alpha = left;
            progressGroup.alpha = fromProgress * left;
            yield return null;
        }
    }

    IEnumerator Exit(float seconds)
    {
        float fromProgress = progressGroup.alpha;
        for (float t = 0f; t < seconds;)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            time += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            float p = Mathf.Clamp01(t / seconds);
            float e = p < 0.5f ? 4f * p * p * p : 1f - Mathf.Pow(2f - 2f * p, 3f) / 2f;
            dust.Animate(time);
            background.alpha = 1f - e;
            progressGroup.alpha = fromProgress * (1f - e);
            if (menuLogo != null)
            {
                MenuLogoPose(menuLogo, canvas, wholeLogo.rectTransform.rect.size, out Vector2 center, out float scale);
                logoRoot.anchoredPosition = Vector2.Lerp(logoCenter, center, e);
                logoRoot.localScale = Vector3.one * Mathf.Lerp(holdScale, scale, e);
            }
            else wholeLogo.color = new Color(1f, 1f, 1f, 1f - e);
            yield return null;
        }
    }

    /// <summary>Tâm (tính từ tâm màn) và tỉ lệ để logo cỡ <paramref name="full"/> trên <paramref name="canvas"/> nằm trùng logo của
    /// Menu. Cả hai Canvas đều Screen Space - Overlay.</summary>
    public static void MenuLogoPose(Image menuLogo, Canvas canvas, Vector2 full, out Vector2 center, out float scale)
    {
        RectTransform rect = menuLogo.rectTransform;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = corners[0], max = corners[2];
        Vector2 screenCenter = new Vector2(Screen.width, Screen.height) * 0.5f;
        center = ((min + max) * 0.5f - screenCenter) / canvas.scaleFactor;
        Vector2 size = (max - min) / canvas.scaleFactor;
        scale = Mathf.Min(size.x / full.x, size.y / full.y); // logo Menu bật Preserve Aspect
    }

    // ---------- Chuyển động ----------

    void Pose(float t)
    {
        dust.Animate(t);
        SetAlpha(cover, 1f - Seg(t, 0f, 0.25f));
        if (skipped) return;

        float u = t / duration * BaseDuration;
        if (!hitPlayed && u >= HitTime)
        {
            hitPlayed = true;
            float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
            if (hitClip != null && volume > 0f) source.PlayOneShot(hitClip, volume);
        }

        // Hai cây cơ trượt vào theo chiều của chúng.
        float cueAway = 620f * (1f - EaseOut(Seg(u, 0.62f, 1.02f)));
        float rad = CueAngle * Mathf.Deg2Rad;
        var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        cueLeft.rectTransform.anchoredPosition = cueLeftSeat + new Vector2(-dir.x, dir.y) * cueAway;
        cueRight.rectTransform.anchoredPosition = cueRightSeat + dir * cueAway;
        SetAlpha(cueLeft, Seg(u, 0.62f, 0.75f));
        SetAlpha(cueRight, Seg(u, 0.62f, 0.75f));

        float open = Seg(u, HitTime, 0.92f);
        plate.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.25f, 1f, EaseOutBack(open));
        SetAlpha(plate, Seg(u, HitTime, 0.58f));

        PoseBalls(u);

        letters.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.45f, 1f, EaseOut(Seg(u, 0.78f, 1.02f)));
        SetAlpha(letters, Seg(u, 0.78f, 0.88f));

        ribbon.rectTransform.localScale = new Vector3(Mathf.Max(0.02f, EaseOutBack(Seg(u, 0.98f, 1.22f))), 1f, 1f);
        SetAlpha(ribbon, Seg(u, 0.98f, 1.04f));

        // Rung nhẹ khi dải ruy băng bung ra.
        float shake = u > 0.98f && u < 1.2f ? Mathf.Sin(u * 90f) * 7f * (1f - Seg(u, 0.98f, 1.2f)) : 0f;
        logoRoot.anchoredPosition = logoCenter + new Vector2(0f, shake);

        // Quầng sáng lúc bi chạm nhau.
        float glow = Seg(u, HitTime, 0.95f);
        flash.enabled = glow > 0f && glow < 1f;
        flash.rectTransform.sizeDelta = Vector2.one * (2f * Mathf.Lerp(120f, 1000f, EaseOut(glow)));
        flash.color = new Color(1f, 226f / 255f, 150f / 255f, 0.7f * (1f - glow));

        // Vệt sáng quét ngang, lặp lại nếu còn phải chờ Menu.
        float sweep = u < 1.8f ? Seg(u, 1.25f, 1.7f) : Seg(Mathf.Repeat(u - 1.8f, 2.4f), 1.4f, 1.9f);
        bool shining = sweep > 0f && sweep < 1f;
        if (shineMask.activeSelf != shining) shineMask.SetActive(shining);
        shine.anchoredPosition = new Vector2(Mathf.Lerp(-950f, 950f, sweep), 0f);
    }

    void PoseBalls(float u)
    {
        float fly = Seg(u, HitTime, 0.95f), rise = EaseOut(fly), hop = Mathf.Sin(fly * Mathf.PI);
        float touch = 2f * BallRadius * BallScale;
        float halfScreen = ((RectTransform)transform).rect.width * 0.5f / holdScale;
        for (int i = 0; i < balls.Length; i++)
        {
            float side = i - 1; // trắng bên trái, vàng ở giữa, đỏ bên phải
            RectTransform rect = balls[i].rectTransform;
            if (u < HitTime)
            {
                float start = halfScreen + BallRadius * BallScale; // vừa khuất mép màn
                float x = side * Mathf.Lerp(start, touch, 1f - Mathf.Pow(1f - Seg(u, 0f, HitTime), 1.6f));
                rect.anchoredPosition = new Vector2(x, BallRollY);
                rect.localScale = Vector3.one * (BallScale * (side == 0f ? Mathf.Lerp(0.6f, 1f, EaseOut(Seg(u, 0f, 0.25f))) : 1f));
                SetAlpha(balls[i], side == 0f ? Seg(u, 0f, 0.12f) : 1f);
            }
            else
            {
                Vector2 from = new Vector2(side * touch, BallRollY);
                rect.anchoredPosition = Vector2.Lerp(from, ballSeats[i], rise) + new Vector2(side * 70f, 110f) * hop;
                rect.localScale = Vector3.one * Mathf.Lerp(BallScale, 1f, rise);
                SetAlpha(balls[i], 1f);
            }
        }
    }

    static float Seg(float x, float a, float b) => Mathf.Clamp01((x - a) / (b - a));
    static float EaseOut(float p) => 1f - Mathf.Pow(1f - p, 3f);

    static float EaseOutBack(float p)
    {
        const float c = 1.6f;
        return 1f + (c + 1f) * Mathf.Pow(p - 1f, 3f) + c * Mathf.Pow(p - 1f, 2f);
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}
