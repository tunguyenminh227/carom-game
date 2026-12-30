using System;
using Carom.Shared;

/// <summary>Người chơi như bảng điểm và bảng xếp hạng cần.</summary>
public class RankedPlayer
{
    public string name;
    public int rating;
    /// <summary>Cây cơ đang dùng (<see cref="CueCatalog"/>), trống là cây mặc định.</summary>
    public string cue;
}

public class RankedProfile : RankedPlayer
{
    public int wins, losses;
    /// <summary>Dương là chuỗi thắng, âm là chuỗi thua.</summary>
    public int streak;
    /// <summary>Hạng trên bảng xếp hạng, 1 là cao nhất.</summary>
    public int place;
}

/// <summary>Trận vừa ghép. Gói "start" của server mới có yourBall, turn, layout; phần còn lại task 59, 67 thêm.</summary>
public class MatchStart
{
    public RankedPlayer opponent;
    public BallId yourBall;
    public BallId turn;
    public BallLayout layout;
    /// <summary>Ai chạm số điểm này trước thì thắng.</summary>
    public int target;
    public float turnSeconds;
}

/// <summary>Tình hình trận ngay trước một lượt.</summary>
public class MatchTurn
{
    public BallId turn;
    public BallLayout layout;
    public int mine, theirs;
    /// <summary>Lượt cơ, 1 là lượt đầu. Cả hai đánh xong mới tăng.</summary>
    public int inning;
}

/// <summary>Một cú đã được chấm (gói "result"), của mình hoặc của đối thủ.</summary>
public class MatchShot
{
    public BallId shooter;
    public Shot shot;
    public MatchTurn next;
}

public enum MatchEndReason
{
    /// <summary>Có người chạm đủ điểm.</summary>
    Target,
    /// <summary>Hết số lượt cơ, hơn điểm thì thắng.</summary>
    InningLimit,
    /// <summary>Để hết giờ hai lượt liền.</summary>
    TimedOut,
    Left,
    /// <summary>Mất mạng quá lâu.</summary>
    LostConnection
}

public class MatchEnd
{
    public bool won;
    public MatchEndReason reason;
    public int mine, theirs, innings, bestRun;
    public int ratingBefore, ratingAfter;
    /// <summary>
    /// Id cây cơ (<see cref="CueCatalog"/>) được thưởng vì trận này lên tới bậc của nó, trống là không có. Server
    /// giữ sổ đã thưởng: mỗi tài khoản chỉ báo một lần, tụt bậc rồi lên lại thì để trống.
    /// </summary>
    public string rewardCue;
}

/// <summary>
/// Mọi thứ giao diện Ranked cần từ server (task 66). Giao diện chỉ gọi lớp này, nên task 67 viết một bản
/// nối server thật rồi thay <see cref="FakeRankedService"/> trong <see cref="RankedClient"/> là xong.
/// Mọi sự kiện phải bắn trên luồng chính.
/// </summary>
public interface IRankedService
{
    bool IsOnline { get; }
    RankedProfile Profile { get; }
    RankedPlayer[] Leaderboard { get; }

    /// <summary>Luật hiện trên nút Tìm trận trước khi ghép.</summary>
    int Target { get; }
    float TurnSeconds { get; }

    void Search();
    void CancelSearch();
    /// <summary>Bàn đã tải xong, đồng hồ lượt đầu bắt đầu chạy.</summary>
    void Ready();
    void Shoot(Shot shot);
    /// <summary>Rời trận, tính là thua.</summary>
    void Leave();
    /// <summary>Gọi mỗi khung hình.</summary>
    void Tick(float deltaTime);

    event Action<MatchStart> Found;
    /// <summary>
    /// Đối thủ đang ngắm tới đâu, khoảng 10 lần mỗi giây. <c>speed</c> là lực đang kéo, 0 khi chưa kéo.
    /// Chỉ để vẽ cây cơ của họ, không dùng để tính cú đánh.
    /// </summary>
    event Action<Shot> OpponentAimed;
    event Action<MatchShot> ShotPlayed;
    /// <summary>Người đang đánh hết giờ. Tham số là lượt kế tiếp.</summary>
    event Action<MatchTurn> TurnTimedOut;
    /// <summary>Đối thủ mất mạng. Tham số là số giây còn chờ.</summary>
    event Action<float> OpponentDropped;
    event Action OpponentReturned;
    /// <summary>Máy này mất mạng. Tham số là số giây còn được nối lại.</summary>
    event Action<float> ConnectionLost;
    event Action ConnectionRestored;
    event Action<MatchEnd> Ended;
}
