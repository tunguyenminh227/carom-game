using System;
using System.Collections.Generic;
using Carom.Shared;
using UnityEngine;

/// <summary>
/// Một trận Ranked trên bàn (task 66): đổi lượt, đồng hồ, phát cú của hai bên, đọc mọi thứ từ
/// <see cref="IRankedService"/>. Dùng lại bàn, camera, cách ngắm và <see cref="ShotPlayer"/> của phần giải
/// thế, không sửa scene CaromTable: <see cref="PuzzleLoader"/> tạo prefab này khi vào bàn để đánh Ranked.
/// Giao diện ở <see cref="RankedMatchHud"/> và <see cref="RankedResultPanel"/> chỉ đọc trạng thái ở đây.
/// </summary>
public class RankedMatch : MonoBehaviour
{
    public enum Phase
    {
        MyTurn,
        /// <summary>Đối thủ đang ngắm.</summary>
        TheirTurn,
        /// <summary>Bi đang chạy, hoặc đang đợi server trả kết quả.</summary>
        BallsRunning,
        Over
    }

    const string PrefabPath = "Ranked/RankedMatch";

    [SerializeField] RankedMatchHud hud;
    [SerializeField] RankedResultPanel result;

    /// <summary>Đổi lượt, đổi điểm, mất mạng, hết trận...</summary>
    public event Action Changed;

    public MatchStart Match { get; private set; }
    public MatchTurn Turn { get; private set; }
    public Phase CurrentPhase { get; private set; } = Phase.BallsRunning;
    public float TimeLeft { get; private set; }
    /// <summary>Lượt trước vừa mất vì hết giờ.</summary>
    public bool JustTimedOut { get; private set; }
    public bool OpponentAway { get; private set; }
    public bool ConnectionLost { get; private set; }
    /// <summary>Giây còn chờ người mất mạng.</summary>
    public float AwayLeft { get; private set; }

    public SettingsOverlay Settings { get; private set; }

    PuzzleSession table;
    ShotPlayer shotPlayer;
    AimController aim;
    ShotHud shotHud;
    PowerPullBar powerBar;
    OpponentCue opponentCue;
    IRankedService service;

    // Kết quả đã nhận nhưng bi trên màn hình chưa chạy xong.
    readonly Queue<Action> waiting = new Queue<Action>();

