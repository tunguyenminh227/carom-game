using System;
using System.Collections.Generic;
using Carom.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Danh sách bài học theo chương (task 72): thanh chọn Cơ bản, Trung cấp, Nâng cao và các thẻ bài của chương đang
/// chọn. Chương và tên bài lấy từ <see cref="LessonProgress.Catalog"/>, số thẻ và cỡ thẻ tự theo số bài và màn hình.
/// Mở ra ở chương có bài nên học tiếp.
/// </summary>
public class LessonListView : MonoBehaviour
{
    const float Gap = 36f, MaxCardHeight = 390f;

    [SerializeField] TextMeshProUGUI progressText;
    [SerializeField] Toggle[] chapterToggles;
    [Tooltip("Vùng chứa thẻ, dưới hàng trên cùng")]
    [SerializeField] RectTransform cardArea;
    [SerializeField] LessonCardButton cardTemplate;

    readonly List<LessonCardButton> cards = new List<LessonCardButton>();
    int chapter;
    Vector2 laidOut;

    /// <summary>Bấm Quay lại.</summary>
    public event Action Closed;

    void Awake()
    {
        cardTemplate.gameObject.SetActive(false);
        for (int i = 0; i < chapterToggles.Length; i++)
        {
            int index = i;
            chapterToggles[i].onValueChanged.AddListener(on => { if (on) Show(index); });
        }
    }

    void OnEnable()
    {
        UiText.Changed += Refresh;
        int next = LessonProgress.NextToLearn();
        int open = Mathf.Max(0, LessonProgress.Catalog.ChapterOf(next));
        chapterToggles[open].isOn = true;
        Show(open);
    }

    void OnDisable() => UiText.Changed -= Refresh;

    /// <summary>Gắn vào OnClick() nút "Quay lại".</summary>
    public void OnBackClicked() => Closed?.Invoke();

    public void Show(int index)
    {
        chapter = index;
        Refresh();
    }

    void Refresh()
    {
        LessonCatalog catalog = LessonProgress.Catalog;
        for (int i = 0; i < chapterToggles.Length; i++)
        {
            bool used = i < catalog.chapters.Length;
            chapterToggles[i].gameObject.SetActive(used);
            if (used) chapterToggles[i].GetComponentInChildren<TextMeshProUGUI>().text = UiText.Pick(catalog.chapters[i].nameEn, catalog.chapters[i].nameVi);
        }
        progressText.text = LessonProgress.DoneCount + "/" + LessonProgress.AvailableCount + UiText.Pick(" done", " bài xong");

        int count = catalog.chapters[chapter].lessons.Length, first = catalog.FirstOf(chapter), next = LessonProgress.NextToLearn();
        while (cards.Count < count) cards.Add(Instantiate(cardTemplate, cardArea));
        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].gameObject.SetActive(i < count);
            if (i < count) cards[i].Show(first + i, catalog.chapters[chapter].lessons[i], first + i == next);
        }
        Layout(count);
    }

    void Update()
    {
        if (cardArea.rect.size != laidOut) Layout(LessonProgress.Catalog.chapters[chapter].lessons.Length);
    }

    void Layout(int count)
    {
        laidOut = cardArea.rect.size;
        if (count == 0) return;
        int columns = count > 4 ? 3 : Mathf.Min(count, 2), rows = (count + columns - 1) / columns;
        float width = (laidOut.x - Gap * (columns - 1)) / columns;
        float height = Mathf.Min(MaxCardHeight, (laidOut.y - Gap * (rows - 1)) / rows);
        // Màn cao thì các thẻ nằm giữa phần trống.
        float top = (laidOut.y - rows * height - (rows - 1) * Gap) / 2f;
        for (int i = 0; i < count; i++)
        {
            var rect = (RectTransform)cards[i].transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(i % columns * (width + Gap), -top - i / columns * (height + Gap));
        }
    }
}
