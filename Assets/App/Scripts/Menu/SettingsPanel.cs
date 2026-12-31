using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nội dung thật của màn Cài đặt (task 51): âm lượng tiếng bi, âm lượng nhạc nền,
/// ngôn ngữ. Đổi là lưu PlayerPrefs ngay, không có nút Lưu. Nằm trong prefab
/// SettingsOverlay, dùng chung cho Menu chính và Tạm dừng (task 52).
///
/// "Tiếng bi" dùng chung key với <see cref="CollisionSoundPlayer"/>, để task 53 (bật/tắt trong trận) và
/// task 44 (nhạc nền quán) đọc đúng giá trị người chơi đã chọn ở đây.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    const string BallVolumeKey = "Sound.BallVolume";
    const string MusicVolumeKey = "Sound.MusicVolume";

    const float DefaultBallVolume = 0.8f;
    const float DefaultMusicVolume = 0.4f;

    [SerializeField] Slider ballVolumeSlider;
    [SerializeField] TextMeshProUGUI ballVolumeLabel;
    [SerializeField] Slider musicVolumeSlider;
    [SerializeField] TextMeshProUGUI musicVolumeLabel;
    [SerializeField] Toggle vietnameseToggle;
    [SerializeField] Toggle englishToggle;

    // Đồng bộ lại UI với giá trị đã lưu mỗi lần lớp phủ được bật (Panel.SetActive(true)
    // trong SettingsOverlay.Open() cũng bật GameObject này vì là con của Panel).
    void OnEnable()
    {
        AccountRow.Attach((RectTransform)transform); // task 71, chỉ ở Menu

        float ballVolume = PlayerPrefs.GetFloat(BallVolumeKey, DefaultBallVolume);
        if (ballVolumeSlider != null) ballVolumeSlider.SetValueWithoutNotify(ballVolume);
        SetPercentLabel(ballVolumeLabel, ballVolume);

        float musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(musicVolume);
        SetPercentLabel(musicVolumeLabel, musicVolume);

        bool isEnglish = !UiText.IsVietnamese;
        if (englishToggle != null) englishToggle.SetIsOnWithoutNotify(isEnglish);
        if (vietnameseToggle != null) vietnameseToggle.SetIsOnWithoutNotify(!isEnglish);
    }

    // Đóng Cài đặt thì ghi xuống máy ngay, để Android tắt app đột ngột cũng không mất âm lượng.
    void OnDisable()
    {
        PlayerPrefs.Save();
    }

    static void SetPercentLabel(TextMeshProUGUI label, float value)
    {
        if (label != null) label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void OnBallVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(BallVolumeKey, value);
        SetPercentLabel(ballVolumeLabel, value);
    }

    public void OnMusicVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
        SetPercentLabel(musicVolumeLabel, value);
        HallAmbience.SetVolume(value); // task 44: thanh này chỉnh âm thanh nền quán
    }

    public void OnVietnameseSelected(bool value)
    {
        if (value) UiText.Language = UiText.Vietnamese;
    }

    public void OnEnglishSelected(bool value)
    {
        if (value) UiText.Language = UiText.English;
    }
}