    /// <summary>false là chưa có trận nào ghép, ví dụ mở thẳng scene CaromTable trong Editor.</summary>
    public static bool TryCreate(PuzzleSession table)
    {
        if (table == null || RankedClient.Match == null) return false;
        var prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Thiếu prefab Resources/" + PrefabPath + ". Chạy menu Carom/Ranked/Dựng giao diện Ranked.");
            return false;
        }
        Instantiate(prefab).GetComponent<RankedMatch>().Begin(table);
        return true;
    }

    void Begin(PuzzleSession session)
    {
        table = session;
        service = RankedClient.Service;
        Match = RankedClient.Match;
        shotPlayer = FindAnyObjectByType<ShotPlayer>();
        aim = FindAnyObjectByType<AimController>();
        shotHud = FindAnyObjectByType<ShotHud>();
        powerBar = FindAnyObjectByType<PowerPullBar>();
        Settings = FindAnyObjectByType<SettingsOverlay>(FindObjectsInactive.Include);
        // Trận online không tạm dừng: bỏ lớp Tạm dừng để [Back] và chuyển ra nền không dừng giờ.
        var pause = FindAnyObjectByType<PauseOverlay>();
        if (pause != null) pause.gameObject.SetActive(false);
        shotHud.RankedMode = true;
        BallId theirBall = Match.yourBall == BallId.White ? BallId.Yellow : BallId.White;
        opponentCue = OpponentCue.Create(transform, Match.opponent.cue, table.CueBallTransform(theirBall));

        shotPlayer.OnShotStarted += OnShotStarted;
        service.OpponentAimed += OnOpponentAimed;
        service.ShotPlayed += OnShotPlayed;
        service.TurnTimedOut += OnTurnTimedOut;
        service.OpponentDropped += OnOpponentDropped;
        service.OpponentReturned += OnOpponentReturned;
        service.ConnectionLost += OnConnectionLost;
        service.ConnectionRestored += OnConnectionRestored;
        service.Ended += OnEnded;

        StartTurn(new MatchTurn { turn = Match.turn, layout = Match.layout, inning = 1 });
        hud.Init(this);
        service.Ready();
    }

    void OnDestroy()
    {
        if (service == null) return;
        if (shotPlayer != null) shotPlayer.OnShotStarted -= OnShotStarted;
        service.OpponentAimed -= OnOpponentAimed;
        service.ShotPlayed -= OnShotPlayed;
        service.TurnTimedOut -= OnTurnTimedOut;
        service.OpponentDropped -= OnOpponentDropped;
        service.OpponentReturned -= OnOpponentReturned;
        service.ConnectionLost -= OnConnectionLost;
        service.ConnectionRestored -= OnConnectionRestored;
        service.Ended -= OnEnded;
    }

    void Update()
    {
        while (waiting.Count > 0 && !shotPlayer.IsPlaying) waiting.Dequeue()();

        if (OpponentAway || ConnectionLost) AwayLeft = Mathf.Max(0f, AwayLeft - Time.unscaledDeltaTime);
        else if (CurrentPhase == Phase.MyTurn || CurrentPhase == Phase.TheirTurn)
        {
            TimeLeft = Mathf.Max(0f, TimeLeft - Time.unscaledDeltaTime);
            // Hết giờ trên máy này thì khoá ngắm ngay, server báo đổi lượt sau.
            if (TimeLeft <= 0f) UpdateAiming();
        }
    }

    void StartTurn(MatchTurn turn)
    {
        Turn = turn;
        CurrentPhase = turn.turn == Match.yourBall ? Phase.MyTurn : Phase.TheirTurn;
        TimeLeft = Match.turnSeconds;
        table.PlaceBalls(turn.layout);
        Vec3 cue = turn.layout.Get(turn.turn), red = turn.layout.red;
        double toRed = Math.Atan2(red.z - cue.z, red.x - cue.x);
        if (CurrentPhase == Phase.MyTurn)
        {
            opponentCue.Hide();
            aim.SetCueBall(table.CueBallTransform(Match.yourBall), Match.yourBall);
            aim.SetAim(toRed, Vector2.zero);
        }
        else opponentCue.Show(toRed);
        UpdateAiming();
        Changed?.Invoke();
    }

    /// <summary>Chỉ lượt mình, còn giờ, có mạng mới ngắm và kéo lực được.</summary>
    void UpdateAiming()
    {
        bool canAim = CurrentPhase == Phase.MyTurn && TimeLeft > 0f && !ConnectionLost && !OpponentAway;
        aim.SetSuspended(!canAim);
        shotHud.RankedAiming = canAim;
        // Tắt thanh lực thì đoạn kéo dở bị huỷ, thả tay sau đó không bắn.
        powerBar.enabled = canAim;
    }

    // Cú của mình: máy phát ngay, đồng thời gửi server.
    void OnShotStarted(ShotResult _)
    {
        if (CurrentPhase != Phase.MyTurn) return;
        RunBalls();
        service.Shoot(shotPlayer.LastShot);
    }

    void RunBalls()
    {
        CurrentPhase = Phase.BallsRunning;
        JustTimedOut = false;
        opponentCue.Hide();
        UpdateAiming();
        Changed?.Invoke();
    }

    void OnOpponentAimed(Shot shot)
    {
        if (CurrentPhase == Phase.TheirTurn) opponentCue.Aim(shot, aim.PowerForSpeed(shot.speed));
    }

    void OnShotPlayed(MatchShot shot)
    {
        if (shot.shooter != Match.yourBall)
            waiting.Enqueue(() =>
            {
                RunBalls();
                shotPlayer.Shoot(shot.shot);
            });
        waiting.Enqueue(() => StartTurn(shot.next));
    }

    void OnTurnTimedOut(MatchTurn next) => waiting.Enqueue(() =>
    {
        JustTimedOut = true;
        StartTurn(next);
    });

    void OnOpponentDropped(float seconds) => SetAway(true, ConnectionLost, seconds);
    void OnOpponentReturned() => SetAway(false, ConnectionLost, AwayLeft);
    void OnConnectionLost(float seconds) => SetAway(OpponentAway, true, seconds);
    void OnConnectionRestored() => SetAway(OpponentAway, false, AwayLeft);

    void SetAway(bool opponent, bool self, float seconds)
    {
        OpponentAway = opponent;
        ConnectionLost = self;
        AwayLeft = seconds;
        UpdateAiming();
        Changed?.Invoke();
    }

    void OnEnded(MatchEnd end)
    {
        // Hết trận vì tỉ số thì xem nốt cú cuối. Vì lý do khác thì dừng ngay.
        if (end.reason == MatchEndReason.Target || end.reason == MatchEndReason.InningLimit)
        {
            waiting.Enqueue(() => ShowResult(end));
            return;
        }
        waiting.Clear();
        shotPlayer.StopPlaying();
        ShowResult(end);
    }

    void ShowResult(MatchEnd end)
    {
        CurrentPhase = Phase.Over;
        shotHud.RankedOver = true;
        OpponentAway = ConnectionLost = false;
        opponentCue.Hide();
        if (Settings != null && Settings.IsOpen) Settings.Close();
        UpdateAiming();
        Changed?.Invoke();
        result.Show(Match, end);
    }

    public void Leave() => service.Leave();
}
