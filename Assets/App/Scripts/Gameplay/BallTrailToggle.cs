using Carom.Shared;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bật/tắt vệt bi (TrailRenderer trên mỗi bi) khi ShotPlayer đang phát một cú đánh (thật
/// hoặc xem lại). Bật/tắt độc lập với âm thanh va chạm (<see cref="CollisionSoundPlayer"/>).
/// </summary>
public class BallTrailToggle : MonoBehaviour
{
    const string PrefKey = "Trail.Enabled";

    [Header("Tham chiếu cảnh")]
    [SerializeField] ShotPlayer shotPlayer;
    [SerializeField] TrailRenderer[] trails;

    [Header("UI (tuỳ chọn)")]
    [Tooltip("Toggle hiện trạng thái bật/tắt đã lưu lần trước, không bắt buộc")]
    [SerializeField] Toggle uiToggle;

    [Header("Giao diện vệt bi")]
    [Tooltip("Độ rộng vệt lúc mới vẽ, mét")]
    [SerializeField] float trailStartWidth = 0.02f;
    [Tooltip("Độ rộng vệt lúc sắp biến mất, mét")]
    [SerializeField] float trailEndWidth = 0.005f;
    [SerializeField] Color trailStartColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] Color trailEndColor = new Color(1f, 1f, 1f, 0f);

    public bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) != 0;
        set => PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
    }

    void Awake()
    {
        ApplyTrailStyle();
    }

    void Start()
    {
        if (uiToggle != null) uiToggle.isOn = Enabled;
    }

    void ApplyTrailStyle()
    {
        if (trails == null) return;
        foreach (TrailRenderer trail in trails)
        {
            if (trail == null) continue;
            trail.startWidth = trailStartWidth;
            trail.endWidth = trailEndWidth;
            trail.startColor = trailStartColor;
            trail.endColor = trailEndColor;
        }
    }

    void OnEnable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted += HandleShotStarted;
            shotPlayer.OnShotEnded += HandleShotEnded;
        }
    }

    void OnDisable()
    {
        if (shotPlayer != null)
        {
            shotPlayer.OnShotStarted -= HandleShotStarted;
            shotPlayer.OnShotEnded -= HandleShotEnded;
        }
    }

    /// <summary>Gắn vào OnValueChanged() của Toggle "Vệt bi" trong UI.</summary>
    public void SetEnabled(bool value)
    {
        Enabled = value;
        if (!value) ClearTrails();
    }

    void HandleShotStarted(ShotResult _) => SetEmitting(Enabled);

    void HandleShotEnded()
    {
        SetEmitting(false);
        ClearTrails();
    }

    void SetEmitting(bool value)
    {
        if (trails == null) return;
        foreach (TrailRenderer trail in trails)
        {
            if (trail != null) trail.emitting = value;
        }
    }

    void ClearTrails()
    {
        if (trails == null) return;
        foreach (TrailRenderer trail in trails)
        {
            if (trail != null) trail.Clear();
        }
    }
}
