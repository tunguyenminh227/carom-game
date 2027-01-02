using Carom.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một thẻ trong danh sách bài học (task 26, 72). Tên bài và tên các bước đọc từ file bài, trạng thái từ
/// <see cref="LessonProgress"/>: Đã xong, Bắt đầu, Khoá (chưa xong bài trước), Sắp có (chưa có file bài).
/// Bấm thẻ đang mở để vào bàn.
/// </summary>
public class LessonCardButton : MonoBehaviour
{
    static readonly Color DoneColor = new Color32(0x7B, 0xC9, 0x7E, 0xFF);
    static readonly Color OpenColor = new Color32(0xF0, 0xCF, 0x86, 0xFF);
    static readonly Color LockedColor = new Color32(0xD9, 0xB9, 0x8A, 0xFF);
    static readonly Color IconOnGold = new Color32(0x3A, 0x21, 0x0F, 0xFF);
    static readonly Color IconOnWine = new Color32(0xF3, 0xD7, 0x9E, 0xFF);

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
    [Tooltip("Cho tên chỉ có số như 0-3-6: số 0 của font tiêu đề trông như chữ o")]
    [SerializeField] TMP_FontAsset numberFont;
    [SerializeField] TextMeshProUGUI stepsText;
    [SerializeField] TextMeshProUGUI statusText;
    [Tooltip("Làm mờ cả thẻ khi bài còn khoá")]
    [SerializeField] CanvasGroup group;

    int lessonIndex;
    TMP_FontAsset titleFont;

    /// <param name="entry">Tên trong danh mục, dùng khi bài chưa có file.</param>
    /// <param name="isNext">Bài nên học tiếp (bài đầu tiên chưa xong): tấm sáng hơn.</param>
    public void Show(int index, LessonEntry entry, bool isNext)
    {
        lessonIndex = index;
        Lesson lesson = LessonProgress.Load(index);
        bool available = lesson != null, done = LessonProgress.IsDone(index), unlocked = LessonProgress.IsUnlocked(index);

        numberText.text = LessonProgress.Label(index).ToUpperInvariant()
            + (LessonProgress.IsTrial(index) ? UiText.Pick(" · TRIAL, DEV ONLY", " · BÀI THỬ, CHỈ BẢN DEV") : "");
        nameText.text = available ? UiText.Pick(lesson.nameEn, lesson.nameVi) : UiText.Pick(entry.nameEn, entry.nameVi);
        if (titleFont == null) titleFont = nameText.font;
        nameText.font = System.Linq.Enumerable.Any(nameText.text, char.IsLetter) ? titleFont : numberFont;
        stepsText.text = available ? StepTitles(lesson) : "";

        int before = LessonProgress.Requires(index);
        statusText.text = !available ? UiText.Pick("Coming soon", "Sắp có")
            : done ? UiText.Pick("Done · play again", "Đã xong · học lại")
            : unlocked ? UiText.Pick("Start", "Bắt đầu")
            : UiText.Pick("Finish lesson " + before + " first", "Xong bài " + before + " để mở");
        statusText.color = done ? DoneColor : unlocked ? OpenColor : LockedColor;

        coin.sprite = unlocked ? goldCoin : wineCoin;
        coinIcon.sprite = done ? doneIcon : unlocked ? playIcon : lockIcon;
        coinIcon.color = unlocked ? IconOnGold : IconOnWine;
        plate.sprite = isNext ? nextPlateSprite : plateSprite;
        group.alpha = unlocked ? 1f : 0.6f;
        // Thẻ khoá không lún xuống khi bấm.
        group.interactable = unlocked;
    }

    static string StepTitles(Lesson lesson)
    {
        // Bài bộ số có nhiều bước trùng tên và dài hơn thẻ, nên chỉ ghi số bước.
        if (lesson.steps[0].part != Carom.Core.LessonPart.None) return UiText.Pick(lesson.steps.Length + " steps", lesson.steps.Length + " bước");
        var parts = new string[lesson.steps.Length];
        for (int i = 0; i < parts.Length; i++) parts[i] = UiText.Pick(lesson.steps[i].titleEn, lesson.steps[i].titleVi);
        return string.Join(" · ", parts);
    }

    /// <summary>Gắn vào OnClick() của cả thẻ. Bài còn khoá thì không làm gì.</summary>
    public void OnClicked()
    {
        if (LessonProgress.IsUnlocked(lessonIndex)) SceneFlow.GoToLesson(lessonIndex);
    }
}
