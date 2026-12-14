using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nội dung thật của màn Cài đặt (task 51): âm lượng tiếng bi, âm lượng nhạc nền, bật/tắt
/// vệt đường bi, ngôn ngữ. Đổi là lưu PlayerPrefs ngay, không có nút Lưu. Nằm trong prefab
/// SettingsOverlay, dùng chung cho Menu chính và Tạm dừng (task 52).
///
/// "Vệt đường bi" dùng chung key PlayerPrefs với <see cref="BallTrailToggle"/>, "Tiếng bi"
/// dùng chung key với <see cref="CollisionSoundPlayer"/>, để task 53 (bật/tắt trong trận) và
/// task 44 (nhạc nền quán) đọc đúng giá trị người chơi đã chọn ở đây.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    const string BallVolumeKey = "Sound.BallVolume";
    const string MusicVolumeKey = "Sound.MusicVolume";
    const string TrailEnabledKey = "Trail.Enabled";
    const string LanguageKey = "Settings.Language"; // "vi" hoặc "en"

    const float DefaultBallVolume = 0.8f;
    const float DefaultMusicVolume = 0.4f;

    [SerializeField] Slider ballVolumeSlider;
    [SerializeField] Slider musicVolumeSlider;
    [SerializeField] Toggle trailToggle;
    [SerializeField] Toggle vietnameseToggle;
    [SerializeField] Toggle englishToggle;

    public static string Language
    {
        get
        {
            if (PlayerPrefs.HasKey(LanguageKey)) return PlayerPrefs.GetString(LanguageKey);
            return Application.systemLanguage == SystemLanguage.English ? "en" : "vi";
        }
    }

    // Đồng bộ lại UI với giá trị đã lưu mỗi lần lớp phủ được bật (Panel.SetActive(true)
    // trong SettingsOverlay.Open() cũng bật GameObject này vì là con của Panel).
    void OnEnable()
    {
        if (ballVolumeSlider != null) ballVolumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(BallVolumeKey, DefaultBallVolume));
        if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume));
        if (trailToggle != null) trailToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(TrailEnabledKey, 1) != 0);

        bool isEnglish = Language == "en";
        if (englishToggle != null) englishToggle.SetIsOnWithoutNotify(isEnglish);
        if (vietnameseToggle != null) vietnameseToggle.SetIsOnWithoutNotify(!isEnglish);
    }

    public void OnBallVolumeChanged(float value) => PlayerPrefs.SetFloat(BallVolumeKey, value);

    public void OnMusicVolumeChanged(float value) => PlayerPrefs.SetFloat(MusicVolumeKey, value);

    public void OnTrailToggleChanged(bool value) => PlayerPrefs.SetInt(TrailEnabledKey, value ? 1 : 0);

    public void OnVietnameseSelected(bool value)
    {
        if (value) PlayerPrefs.SetString(LanguageKey, "vi");
    }

    public void OnEnglishSelected(bool value)
    {
        if (value) PlayerPrefs.SetString(LanguageKey, "en");
    }
}
