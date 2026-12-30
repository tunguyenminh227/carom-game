using System;
using System.Collections.Generic;
using Carom.Core;
using Carom.Shared;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Server và đối thủ giả để đi hết luồng Ranked (task 66). Luật: chạm <see cref="Target"/> điểm trước thì
/// thắng; hết <see cref="MaxInnings"/> lượt cơ thì hơn điểm thắng, bằng điểm thì ai tới số điểm đó trước
/// thắng, chưa ai ghi thì đánh tiếp tới khi có người ghi. Hết giờ hai lượt liền thì thua.
///
/// Cứ bốn trận thì trận thứ hai đối thủ mất mạng rồi quay lại, trận thứ ba đối thủ bỏ trận. Máy mất mạng
/// thật (bật chế độ máy bay) thì hiện màn mất mạng. Điểm chỉ giữ tới khi tắt game.
/// </summary>
public class FakeRankedService : IRankedService
{
    public const int MaxInnings = 20;
    public const float ReconnectSeconds = 30f;

    enum State { Idle, Searching, Found, BallsRunning, Turn, Over }
    enum Script { Normal, DropsAndReturns, Leaves }

    static readonly RankedPlayer[] Opponents =
    {
        new RankedPlayer { name = "Hai Dang", rating = 1295, cue = "burgundy-velvet" },
        new RankedPlayer { name = "Bao Chau", rating = 1241, cue = "ivory-crown" },
        new RankedPlayer { name = "Gia Huy", rating = 1322, cue = "ebony-night" },
        new RankedPlayer { name = "Ngoc Mai", rating = 1207 }
    };

    public event Action<MatchStart> Found;
    public event Action<Shot> OpponentAimed;
    public event Action<MatchShot> ShotPlayed;
    public event Action<MatchTurn> TurnTimedOut;
    public event Action<float> OpponentDropped;
    public event Action OpponentReturned;
    public event Action<float> ConnectionLost;
    public event Action ConnectionRestored;
    public event Action<MatchEnd> Ended;

    public bool IsOnline => !ForceOffline && Application.internetReachability != NetworkReachability.NotReachable;
    public int Target { get; set; } = 5;
    public float TurnSeconds { get; set; } = 40f;

    // Để thử trong Editor (RankedTestMenu).
    public bool ForceOffline;
    /// <summary>Giây chờ ghép, âm là ngẫu nhiên.</summary>
    public float SearchSeconds = -1f;
    /// <summary>Đối thủ nghĩ bao lâu, âm là ngẫu nhiên.</summary>
    public float ThinkSeconds = -1f;
    /// <summary>Phần cú đối thủ cố đánh ăn điểm.</summary>
    public float Skill = 0.4f;

    public RankedProfile Profile { get; } = new RankedProfile
        { name = "Player 4821", rating = 1268, wins = 34, losses = 21, streak = 3, place = 1284 };

    public RankedPlayer[] Leaderboard { get; } =
    {
        new RankedPlayer { name = "Minh Khoa", rating = 2145 },
        new RankedPlayer { name = "Lan Anh", rating = 2096 },
        new RankedPlayer { name = "Duc Huy", rating = 2031 },
        new RankedPlayer { name = "Thu Ha", rating = 1944 },
        new RankedPlayer { name = "Quoc Bao", rating = 1902 }
    };

    const BallId Me = BallId.White, Bot = BallId.Yellow;

    State state = State.Idle;
    Script script;
    int matchCount;
    RankedPlayer opponent;
    float timer;

    BallId turn;
    BallLayout layout;
    int turnsDone, shotsDone;
    readonly int[] score = new int[2], run = new int[2], bestRun = new int[2], missedClock = new int[2];
    /// <summary>Người tới số điểm hiện tại của mình trước, dùng khi hết lượt mà bằng điểm.</summary>
    BallId leader;

    // Đối thủ nghĩ: mỗi khung hình thử một cú.
    float thinkLeft;
    bool wantsPoint, hasScoring;
    Shot scoringShot, plainShot;

