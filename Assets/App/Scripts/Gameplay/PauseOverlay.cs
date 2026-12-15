using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lớp phủ Tạm dừng (task 52), theo docs/menu-ui.md mục 4. Mở bằng phím Esc (đứng cho nút
/// quay lại Android) ở mọi trạng thái, kể cả khi bi đang chạy, hoặc khi ứng dụng bị chuyển ra
/// nền. Tạm dừng bằng <see cref="Time.timeScale"/> và <see cref="AudioListener.pause"/>:
/// ShotPlayer/ShotCamera chạy theo Time.deltaTime nên tự đứng yên, Tiếp tục là chạy tiếp đúng
/// chỗ, không mất cú đang phát.
///
/// "Chơi lại thế" và tên thế/số lượt hiển thị bên trái chưa làm được: game chưa có hệ thống
/// theo dõi phiên chơi một thế bi (tên, số lượt đã dùng, layout ban đầu để đặt lại). Nối vào
/// đây khi hệ thống đó có.
/// </summary>
public class PauseOverlay : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] SettingsOverlay settingsOverlay;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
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

    /// <summary>Gắn vào OnClick() nút "Chơi lại thế". Cần hệ thống theo dõi phiên chơi (chưa có).</summary>
    public void OnReplayPuzzleClicked()
    {
        Debug.Log("Chơi lại thế: cần hệ thống theo dõi phiên chơi một thế bi (chưa có).");
    }

    /// <summary>Gắn vào OnClick() nút "Về menu".</summary>
    public void OnBackToMenuClicked()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneFlow.GoToMenu();
    }
}
