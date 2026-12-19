using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Tiếng bấm nút: đầu cơ gõ nhẹ vào bi, tự tổng hợp bằng <c>tools/sfx/ui_click.py</c>.
///
/// Tự tạo khi game chạy và sống qua mọi scene. Không gắn vào từng nút (không phải sửa scene hay
/// prefab, nút tạo bằng code cũng có tiếng): lúc chạm xuống trúng một Button hoặc Toggle đang bấm
/// được, nhấc tay mà không kéo (cuộn danh sách) thì phát tiếng. Slider không có
/// tiếng. Âm lượng theo thanh "Tiếng bi" (<c>Sound.BallVolume</c>) vì đây cũng là tiếng cơ và bi.
/// </summary>
public class UiClickSound : MonoBehaviour
{
    static readonly string[] ClipPaths = { "Audio/ui_cue_tap_01", "Audio/ui_cue_tap_02" };
    const string VolumeKey = "Sound.BallVolume";
    const float DefaultVolume = 0.8f; // trùng SettingsPanel.DefaultBallVolume
    const float Gain = 0.55f;         // nhỏ hơn tiếng bi thật trên bàn
    static readonly Vector2 PitchRange = new Vector2(0.96f, 1.05f);

    static UiClickSound instance;

    readonly List<RaycastResult> hits = new List<RaycastResult>();
    readonly List<AudioClip> clips = new List<AudioClip>();
    AudioSource source;
    Selectable pressed;
    Vector2 pressPosition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateOnStartup()
    {
        if (instance != null) return;
        var go = new GameObject("UiClickSound");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<UiClickSound>();
        instance.Init();
    }

    void Init()
    {
        foreach (string path in ClipPaths)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (clip != null) clips.Add(clip);
            else Debug.LogWarning("UiClickSound: không thấy Resources/" + path);
        }

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true; // màn Tạm dừng đặt AudioListener.pause, nút vẫn phải kêu
    }

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer == null || clips.Count == 0) return;

        if (pointer.press.wasPressedThisFrame)
        {
            pressPosition = pointer.position.ReadValue();
            pressed = SelectableAt(pressPosition);
        }
        else if (pointer.press.wasReleasedThisFrame && pressed != null)
        {
            Vector2 releasePosition = pointer.position.ReadValue();
            float dragThreshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10;
            bool dragged = (releasePosition - pressPosition).sqrMagnitude > dragThreshold * dragThreshold;
            // Không raycast lại lúc nhấc tay: nút có thể đã tự ẩn (đóng lớp phủ, sang scene) trong
            // cùng khung hình, trước khi Update này chạy.
            if (!dragged) Play();
            pressed = null;
        }
    }

    Selectable SelectableAt(Vector2 screenPosition)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null) return null;

        hits.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = screenPosition }, hits);
        if (hits.Count == 0) return null;

        // Chỉ xét vật trên cùng: nút bị lớp phủ che thì không kêu.
        var selectable = hits[0].gameObject.GetComponentInParent<Selectable>();
        if (selectable == null || !selectable.IsInteractable() || !selectable.isActiveAndEnabled) return null;
        return selectable is Button || selectable is Toggle ? selectable : null;
    }

    void Play()
    {
        float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume)) * Gain;
        if (volume <= 0f) return;
        source.pitch = Random.Range(PitchRange.x, PitchRange.y);
        source.PlayOneShot(clips[Random.Range(0, clips.Count)], volume);
    }
}