    // Cây cơ của đối thủ: ngó qua vài hướng, chốt cú rồi mới kéo lực.
    const float AimInterval = 0.1f, SettleSeconds = 2.2f, PullSeconds = 0.9f;
    Shot aim, chosenShot;
    bool chosen;
    double lookAngle;
    float lookLeft, aimLeft;

    bool opponentAway, scriptDone, selfAway;
    float awayLeft, awayTotal;

    int Inning => turnsDone / 2 + 1;

    public void Search()
    {
        state = State.Searching;
        timer = SearchSeconds >= 0f ? SearchSeconds : Random.Range(3f, 7f);
    }

    public void CancelSearch()
    {
        if (state == State.Searching || state == State.Found) state = State.Idle;
    }

    void StartMatch()
    {
        opponent = Opponents[matchCount % Opponents.Length];
        script = matchCount % 4 == 1 ? Script.DropsAndReturns : matchCount % 4 == 2 ? Script.Leaves : Script.Normal;
        matchCount++;

        turn = Me;
        layout = new BallLayout(new Vec3(-TableSpec.Length / 4, 0, 0.1), new Vec3(-TableSpec.Length / 4, 0, -0.1),
            new Vec3(TableSpec.Length / 4, 0, 0));
        turnsDone = shotsDone = 0;
        for (int i = 0; i < 2; i++) score[i] = run[i] = bestRun[i] = missedClock[i] = 0;
        leader = Me;
        opponentAway = scriptDone = selfAway = false;
        state = State.Found;
        Found?.Invoke(new MatchStart
        {
            opponent = opponent, yourBall = Me, turn = turn, layout = layout, target = Target, turnSeconds = TurnSeconds
        });
    }

    public void Ready()
    {
        if (state == State.Found) BeginTurn();
    }

    void BeginTurn()
    {
        state = State.Turn;
        timer = TurnSeconds;
        if (turn != Bot) return;
        thinkLeft = ThinkSeconds >= 0f ? ThinkSeconds : Random.Range(4f, 9f);
        wantsPoint = Random.value < Skill;
        hasScoring = chosen = false;
        plainShot = RandomShot();
        aim = new Shot { cueBall = Bot, angle = Angles.Normalize(Math.Atan2(layout.red.z - layout.yellow.z, layout.red.x - layout.yellow.x)) };
        lookAngle = aim.angle;
        lookLeft = 0.2f;
        aimLeft = 0f;
    }

    public void Shoot(Shot shot)
    {
        // Bi trên máy người chơi có thể dừng sớm hơn ở đây, nên cú đánh ngay lúc đó vẫn được nhận.
        bool canShoot = state == State.Turn || state == State.BallsRunning;
        if (canShoot && turn == Me && !selfAway && shot.IsValid()) Play(shot);
    }

    void Play(Shot shot)
    {
        ShotResult result;
        try { result = ShotSimulator.Run(layout, shot); }
        catch (ArgumentException e)
        {
            Debug.LogWarning("Đối thủ giả: cú đánh bị từ chối, " + e.Message);
            if (turn != Bot) return;
            plainShot = RandomShot();
            hasScoring = chosen = false;
            thinkLeft = SettleSeconds;
            return;
        }

        int shooter = (int)turn;
        BallId by = turn;
        shotsDone++;
        missedClock[shooter] = 0;
        layout = result.finalLayout;
        if (result.scored)
        {
            score[shooter]++;
            run[shooter]++;
            bestRun[shooter] = Math.Max(bestRun[shooter], run[shooter]);
            if (score[shooter] > score[1 - shooter]) leader = by;
        }
        else PassTurn();

        // Đợi bi chạy xong trên máy người chơi, cộng lúc camera về góc ngắm.
        state = State.BallsRunning;
        timer = Duration(result) + 1f;
        ShotPlayed?.Invoke(new MatchShot { shooter = by, shot = shot, next = Now() });

        if (score[shooter] >= Target) Finish(by, MatchEndReason.Target);
        else if (Inning > MaxInnings && score[0] + score[1] > 0) Finish(leader, MatchEndReason.InningLimit);
    }

    void PassTurn()
    {
        run[(int)turn] = 0;
        turnsDone++;
        turn = turn == Me ? Bot : Me;
    }

    MatchTurn Now() => new MatchTurn
        { turn = turn, layout = layout, mine = score[(int)Me], theirs = score[(int)Bot], inning = Inning };

