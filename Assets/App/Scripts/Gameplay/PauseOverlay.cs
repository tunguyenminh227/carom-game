using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lớp phủ Tạm dừng (task 52), theo docs/menu-ui.md mục 4. Mở bằng phím Esc (đứng cho nút
/// quay lại Android) ở mọi trạng thái, kể cả khi bi đang chạy, hoặc khi ứng dụng bị chuyển ra
/// nền. Tạm dừng bằng <see cref="Time.timeScale"/> và <see cref="AudioListener.pause"/>:
/// ShotPlayer/ShotCamera chạy theo Time.deltaTime nên tự đứng yên, Tiếp tục là chạy tiếp đúng
/// chỗ, không mất cú đang phát.
///
/// Tên thế, số lượt và "Chơi lại thế" lấy từ <see cref="PuzzleSession"/> (task 21).
/// </summary>
public class PauseOverlay : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] SettingsOverlay settingsOverlay;
    [SerializeField] PuzzleSession session;
    [Tooltip("Dòng tên thế và số lượt đã dùng, bên trái")]
    [SerializeField] TextMeshProUGUI subtitle;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable() => UiText.Changed += UpdateSubtitle;
    void OnDisable() => UiText.Changed -= UpdateSubtitle;

    void UpdateSubtitle()
    {
        if (subtitle == null || session == null || session.Puzzle == null) return;
        string used = session.AttemptsAllowed > 0
            ? session.AttemptsUsed + "/" + session.AttemptsAllowed
            : session.AttemptsUsed.ToString();
        subtitle.text = session.PuzzleName + " · " + UiText.Pick("Tries: ", "Lượt: ") + used;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        // Đang mở lớp phủ Cài đặt đè lên Tạm dừng: đóng cái đó trước, không đóng Tạm dừng.
        if (settingsOverlay != null && settingsOverlay.IsOpen) { settingsOverlay.Close(); return; }

        if (IsOpen) Close(); else Open();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) Open();
    }

    /// <summary>Gắn vào nút "Tạm dừng" trong trận (task 53) khi có.</summary>
    public void Open()
    {
        if (panel == null || IsOpen) return;
        panel.SetActive(true);
        UpdateSubtitle();
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    /// <summary>Gắn vào OnClick() nút "Tiếp tục".</summary>
    public void Close()
    {
        if (panel == null) return;
        panel.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    /// <summary>Gắn vào OnClick() nút "Cài đặt": mở lớp phủ Cài đặt đè lên, đóng thì về đây.</summary>
    public void OnSettingsClicked()
    {
        if (settingsOverlay != null) settingsOverlay.Open();
    }

    /// <summary>Gắn vào OnClick() nút "Chơi lại thế": đặt lại bi, lượt về 0, kể cả khi bi đang chạy.</summary>
    public void OnReplayPuzzleClicked()
    {
        Close();
        if (session != null) session.Restart();
    }

    /// <summary>Gắn vào OnClick() nút "Về menu".</summary>
    public void OnBackToMenuClicked()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneFlow.GoToMenu();
    }
}
