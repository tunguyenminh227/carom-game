using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nhạc nền quán bida (task 44): jazz cổ như phát từ loa trong quán, tự tổng hợp bằng
/// <c>tools/sfx/ambience.py</c> (không vướng giấy phép). Hai bản lặp liền:
/// Menu dùng bản swing 120 bpm, bàn chơi dùng bản chậm 85 bpm, thưa, không vibraphone, không
/// ride, để người chơi tập trung. Màn Loading giữ bản đang phát; sang scene mới thì chuyển mờ dần.
///
/// Tự tạo khi game chạy và sống qua mọi scene, nên không phải sửa scene nào. Âm lượng theo thanh
/// "Nhạc nền" trong Cài đặt (key <c>Sound.MusicVolume</c>, xem <see cref="SettingsPanel"/>), tách
/// hẳn khỏi "Tiếng bi" (<c>Sound.BallVolume</c>). Kéo về 0% là tắt hẳn.
/// </summary>
public class HallAmbience : MonoBehaviour
{
    const string MenuClipPath = "Audio/hall_ambience_01";
    const string TableClipPath = "Audio/hall_jazz_table_01";
    const string VolumeKey = "Sound.MusicVolume";
    const float DefaultVolume = 0.4f; // trùng SettingsPanel.DefaultMusicVolume

    // Thanh 100% ứng với mức này. File ở khoảng -24 dBFS RMS, nhân thêm 0.5 để nhạc luôn nhỏ hơn
    // tiếng bi (tiếng bi được normalize, phát tới 0.8).
    const float MaxGain = 0.5f;
    const float FadeSeconds = 2f;

    static HallAmbience instance;

    // Hai nguồn để chuyển bản mờ dần: current to dần, previous nhỏ dần rồi dừng.
    AudioSource current;
    AudioSource previous;
    AudioClip menuClip;
    AudioClip tableClip;
    float targetVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateOnStartup()
    {
        if (instance != null) return;
        var go = new GameObject("HallAmbience");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HallAmbience>();
        instance.Init();
    }

    /// <summary>Gọi từ Cài đặt khi kéo thanh "Nhạc nền", 0..1. Giá trị đã được lưu ở đó.</summary>
    public static void SetVolume(float value)
    {
        if (instance != null) instance.ApplyVolume(value);
    }

    void Init()
    {
        current = CreateSource();
        previous = CreateSource();
        targetVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume)) * MaxGain;

        SceneManager.activeSceneChanged += OnSceneChanged;
        SwitchTo(ClipFor(SceneManager.GetActiveScene()));
    }

    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneChanged;
    }

    AudioSource CreateSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f; // nền 2D, không theo vị trí camera
        source.priority = 200;    // nhường kênh cho tiếng bi khi thiếu voice
        source.volume = 0f;
        return source;
    }

    void LoadClips()
    {
        if (menuClip == null) menuClip = Resources.Load<AudioClip>(MenuClipPath);
        if (tableClip == null) tableClip = Resources.Load<AudioClip>(TableClipPath);
        if (menuClip == null) Debug.LogWarning("HallAmbience: không thấy Resources/" + MenuClipPath);
        if (tableClip == null) Debug.LogWarning("HallAmbience: không thấy Resources/" + TableClipPath);
    }

    AudioClip ClipFor(Scene scene)
    {
        // Màn logo (task 70) chỉ có một tiếng bi chạm, nhạc bắt đầu từ Menu. Cũng chưa tải nhạc ở
        // đây, để khung hình đầu tiên của app hiện sớm.
        if (scene.name == SceneFlow.LogoScene) return null;
        if (menuClip == null || tableClip == null) LoadClips();
        if (scene.name == SceneFlow.TableScene) return tableClip;
        if (scene.name == SceneFlow.LoadingScene) return current.clip != null ? current.clip : menuClip;
        return menuClip;
    }

    void OnSceneChanged(Scene from, Scene to)
    {
        SwitchTo(ClipFor(to));
    }

    void SwitchTo(AudioClip clip)
    {
        if (clip == null || clip == current.clip) return;

        // Bản cũ nhỏ dần trên nguồn phụ, bản mới to dần trên nguồn chính.
        (current, previous) = (previous, current);
        current.Stop();
        current.clip = clip;
        current.volume = 0f;
        // Bắt đầu ở chỗ ngẫu nhiên để mỗi lần vào không nghe y hệt đoạn đầu.
        current.timeSamples = Random.Range(0, Mathf.Max(1, clip.samples));
        if (targetVolume > 0f) current.Play();
    }

    void ApplyVolume(float value)
    {
        targetVolume = Mathf.Clamp01(value) * MaxGain;
        if (targetVolume <= 0f)
        {
            current.volume = previous.volume = 0f;
            current.Pause();
            previous.Stop();
        }
        else if (!current.isPlaying && current.clip != null)
        {
            current.UnPause();
            if (!current.isPlaying) current.Play();
        }
    }

    void Update()
    {
        float step = Time.unscaledDeltaTime * MaxGain / FadeSeconds;

        // Lúc mở game hay sang bản mới thì to dần; kéo thanh nhỏ lại thì đổi ngay.
        if (current.volume < targetVolume) current.volume = Mathf.Min(targetVolume, current.volume + step);
        else if (current.volume > targetVolume) current.volume = targetVolume;

        if (previous.isPlaying)
        {
            previous.volume = Mathf.Max(0f, previous.volume - step);
            if (previous.volume <= 0f) previous.Stop();
        }
    }
}
