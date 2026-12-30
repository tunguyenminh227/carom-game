using UnityEditor;
using UnityEngine;

/// <summary>Các tình huống khó gặp của Ranked, bấm lúc đang Play để xem giao diện (task 66). Chỉ chạy với server giả.</summary>
public static class RankedTestMenu
{
    const string Root = "Carom/Ranked/Thử khi đang Play/";
    const string OfflinePath = Root + "Mất mạng (bấm lại để có mạng)";

    static FakeRankedService Fake => Application.isPlaying ? RankedClient.Service as FakeRankedService : null;

    [MenuItem(OfflinePath)]
    static void ToggleOffline() => Fake.ForceOffline = !Fake.ForceOffline;

    [MenuItem(OfflinePath, true)]
    static bool CanToggleOffline()
    {
        Menu.SetChecked(OfflinePath, Fake != null && Fake.ForceOffline);
        return Fake != null;
    }

    [MenuItem(Root + "Đối thủ mất mạng 8 giây")]
    static void Drop() => Fake.DropOpponent();

    [MenuItem(Root + "Đối thủ rời trận")]
    static void OpponentLeaves() => Fake.OpponentLeaves();

    [MenuItem(Root + "Trận sau: chạm 1 điểm, 15 giây mỗi lượt")]
    static void ShortMatch()
    {
        Fake.Target = 1;
        Fake.TurnSeconds = 15f;
    }

    [MenuItem(Root + "Trận sau: chờ tìm rất lâu")]
    static void LongSearch() => Fake.SearchSeconds = 600f;

    // ---- Thăng hạng (task 68): hết trận ngay, bậc lấy theo RankLadder ----

    const string EndRoot = Root + "Hết trận ngay/";

    /// <summary>Thắng từ sát mốc, vừa đủ lên bậc <paramref name="rank"/>.</summary>
    static void WinTo(string rank)
    {
        int start = RankLadder.Start(RankLadder.Find(rank));
        Fake.EndNow(start - 9, start + 6);
    }

    [MenuItem(EndRoot + "Lên bậc phụ: Silver III lên Silver II")]
    static void EndMinor() => WinTo("Silver II");

    [MenuItem(EndRoot + "Lên bậc lớn: Silver I lên Gold III")]
    static void EndMajor() => WinTo("Gold III");

    [MenuItem(EndRoot + "Lên Gold II, có cây cơ thưởng")]
    static void EndReward()
    {
        Fake.ForgetRewards();
        WinTo("Gold II");
    }

    [MenuItem(EndRoot + "Lên Gold II lần nữa, không báo thưởng lại")]
    static void EndRewardAgain() => WinTo("Gold II");

    [MenuItem(EndRoot + "Lên Master")]
    static void EndMaster() => WinTo("Master");

    [MenuItem(EndRoot + "Thắng, không lên bậc")]
    static void EndNoRankUp()
    {
        int start = RankLadder.Start(RankLadder.Find("Gold III"));
        Fake.EndNow(start + 20, start + 38);
    }

    [MenuItem(EndRoot + "Thua, tụt bậc: Gold III xuống Silver I")]
    static void EndRankDown()
    {
        int start = RankLadder.Start(RankLadder.Find("Gold III"));
        Fake.EndNow(start + 6, start - 9);
    }

    [MenuItem(EndRoot + "Lên bậc phụ: Silver III lên Silver II", true)]
    [MenuItem(EndRoot + "Lên bậc lớn: Silver I lên Gold III", true)]
    [MenuItem(EndRoot + "Lên Gold II, có cây cơ thưởng", true)]
    [MenuItem(EndRoot + "Lên Gold II lần nữa, không báo thưởng lại", true)]
    [MenuItem(EndRoot + "Lên Master", true)]
    [MenuItem(EndRoot + "Thắng, không lên bậc", true)]
    [MenuItem(EndRoot + "Thua, tụt bậc: Gold III xuống Silver I", true)]
    static bool IsInMatch() => Fake != null && Fake.InMatch;

    /// <summary>Không cần vào trận: chạm để sang bậc kế tiếp, từ Bronze II tới Master.</summary>
    [MenuItem(Root + "Xem màn thăng hạng của cả 15 lần lên bậc")]
    static void PreviewAll() => Preview(1);

    static void Preview(int rank)
    {
        if (!Application.isPlaying || rank >= RankLadder.Count) return;
        CueCatalog.Cue reward = System.Array.Find(CueCatalog.All,
            c => c.Unlock == CueCatalog.Unlock.Rank && RankLadder.Find(c.RankEn) == rank);
        RankUpScreen.Show(RankLadder.Start(rank) - 9, RankLadder.Start(rank) + 6, reward, () => EditorApplication.delayCall += () => WaitThenPreview(rank + 1));
    }

    static void WaitThenPreview(int rank)
    {
        if (Application.isPlaying && RankUpScreen.IsOpen) EditorApplication.delayCall += () => WaitThenPreview(rank);
        else Preview(rank);
    }

    [MenuItem(Root + "Xem màn thăng hạng của cả 15 lần lên bậc", true)]
    [MenuItem(Root + "Đối thủ mất mạng 8 giây", true)]
    [MenuItem(Root + "Đối thủ rời trận", true)]
    [MenuItem(Root + "Trận sau: chạm 1 điểm, 15 giây mỗi lượt", true)]
    [MenuItem(Root + "Trận sau: chờ tìm rất lâu", true)]
    static bool IsPlaying() => Fake != null;
}
