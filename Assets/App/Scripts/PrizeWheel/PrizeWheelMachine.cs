using System;
using System.Collections;
using Carom.Core;
using TMPro;
using UnityEngine;

/// <summary>
/// Máy xoay thưởng trong phòng (task 63): đĩa quay, kim, nút bấm và màn hình đặt đè lên máy phi tiêu bên
/// trái. Chỉ diễn lại kết quả đã chọn sẵn, không tự bốc thưởng. Gốc prefab ở sàn sát tường, mặt trước quay
/// về −Z; code chỉ xoay các pivot, không đụng mesh bên trong.
/// </summary>
public class PrizeWheelMachine : MonoBehaviour
{
    const string VolumeKey = "Sound.BallVolume";
    const float DefaultVolume = 0.8f; // trùng SettingsPanel.DefaultBallVolume

    [Header("Pivot")]
    [SerializeField] Transform disc;
    [SerializeField] Transform pointer;
    [SerializeField] Transform button;
    [Tooltip("Hướng ấn nút, theo trục của gốc prefab")]
    [SerializeField] Vector3 pressDirection = new Vector3(0f, -0.786f, 0.618f);
    [SerializeField] float pressDepth = 0.012f;
    [Tooltip("Màu nhân lên nút khi hết lượt")]
    [SerializeField] Color lockedTint = new Color(0.3f, 0.3f, 0.3f, 1f);
    [Tooltip("Vùng chạm của nút")]
    [SerializeField] Collider buttonCollider;
    [Tooltip("Vùng chạm cả máy, để bấm thẳng vào máy từ góc menu")]
    [SerializeField] Collider bodyCollider;

    [Header("Màn hình")]
    [SerializeField] TextMeshPro titleText;
    [SerializeField] TextMeshPro detailText;

    [Tooltip("Tấm tối dần hai bên trước máy, che máy phi tiêu bên cạnh; chỉ hiện khi đứng trước máy")]
    [SerializeField] SpriteRenderer sideShade;

    [Header("Quay")]
    [SerializeField] float spinSeconds = 5.5f;
    [SerializeField] int fullTurns = 6;
    [Tooltip("Kim bị chốt đẩy lệch nhiều nhất, độ")]
    [SerializeField] float pointerKick = 24f;
    [Tooltip("Tốc độ kim bật về, độ mỗi giây")]
    [SerializeField] float pointerReturn = 420f;

    [Header("Âm thanh")]
    [SerializeField] AudioClip tickClip;
    [Tooltip("Tiếng khi đĩa dừng, theo tier từ Common đến Legend")]
    [SerializeField] AudioClip[] winClips;

    AudioSource source;
    Vector3 buttonRest;
    bool locked;
    bool pressing;
    float angle;
    float kick;
    Vector3 titleHome;

    public bool IsSpinning { get; private set; }

    void Awake()
    {
        RememberHome();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    bool homeKnown;

    /// <summary>PrizeWheelPanel có thể gọi trước Awake của máy (tuỳ thứ tự trong scene), nên hàm nào dời chữ hay nút cũng gọi hàm này trước.</summary>
    void RememberHome()
    {
        if (homeKnown) return;
        homeKnown = true;
        if (titleText != null) titleHome = titleText.transform.localPosition;
        if (button != null) buttonRest = button.localPosition;
    }

    /// <summary>Hai dòng chữ trên màn hình máy. Để trống <paramref name="detail"/> thì dòng đầu nằm giữa màn hình.</summary>
    public void SetScreen(string title, string detail)
    {
        RememberHome();
        if (titleText != null && titleText.text != title) titleText.text = title;
        if (detailText != null && detailText.text != detail) detailText.text = detail;
        if (titleText != null && detailText != null)
            titleText.transform.localPosition = detail.Length > 0 ? titleHome : (titleHome + detailText.transform.localPosition) / 2f;
    }

    /// <summary>Làm tối hai bên máy, 0 là không, 1 là hết cỡ.</summary>
    public void SetFocus(float amount)
    {
        if (sideShade == null) return;
        sideShade.enabled = amount > 0f;
        sideShade.color = new Color(1f, 1f, 1f, amount);
    }

    /// <summary>Hết lượt: nút nằm lún và tối đi. Có lượt: nút nổi và đỏ sáng.</summary>
    public void SetLocked(bool value)
    {
        RememberHome();
        if (locked == value || button == null) return;
        locked = value;
        if (!pressing) button.localPosition = ButtonHome;
        var tint = new MaterialPropertyBlock();
        if (locked)
        {
            tint.SetColor("_BaseColor", lockedTint);
            tint.SetColor("_EmissionColor", Color.black);
        }
        button.GetComponentInChildren<Renderer>().SetPropertyBlock(locked ? tint : null);
    }

    /// <summary>Chỗ nghỉ của nút; khi khoá thì lún 70% quãng ấn.</summary>
    Vector3 ButtonHome => buttonRest + pressDirection.normalized * (locked ? pressDepth * 0.7f : 0f);

    public bool HitsButton(Ray ray) => buttonCollider != null && buttonCollider.Raycast(ray, out _, 20f);
    public Vector3 ButtonPosition => buttonCollider != null ? buttonCollider.bounds.center : transform.position;
    public bool HitsBody(Ray ray) => bodyCollider != null && bodyCollider.Raycast(ray, out _, 20f);

    /// <summary>Đặt đĩa đứng yên ở một ô, không quay.</summary>
    public void ShowSector(int sector)
    {
        if (!IsSpinning) SetAngle((float)(sector * PrizeWheelMotion.SectorAngle));
    }

    /// <summary>Ấn nút rồi quay đĩa tới <paramref name="sector"/>, dừng hẳn thì gọi <paramref name="done"/>.</summary>
    public void Spin(int sector, Action done)
    {
        if (IsSpinning) return;
        IsSpinning = true;
        StartCoroutine(SpinRoutine(sector, done));
    }

    /// <summary>Nút lún rồi bật lên, dùng cả khi hết lượt.</summary>
    public void PressButton()
    {
        if (button != null && !pressing) StartCoroutine(PressRoutine());
        Play(tickClip, 0.55f, 0.8f);
    }

    void OnDisable()
    {
        // Object bị tắt thì coroutine chết theo: không để máy kẹt ở trạng thái đang quay.
        IsSpinning = false;
        pressing = false;
        if (button != null && buttonRest != Vector3.zero) button.localPosition = ButtonHome;
    }

    IEnumerator PressRoutine()
    {
        const float seconds = 0.28f;
        pressing = true;
        Vector3 from = button.localPosition, bottom = buttonRest + pressDirection.normalized * pressDepth;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds * 2f;
            button.localPosition = k < 1f ? Vector3.Lerp(from, bottom, k) : Vector3.Lerp(bottom, ButtonHome, k - 1f);
            yield return null;
        }
        pressing = false;
        button.localPosition = ButtonHome;
    }

