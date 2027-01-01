using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện trong trận (task 53, docs/menu-ui.md mục 5). Bi đang chạy thì ẩn điểm chạm,
/// thanh lực và khung xem hai bi; chỉ còn Tạm dừng, Âm thanh, tên thế. Màn kết quả (task 21) đang
/// hiện thì cũng ẩn cụm ngắm. Mở Tạm dừng thì ẩn hết.
/// </summary>
public class ShotHud : MonoBehaviour
{
    [Header("Tham chiếu cảnh")]
    [SerializeField] ShotPlayer shotPlayer;
    [SerializeField] PauseOverlay pauseOverlay;
    [SerializeField] CollisionSoundPlayer collisionSound;
    [SerializeField] PuzzleSession session;

    [Header("UI")]
    [Tooltip("Tạm dừng, Âm thanh, tên thế")]
    [SerializeField] CanvasGroup topBar;
    [Tooltip("Điểm chạm, thanh lực, khung xem hai bi: chỉ dùng khi đang ngắm")]
    [SerializeField] CanvasGroup aimControls;
    [Tooltip("Nút đổi góc camera: có cả trong trận Ranked")]
    [SerializeField] CanvasGroup cameraControls;
    [Tooltip("Nút xoay cơ chậm: hiện cùng cụm ngắm, trừ bài học đặt sẵn hướng ngắm và lúc xem mẫu")]
    [SerializeField] CanvasGroup slowAimControl;
    [SerializeField] Toggle soundToggle;
    [SerializeField] GameObject puzzleInfo;
    [SerializeField] TextMeshProUGUI puzzleName;
    [Tooltip("Dòng số lượt còn lại dưới tên thế (task 21)")]
    [SerializeField] TextMeshProUGUI triesText;
    [SerializeField] Image cueBallIcon;
    [SerializeField] Sprite whiteBallSprite;
    [SerializeField] Sprite yellowBallSprite;

    /// <summary>Trận Ranked (task 66) đang dùng bàn: ẩn hàng nút và tên thế, vì trận có giao diện riêng.</summary>
    public bool RankedMode { get; set; }
    /// <summary>Trong trận Ranked, có hiện điểm chạm và thanh lực không (chỉ lượt mình).</summary>
    public bool RankedAiming { get; set; }

    /// <summary>Trận Ranked đã xong, bảng kết quả đang hiện: ẩn nút đổi góc camera.</summary>
    public bool RankedOver { get; set; }

    void Awake()
    {
        if (puzzleInfo != null) puzzleInfo.SetActive(false);
    }

    // Cài đặt tắt cả Canvas này khi mở. Đóng lại thì OnEnable đọc lại giá trị vừa đổi ở đó.
    // Đặt isOn (không dùng SetIsOnWithoutNotify) để CoinToggleVisual đổi hình theo.
    void OnEnable()
    {
        if (soundToggle != null && collisionSound != null) soundToggle.isOn = collisionSound.Enabled;
        if (session != null) session.Changed += ShowPuzzle;
        UiText.Changed += ShowPuzzle;
        ShowPuzzle();
        Refresh();
    }

    void OnDisable()
    {
        if (session != null) session.Changed -= ShowPuzzle;
        UiText.Changed -= ShowPuzzle;
    }

    void Update() => Refresh();

    void Refresh()
    {
        bool paused = pauseOverlay != null && pauseOverlay.IsOpen;
        bool ballsMoving = shotPlayer != null && shotPlayer.IsPlaying;
        SetShown(topBar, !paused && !RankedMode);
        SetShown(cameraControls, !paused && !RankedOver);
        bool showingResult = session != null && session.CurrentPhase == PuzzleSession.Phase.Result;
        bool aiming = !paused && !ballsMoving && !showingResult && (!RankedMode || RankedAiming);
        // Bài bộ số (task 72): đang xem mẫu hay chưa chọn đáp số thì chưa được đánh.
        SetShown(aimControls, aiming && (session == null || session.CanShoot));
        SetShown(slowAimControl, aiming && (session == null || !session.IsLesson || (session.IsNumberStep && !session.IsWatching)));
    }

    static void SetShown(CanvasGroup group, bool shown)
    {
        if (group == null || group.blocksRaycasts == shown) return;
        group.alpha = shown ? 1f : 0f;
        group.interactable = shown;
        group.blocksRaycasts = shown;
    }

    /// <summary>Tên thế, bi cái và số lượt còn lại, vẽ lại mỗi khi PuzzleSession đổi.</summary>
    void ShowPuzzle()
    {
        Puzzle puzzle = session != null ? session.Puzzle : null;
        if (puzzle == null) return;
        if (puzzleInfo != null) puzzleInfo.SetActive(true);
        if (puzzleName != null) puzzleName.text = session.PuzzleName;
        if (triesText != null) triesText.text = session.TriesLeftText();
        if (cueBallIcon != null) cueBallIcon.sprite = puzzle.cueBall == BallId.Yellow ? yellowBallSprite : whiteBallSprite;
    }
}