    public void Leave()
    {
        if (state != State.Idle && state != State.Over && state != State.Searching) Finish(Bot, MatchEndReason.Left);
    }

    void Finish(BallId winner, MatchEndReason reason)
    {
        bool won = winner == Me;
        float expected = 1f / (1f + Mathf.Pow(10f, (opponent.rating - Profile.rating) / 400f));
        End(won, reason, Profile.rating + Mathf.RoundToInt(34f * ((won ? 1f : 0f) - expected)));
    }

    void End(bool won, MatchEndReason reason, int after)
    {
        state = State.Over;
        int before = Profile.rating;
        Profile.rating = after;
        if (won) Profile.wins++; else Profile.losses++;
        Profile.streak = won ? Math.Max(1, Profile.streak + 1) : Math.Min(-1, Profile.streak - 1);
        Profile.place = Math.Max(1, Profile.place - (Profile.rating - before) * 3);
        Ended?.Invoke(new MatchEnd
        {
            won = won, reason = reason, mine = score[(int)Me], theirs = score[(int)Bot],
            innings = reason == MatchEndReason.InningLimit ? turnsDone / 2 : turnsDone / 2 + 1, bestRun = bestRun[(int)Me],
            ratingBefore = before, ratingAfter = after, rewardCue = Reward(RankLadder.For(before), RankLadder.For(after))
        });
    }

    readonly HashSet<string> rewarded = new HashSet<string>();

    /// <summary>Chỉ báo để màn thăng hạng hiện, không mở khoá cây trên máy: bậc ở đây là giả.</summary>
    string Reward(int before, int after)
    {
        foreach (CueCatalog.Cue cue in CueCatalog.All)
        {
            if (cue.Unlock != CueCatalog.Unlock.Rank || CueCatalog.IsOwned(cue)) continue;
            int rank = RankLadder.Find(cue.RankEn);
            if (rank > before && rank <= after && rewarded.Add(cue.Id)) return cue.Id;
        }
        return null;
    }

    public bool InMatch => state == State.Turn || state == State.BallsRunning;

    /// <summary>Hết trận ngay với điểm trước và sau cho sẵn, để thử màn kết quả và màn thăng hạng.</summary>
    public void EndNow(int before, int after)
    {
        if (!InMatch) return;
        Profile.rating = before;
        End(after > before, after > before ? MatchEndReason.Left : MatchEndReason.TimedOut, after);
    }

    /// <summary>Quên các cây đã báo thưởng, để thử lại.</summary>
    public void ForgetRewards() => rewarded.Clear();

    public void Tick(float deltaTime)
    {
        if (state == State.Searching)
        {
            timer -= deltaTime;
            if (timer <= 0f && IsOnline) StartMatch();
            return;
        }
        if (state != State.Turn && state != State.BallsRunning) return;
        if (TickConnection(deltaTime)) return;

        timer -= deltaTime;
        if (state == State.BallsRunning)
        {
            if (timer <= 0f) BeginTurn();
            return;
        }
        if (turn == Bot) Think(deltaTime);
        else if (timer <= 0f) TimeOut();
    }

    /// <summary>true là đang có người mất mạng, trận đứng lại.</summary>
    bool TickConnection(float deltaTime)
    {
        if (!IsOnline || selfAway)
        {
            if (!selfAway)
            {
                selfAway = true;
                awayLeft = ReconnectSeconds;
                ConnectionLost?.Invoke(awayLeft);
            }
            else if (IsOnline)
            {
                selfAway = false;
                ConnectionRestored?.Invoke();
                return false;
            }
            awayLeft -= deltaTime;
            if (awayLeft <= 0f) Finish(Bot, MatchEndReason.LostConnection);
            return true;
        }

        if (opponentAway)
        {
            awayLeft -= deltaTime;
            awayTotal += deltaTime;
            if (awayLeft <= 0f) Finish(Me, MatchEndReason.LostConnection);
            else if (script != Script.Normal && awayTotal >= 8f)
            {
                opponentAway = false;
                OpponentReturned?.Invoke();
            }
            return opponentAway || state == State.Over;
        }

        if (!scriptDone && script != Script.Normal && state == State.Turn && turn == Bot && shotsDone >= 3)
        {
            scriptDone = true;
            if (script == Script.Leaves) Finish(Me, MatchEndReason.Left);
            else DropOpponent();
            return true;
        }
        return false;
    }

