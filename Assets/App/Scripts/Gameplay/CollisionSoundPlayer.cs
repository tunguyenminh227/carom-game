using System.Collections;
using Carom.Shared;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Phát âm thanh va chạm (bi-bi, bi-băng) đúng thời điểm trong lúc ShotPlayer đang phát một
/// cú đánh (thật hoặc xem lại), dựa theo <see cref="ShotResult.collisions"/> (đã xếp theo
/// thời gian, xem CLAUDE.md).
///
/// Độ to theo độ mạnh va chạm (<see cref="ShotCollision.strength"/>, vận tốc lao vào nhau theo
/// phương va chạm, m/s). Đo trên 400 cú ngẫu nhiên 1-7 m/s: trung vị ~0,9 m/s, 95% dưới ~4,1 m/s,
/// cả bi-bi lẫn bi-băng. Biên độ = (độ mạnh / 4)^0,6: cú khẽ 0,13 m/s nhỏ hơn cú 4 m/s khoảng
/// 18 dB nhưng vẫn nghe được. Tiếng băng nhỏ hơn tiếng bi chạm bi cùng độ mạnh.
/// </summary>
public class CollisionSoundPlayer : MonoBehaviour
{
    const string PrefKey = "Sound.CollisionEnabled";
    const string VolumeKey = "Sound.BallVolume"; // chỉnh ở màn Cài đặt (task 51), mặc định 80%

    [Header("Tham chiếu cảnh")]
    [SerializeField] ShotPlayer shotPlayer;
    [Tooltip("Vài AudioSource luân phiên nhau, để 2 tiếng va chạm gần nhau không đổi " +
        "pitch của nhau (PlayOneShot trên cùng 1 AudioSource dùng chung pitch).")]
    [SerializeField] AudioSource[] audioSources;

    [Header("Âm thanh")]
    [SerializeField] AudioClip[] ballClips;
    [SerializeField] AudioClip[] cushionClips;
    [SerializeField] Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    [Header("UI (tuỳ chọn)")]
    [Tooltip("Toggle hiện trạng thái bật/tắt đã lưu lần trước, không bắt buộc")]
    [SerializeField] Toggle uiToggle;

    // Hằng số thay cho maxStrength/minVolume cũ trong Inspector (scene đang lưu 3 và 0.2: sàn 20%
    // làm cú khẽ vẫn to, cú vừa và cú mạnh nghe gần như nhau).
    const float MaxStrength = 4f;     // từ đây trở lên là to nhất
    const float MinStrength = 0.01f;  // chạm khẽ hơn thì không phát
    const float LoudnessCurve = 0.6f;
    const float MinVolume = 0.04f;
    const float CushionGain = 0.7f;   // băng cao su êm hơn bi chạm bi

    int nextSourceIndex;

    public bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) != 0;
        set => PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
    }

    void Start()
    {
        if (uiToggle != null) uiToggle.isOn = Enabled;
    }

    void OnEnable()
    {
        if (shotPlayer == null) return;
        shotPlayer.OnShotStarted += HandleShotStarted;
        shotPlayer.OnShotEnded += StopAllCoroutines; // cú bị dừng giữa chừng thì thôi phát tiếng
    }

    void OnDisable()
    {
        if (shotPlayer == null) return;
        shotPlayer.OnShotStarted -= HandleShotStarted;
        shotPlayer.OnShotEnded -= StopAllCoroutines;
    }

    /// <summary>Gắn vào OnValueChanged() của Toggle "Âm thanh va chạm" trong UI.</summary>
    public void SetEnabled(bool value) => Enabled = value;

    /// <summary>Âm lượng chỉnh ở Cài đặt, 0..1. Chữ khen (ShotPraise) dùng chung.</summary>
    public float MasterVolume => PlayerPrefs.GetFloat(VolumeKey, 0.8f);

    void HandleShotStarted(ShotResult result)
    {
        if (!Enabled || audioSources == null || audioSources.Length == 0) return;
        StartCoroutine(PlayCollisions(result));
    }

    // Chạy song song với vòng phát hình của ShotPlayer (Animate()), cùng cách cộng dồn
    // Time.deltaTime kể từ lúc chạm cơ, nên lệch pha không đáng kể.
    IEnumerator PlayCollisions(ShotResult result)
    {
        double t = 0;
        int index = 0;

        while (index < result.collisions.Length)
        {
            if (t >= result.collisions[index].time)
            {
                if (Enabled) Play(result.collisions[index]);
                index++;
                continue;
            }

            yield return null;
            t += Time.deltaTime;
        }
    }

    void Play(ShotCollision collision)
    {
        AudioClip[] pool = collision.kind == CollisionKind.Ball ? ballClips : cushionClips;
        if (pool == null || pool.Length == 0) return;

        AudioClip clip = pool[Random.Range(0, pool.Length)];
        if (clip == null) return;

        float strength = (float)collision.strength;
        if (strength < MinStrength) return;
        float volume = Mathf.Max(MinVolume, Mathf.Pow(Mathf.Clamp01(strength / MaxStrength), LoudnessCurve));
        if (collision.kind != CollisionKind.Ball) volume *= CushionGain;

        // Luân phiên qua các AudioSource: mỗi tiếng có pitch riêng, không đổi pitch của
        // tiếng trước đang phát dở trên cùng 1 nguồn.
        AudioSource source = audioSources[nextSourceIndex];
        nextSourceIndex = (nextSourceIndex + 1) % audioSources.Length;

        float masterVolume = MasterVolume;
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(clip, volume * masterVolume);
    }
}
