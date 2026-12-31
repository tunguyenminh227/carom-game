using Carom.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một thẻ bài học trong danh sách bài học (task 26). Tên bài và tên các bước đọc từ file bài,
/// trạng thái từ <see cref="LessonProgress"/>: Đã xong, Bắt đầu (bài đang mở), Khoá (chưa xong
/// bài trước). Bấm thẻ đang mở để vào bàn.
/// </summary>
public class LessonCardButton : MonoBehaviour
{
    static readonly Color DoneColor = new Color32(0x7B, 0xC9, 0x7E, 0xFF);
    static readonly Color OpenColor = new Color32(0xF0, 0xCF, 0x86, 0xFF);
    static readonly Color LockedColor = new Color32(0xB0, 0x8D, 0x57, 0xFF);
    static readonly Color IconOnGold = new Color32(0x3A, 0x21, 0x0F, 0xFF);
    static readonly Color IconOnWine = new Color32(0xF3, 0xD7, 0x9E, 0xFF);

    [Tooltip("1-based, khớp LessonProgress và SceneFlow.GoToLesson")]
    [SerializeField] int lessonIndex = 1;
    [SerializeField] Image plate;
    [SerializeField] Sprite plateSprite;
    [Tooltip("Tấm sáng hơn cho bài nên học tiếp")]
    [SerializeField] Sprite nextPlateSprite;
    [SerializeField] Image coin;
    [SerializeField] Image coinIcon;
    [SerializeField] Sprite goldCoin;
    [SerializeField] Sprite wineCoin;
    [SerializeField] Sprite doneIcon;
    [SerializeField] Sprite playIcon;
    [SerializeField] Sprite lockIcon;
    [SerializeField] TextMeshProUGUI numberText;
    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] TextMeshProUGUI stepsText;
    [SerializeField] TextMeshProUGUI statusText;
    [Tooltip("Nút Bắt đầu, chỉ hiện ở bài mở mà chưa xong")]
    [SerializeField] GameObject startButton;
    [Tooltip("Làm mờ cả thẻ khi bài còn khoá")]
    [SerializeField] CanvasGroup group;

    Lesson lesson;

    public int LessonIndex => lessonIndex;
    public bool IsDone => LessonProgress.IsDone(lessonIndex);
    public bool IsUnlocked => LessonProgress.IsUnlocked(lessonIndex);

    void OnEnable()
    {
        UiText.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => UiText.Changed -= Refresh;

    /// <param name="isNext">Bài nên học tiếp (bài đầu tiên chưa xong): tấm sáng hơn.</param>
    public void Refresh(bool isNext)
    {
        if (lesson == null) lesson = LessonProgress.Load(lessonIndex);
        bool done = IsDone, unlocked = IsUnlocked;

        if (numberText != null) numberText.text = LessonProgress.Label(lessonIndex).ToUpperInvariant();
        if (nameText != null) nameText.text = lesson != null ? UiText.Pick(lesson.nameEn, lesson.nameVi) : "";
        if (stepsText != null) stepsText.text = StepTitles();

        bool canStart = unlocked && !done;
        if (startButton != null) startButton.SetActive(canStart);
        if (statusText != null)
        {
            statusText.gameObject.SetActive(!canStart || startButton == null);
            statusText.text = done ? UiText.Pick("Done · play again", "Đã xong · học lại")
                : unlocked ? UiText.Pick("Start", "Bắt đầu")
                : UiText.Pick("Finish lesson " + (lessonIndex - 1) + " first", "Xong bài " + (lessonIndex - 1) + " để mở");
            statusText.color = done ? DoneColor : unlocked ? OpenColor : LockedColor;
        }
        if (coin != null) coin.sprite = unlocked ? goldCoin : wineCoin;
        if (coinIcon != null)
        {
            coinIcon.sprite = done ? doneIcon : unlocked ? playIcon : lockIcon;
            coinIcon.color = unlocked ? IconOnGold : IconOnWine;
        }
        if (plate != null && plateSprite != null) plate.sprite = isNext && nextPlateSprite != null ? nextPlateSprite : plateSprite;
        if (group != null) group.alpha = unlocked ? 1f : 0.55f;
    }

    void Refresh() => Refresh(!IsDone && IsUnlocked);

    string StepTitles()
    {
        if (lesson == null || lesson.steps == null) return "";
        var parts = new string[lesson.steps.Length];
        for (int i = 0; i < parts.Length; i++) parts[i] = UiText.Pick(lesson.steps[i].titleEn, lesson.steps[i].titleVi);
        return string.Join(" · ", parts);
    }

    /// <summary>Gắn vào OnClick() của cả thẻ. Bài còn khoá thì không làm gì.</summary>
    public void OnClicked()
    {
        if (IsUnlocked) SceneFlow.GoToLesson(lessonIndex);
    }
}