    public void DropOpponent()
    {
        opponentAway = true;
        awayTotal = 0f;
        awayLeft = ReconnectSeconds;
        OpponentDropped?.Invoke(awayLeft);
    }

    /// <summary>Đối thủ bỏ trận ngay, để thử.</summary>
    public void OpponentLeaves()
    {
        if (InMatch) Finish(Me, MatchEndReason.Left);
    }

    void TimeOut()
    {
        missedClock[(int)turn]++;
        BallId late = turn;
        if (missedClock[(int)turn] >= 2)
        {
            Finish(late == Me ? Bot : Me, MatchEndReason.TimedOut);
            return;
        }
        PassTurn();
        if (Inning > MaxInnings && score[0] + score[1] > 0)
        {
            Finish(leader, MatchEndReason.InningLimit);
            return;
        }
        TurnTimedOut?.Invoke(Now());
        BeginTurn();
    }

    void Think(float deltaTime)
    {
        thinkLeft -= deltaTime;
        if (wantsPoint && !hasScoring && !chosen)
        {
            Shot attempt = RandomShot();
            try
            {
                if (ShotSimulator.Run(layout, attempt).scored) { scoringShot = attempt; hasScoring = true; }
            }
            catch (ArgumentException) { }
        }
        if (!chosen && thinkLeft <= SettleSeconds)
        {
            chosen = true;
            chosenShot = hasScoring ? scoringShot : plainShot;
            lookAngle = chosenShot.angle;
        }
        MoveAim(deltaTime);
        if (thinkLeft <= 0f) Play(chosenShot);
    }

    void MoveAim(float deltaTime)
    {
        lookLeft -= deltaTime;
        if (!chosen && lookLeft <= 0f)
        {
            lookAngle = RandomShot().angle + Random.Range(-0.3f, 0.3f);
            lookLeft = Random.Range(0.9f, 1.8f);
        }
        float ease = 1f - Mathf.Exp(-4f * deltaTime);
        aim.angle = Angles.Normalize(aim.angle + Math.IEEERemainder(lookAngle - aim.angle, 2 * Math.PI) * ease);
        if (chosen)
        {
            aim.sideSpin += (chosenShot.sideSpin - aim.sideSpin) * ease;
            aim.topSpin += (chosenShot.topSpin - aim.topSpin) * ease;
            aim.speed = chosenShot.speed * Mathf.Clamp01((PullSeconds - thinkLeft) / (PullSeconds - 0.25f));
        }
        aimLeft -= deltaTime;
        if (aimLeft > 0f) return;
        aimLeft = AimInterval;
        OpponentAimed?.Invoke(aim);
    }

    /// <summary>Cú nhắm vào một trong hai bi kia, hơi lệch, lực vừa.</summary>
    Shot RandomShot()
    {
        Vec3 from = layout.yellow, to = Random.value < 0.5f ? layout.white : layout.red;
        double angle = Math.Atan2(to.z - from.z, to.x - from.x);
        double distance = Math.Sqrt((to.x - from.x) * (to.x - from.x) + (to.z - from.z) * (to.z - from.z));
        double spread = Math.Asin(Math.Min(1, 1.9 * TableSpec.BallRadius / distance));
        Vector2 spin = Random.insideUnitCircle * (float)(TableSpec.MaxSpinOffset * 0.95);
        return new Shot
        {
            cueBall = Bot,
            angle = Angles.Normalize(angle + Random.Range(-1f, 1f) * spread),
            speed = Random.Range(2.5f, 5.5f),
            sideSpin = spin.x,
            topSpin = spin.y,
            elevation = 0
        };
    }

    static float Duration(ShotResult result) =>
        (float)Math.Max(Last(result.whitePath), Math.Max(Last(result.yellowPath), Last(result.redPath)));

    static double Last(PathPoint[] path) => path.Length == 0 ? 0 : path[path.Length - 1].time;
}
