using System;
using UnityEngine;

/// <summary>
/// Ngôn ngữ giao diện (task 57): tiếng Anh là mặc định, kể cả khi máy đặt tiếng Việt. Người chơi
/// đổi trong Cài đặt thì lưu trên máy. Chữ cố định trong scene dùng <see cref="LocalizedText"/>,
/// chữ ghép trong code thì gọi <see cref="Pick"/>.
/// </summary>
public static class UiText
{
    public const string English = "en";
    public const string Vietnamese = "vi";

    const string LanguageKey = "Settings.Language";

    /// <summary>Báo khi người chơi đổi ngôn ngữ, để chữ đang hiện đổi theo ngay.</summary>
    public static event Action Changed;

    public static string Language
    {
        get => PlayerPrefs.GetString(LanguageKey, English);
        set
        {
            if (value == Language) return;
            PlayerPrefs.SetString(LanguageKey, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static bool IsVietnamese => Language == Vietnamese;

    public static string Pick(string english, string vietnamese) => IsVietnamese ? vietnamese : english;
}
