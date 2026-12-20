using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Thế bi ngày (task 25): chọn thế theo ngày, giờ Việt Nam (UTC+7, theo CLAUDE.md), từ cùng danh
/// sách thế xếp dễ→khó dùng ở màn Chọn thế (<see cref="PuzzleSelectPanel"/>) — cùng ngày, cùng số
/// thế thì mọi máy luôn ra đúng một thế, không cần server (task 59 chưa làm).
///
/// Chuỗi ngày: tăng khi giải được thế của đúng ngày hôm nay, liền sau ngày giải trước đó; bỏ một
/// ngày thì chuỗi về 1. <see cref="PuzzleSession"/> gọi <see cref="RecordSolvedToday"/> lúc ăn điểm.
/// </summary>
public static class DailyPuzzle
{
    const string LastSolvedDateKey = "Daily.LastSolvedDate";
    const string StreakKey = "Daily.Streak";
    const string DateFormat = "yyyy-MM-dd";

    static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    /// <summary>Ngày hiện tại theo giờ Việt Nam, không có giờ phút.</summary>
    public static DateTime TodayVietnam() => (DateTime.UtcNow + VietnamOffset).Date;

    /// <summary>Số thứ tự thế (1-based, đúng thứ tự màn Chọn thế) cho ngày hôm nay.</summary>
    public static int TodayPuzzleIndex(int puzzleCount)
    {
        if (puzzleCount <= 0) return 1;
        int days = (int)(TodayVietnam() - Epoch).TotalDays;
        return ((days % puzzleCount) + puzzleCount) % puzzleCount + 1;
    }

    public static int Streak => PlayerPrefs.GetInt(StreakKey, 0);

    /// <summary>Đã giải thế của hôm nay chưa.</summary>
    public static bool SolvedToday => LastSolvedDate() == TodayVietnam();

    /// <summary>
    /// <see cref="PuzzleSession"/> gọi khi ăn điểm đúng thế của hôm nay. Gọi nhiều lần trong cùng
    /// một ngày (chơi lại, xem lại) không tăng thêm chuỗi.
    /// </summary>
    public static void RecordSolvedToday()
    {
        DateTime today = TodayVietnam();
        DateTime last = LastSolvedDate();
        if (last == today) return;

        int streak = last == today.AddDays(-1) ? Streak + 1 : 1;
        PlayerPrefs.SetInt(StreakKey, streak);
        PlayerPrefs.SetString(LastSolvedDateKey, today.ToString(DateFormat, CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    static DateTime LastSolvedDate()
    {
        string raw = PlayerPrefs.GetString(LastSolvedDateKey, "");
        return DateTime.TryParseExact(raw, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
            ? date : DateTime.MinValue;
    }
}
