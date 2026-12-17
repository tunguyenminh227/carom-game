using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện trong trận (task 53, docs/menu-ui.md mục 5). Bi đang chạy thì ẩn điểm chạm,
/// thanh lực và khung xem hai bi; chỉ còn Tạm dừng, Âm thanh, tên thế. Mở Tạm dừng thì ẩn hết.
/// </summary>
public class ShotHud : MonoBehaviour
{
    [Header("Tham chiếu cảnh")]
    [SerializeField] ShotPlayer shotPlayer;
    [SerializeField] PauseOverlay pauseOverlay;
    [SerializeField] CollisionSoundPlayer collisionSound;

    [Header("UI")]
    [Tooltip("Tạm dừng, Âm thanh, tên thế")]
    [SerializeField] CanvasGroup topBar;
    [Tooltip("Điểm chạm, thanh lực, khung xem hai bi: chỉ dùng khi đang ngắm")]
    [SerializeField] CanvasGroup aimControls;
    [SerializeField] Toggle soundToggle;
    [SerializeField] GameObject puzzleInfo;
    [SerializeField] TextMeshProUGUI puzzleName;
    [SerializeField] Image cueBallIcon;
    [SerializeField] Sprite whiteBallSprite;
    [SerializeField] Sprite yellowBallSprite;

    Puzzle shownPuzzle;

    void Awake()
    {
        if (puzzleInfo != null) puzzleInfo.SetActive(false);
    }

    // Cài đặt tắt cả Canvas này khi mở. Đóng lại thì OnEnable đọc lại giá trị vừa đổi ở đó.
    // Đặt isOn (không dùng SetIsOnWithoutNotify) để CoinToggleVisual đổi hình theo.
    void OnEnable()
    {
        if (soundToggle != null && collisionSound != null) soundToggle.isOn = collisionSound.Enabled;
        UpdatePuzzleName();
        Refresh();
    }

    void Update() => Refresh();

    void Refresh()
    {
        bool paused = pauseOverlay != null && pauseOverlay.IsOpen;
        bool ballsMoving = shotPlayer != null && shotPlayer.IsPlaying;
        SetShown(topBar, !paused);
        SetShown(aimControls, !paused && !ballsMoving);
    }

    static void SetShown(CanvasGroup group, bool shown)
    {
        if (group == null || group.blocksRaycasts == shown) return;
        group.alpha = shown ? 1f : 0f;
        group.interactable = shown;
        group.blocksRaycasts = shown;
    }

    /// <summary>PuzzleLoader gọi sau khi đặt bi. Số lượt đánh thuộc task 21.</summary>
    public void ShowPuzzle(Puzzle puzzle)
    {
        if (puzzleInfo != null) puzzleInfo.SetActive(true);
        shownPuzzle = puzzle;
        UpdatePuzzleName();
        if (cueBallIcon != null) cueBallIcon.sprite = puzzle.cueBall == BallId.Yellow ? yellowBallSprite : whiteBallSprite;
    }

    void UpdatePuzzleName()
    {
        if (puzzleName == null || shownPuzzle == null) return;
        puzzleName.text = UiText.Pick(shownPuzzle.nameEn, shownPuzzle.nameVi);
    }
}
