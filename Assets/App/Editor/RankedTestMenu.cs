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

    [MenuItem(Root + "Đối thủ mất mạng 8 giây", true)]
    [MenuItem(Root + "Đối thủ rời trận", true)]
    [MenuItem(Root + "Trận sau: chạm 1 điểm, 15 giây mỗi lượt", true)]
    [MenuItem(Root + "Trận sau: chờ tìm rất lâu", true)]
    static bool IsPlaying() => Fake != null;
}