    IEnumerator SpinRoutine(int sector, Action done)
    {
        PressButton();
        double start = angle;
        // Lệch giữa ô một chút cho tự nhiên; giới hạn trong Core để kim không đè lên chốt.
        double offset = UnityEngine.Random.Range(-(float)PrizeWheelMotion.MaxOffset, (float)PrizeWheelMotion.MaxOffset);
        double stop = PrizeWheelMotion.StopAngle(start, sector, offset, fullTurns);
        for (float t = 0f; t < spinSeconds; t += Time.deltaTime)
        {
            Turn((float)(start + (stop - start) * PrizeWheelMotion.Progress(t / spinSeconds)));
            yield return null;
        }
        Turn((float)stop);
        while (kick > 0f) { Turn(angle); yield return null; }
        SetAngle((float)(sector * PrizeWheelMotion.SectorAngle + offset)); // giữ góc nhỏ, khỏi mất độ chính xác

        int tier = (int)PrizeWheelRules.Sectors[sector];
        if (winClips != null && tier < winClips.Length) Play(winClips[tier], 0.8f, 1f);
        IsSpinning = false;
        done?.Invoke();
    }

    /// <summary>Quay tới góc mới; chốt đi qua kim thì kim lệch và kêu tách.</summary>
    void Turn(float next)
    {
        // Chốt nằm ở ranh giới ô. Đĩa quay theo chiều kim nên chốt đi từ trái sang phải dưới kim:
        // chạm ở −2°, trượt khỏi kim ở +3°.
        const float touch = -2f, release = 3f, step = (float)PrizeWheelMotion.SectorAngle;
        float passedBefore = (step / 2f - angle - release) / step, passedAfter = (step / 2f - next - release) / step;
        if (Mathf.FloorToInt(passedBefore) != Mathf.FloorToInt(passedAfter)) Play(tickClip, 0.35f, 1.5f);

        // Vị trí chốt gần kim nhất, độ, dương là bên phải kim.
        float peg = Mathf.Repeat(step - next, step) - step / 2f;
        float push = peg > touch && peg < release ? (peg - touch) / (release - touch) * pointerKick : 0f;
        // Quay nhanh thì mỗi khung hình đi qua cả chốt: vẫn cho kim rung.
        if (Mathf.Abs(next - angle) > step * 0.5f) push = Mathf.Max(push, pointerKick * 0.7f);
        kick = Mathf.Max(push, kick - pointerReturn * Time.deltaTime);
        SetAngle(next);
    }

    void SetAngle(float value)
    {
        angle = value;
        if (disc != null) disc.localRotation = Quaternion.Euler(0f, 0f, value);
        if (pointer != null) pointer.localRotation = Quaternion.Euler(0f, 0f, kick);
    }

    void Play(AudioClip clip, float gain, float pitch)
    {
        if (clip == null || source == null) return;
        float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume)) * gain;
        if (volume <= 0f) return;
        source.pitch = pitch;
        source.PlayOneShot(clip, volume);
    }
}
