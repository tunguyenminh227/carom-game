using System;
using System.Collections.Generic;
using System.Linq;
using Carom.Core;
using Carom.Shared;

/// <summary>Điểm đầu và điểm đánh đọc ở đâu trên thành bàn.</summary>
public enum AimLine
{
    /// <summary>Đường ngắm kéo dài tới hàng nút trên gỗ. Bài học trong game đọc kiểu này.</summary>
    Diamond,
    /// <summary>Đường ngắm cắt mép băng.</summary>
    CushionEdge,
    /// <summary>Tâm bi lúc chạm băng.</summary>
    BallContact
}

/// <summary>Một cách đánh: lực, ép phê, trô. Ép phê dương là thuận chiều đi của đường bi.</summary>
public struct Stroke
{
    public double speed, side, top;
    public Stroke(double speed, double side, double top) { this.speed = speed; this.side = side; this.top = top; }
    public override string ToString() => FormattableString.Invariant($"{speed:0.0#} m/s, ép {side:0.00}, trô {top:0.00}");
}

/// <summary>Kết quả một cú chỉ có bi cái trên bàn.</summary>
public sealed class CueRun
{
    /// <summary>Các lần chạm băng theo thứ tự, đếm như luật ăn điểm.</summary>
    public readonly List<ShotCollision> cushions = new List<ShotCollision>();
}

/// <summary>Một bộ số: thang số ở từng băng, thứ tự băng, công thức.</summary>
public sealed class NumberSystem
{
    public string id, name;
    public NumberScale start, aim, arrival;
    public CushionId[] route;
    /// <summary>Cách đánh đã chốt cho bộ này.</summary>
    public Stroke stroke;
    /// <summary>Điểm đánh theo công thức trong tài liệu, từ điểm đầu và điểm trúng.</summary>
    public Func<double, double, double> aimFor;
    /// <summary>Điểm đánh dùng trong game: đã cộng bảng bù.</summary>
    public Func<double, double, double> gameAim;
    /// <summary>Vùng bộ số dùng được.</summary>
    public double startMin, startMax, arriveMin, arriveMax;
    /// <summary>Số ứng với một nút ở băng trúng, để đổi độ lệch sang phần nút.</summary>
    public double perNode;
    /// <summary>Bước của bảng khi đo, theo số.</summary>
    public double startStep = 1, arriveStep = 1;
    /// <summary>Cặp điểm đầu, điểm trúng nào có thật. null là mọi cặp trong vùng dùng.</summary>
    public Func<double, double, bool> allowed;
    /// <summary>Điểm trúng đọc ở băng thứ mấy.</summary>
    public int arriveCushion = 3;
    /// <summary>Điểm đánh nhỏ nhất còn đánh được, sát góc hơn thì bi chạm hai băng gần như cùng lúc.</summary>
    public double aimMin = double.NegativeInfinity;
    /// <summary>Bước dò điểm đánh trong <see cref="NumberRunner.SolveAim"/>, 0 là lấy 1/20 <see cref="perNode"/>.</summary>
    public double aimStep;

    /// <summary>Điểm trúng lệch bao nhiêu nút. Tính theo chỗ trên băng vì có thang không chia đều.</summary>
    public double NodesOff(double got, double want) =>
        arrival.Locate(got, out RailPoint a) && arrival.Locate(want, out RailPoint b) && a.rail == b.rail
            ? Math.Abs(a.node - b.node) : Math.Abs(got - want) / perNode;

    public static NumberScale Scale(ScaleRead read, params (CushionId rail, double node, double number)[] marks) => new NumberScale
    {
        read = read,
        marks = marks.Select(m => new RailNumber { rail = m.rail, node = m.node, number = m.number }).ToArray()
    };

    public RailPoint StartAt(double number) => Locate(start, number, "điểm đầu");
    public RailPoint AimAt(double number) => Locate(aim, number, "điểm đánh");

    private static RailPoint Locate(NumberScale scale, double number, string what) =>
        scale.Locate(number, out RailPoint at) ? at : throw new ArgumentException($"Không có {what} {number}.");
}

/// <summary>Chạy bi cái một mình trên bàn rồi đọc số ở các băng.</summary>
public static class NumberRunner
{
    private const double Far = 100;

    private static double Offset(AimLine line) =>
        line == AimLine.Diamond ? RailNodes.RowOffset : line == AimLine.CushionEdge ? 0 : -TableSpec.CushionContactDistance;

    /// <summary>Điểm của một số trên đường đọc đã chọn. Góc bàn không có nút nên luôn lấy đúng góc của mép băng,
    /// nhờ vậy số ở góc không nhảy khi đổi từ băng dài sang băng ngắn.</summary>
    public static Vec3 Point(RailPoint at, AimLine line)
    {
        bool corner = at.node == 0 || at.node == (RailNodes.IsLong(at.rail) ? RailNodes.LongNodes : RailNodes.ShortNodes);
        double along = at.node * RailNodes.Spacing, off = corner ? 0 : Offset(line);
        double x = TableSpec.Length / 2 + off, z = TableSpec.Width / 2 + off;
        switch (at.rail)
        {
            case CushionId.Top: return new Vec3(along - TableSpec.Length / 2, 0, z);
            case CushionId.Bottom: return new Vec3(along - TableSpec.Length / 2, 0, -z);
            case CushionId.Left: return new Vec3(-x, 0, along - TableSpec.Width / 2);
            default: return new Vec3(x, 0, along - TableSpec.Width / 2);
        }
    }

    /// <summary>Đặt bi cái trên đường nối điểm đầu với điểm đánh, cách băng sau một đoạn tính theo phần đường đi được.</summary>
    /// <param name="along">0 là sát băng phía sau, 1 là sát băng phía trước.</param>
    public static Vec3 Place(Vec3 from, Vec3 to, double along)
    {
        double Limit(double a, double d, double max) => d == 0 ? double.PositiveInfinity : ((d > 0 ? max : -max) - a) / d;
        double dx = to.x - from.x, dz = to.z - from.z;
        double exit = Math.Min(Limit(from.x, dx, TableSpec.MaxBallX), Limit(from.z, dz, TableSpec.MaxBallZ));
        double enter = -Math.Min(Limit(from.x, -dx, TableSpec.MaxBallX), Limit(from.z, -dz, TableSpec.MaxBallZ));
        double t = enter + (exit - enter) * along;
        return new Vec3(from.x + dx * t, 0, from.z + dz * t);
    }

    /// <summary>Chạy một cú. Hai bi kia đặt xa ngoài bàn nên không cản đường.</summary>
    public static CueRun Shoot(Vec3 cue, double angle, Stroke stroke)
    {
        var physics = new PhysicsParams();
        var shot = new Shot { cueBall = BallId.White, angle = Angles.Normalize(angle), speed = stroke.speed, sideSpin = stroke.side, topSpin = stroke.top };
        var simulator = new Simulator(CueStrike.Apply(cue, shot, physics),
            new BallState { position = new Vec3(Far, 0, Far) }, new BallState { position = new Vec3(Far, 0, -Far) }, physics);
        simulator.Run();
        var run = new CueRun();
        CushionId? last = null;
        foreach (ShotCollision hit in simulator.collisions)
        {
            if (hit.cushion != last || hit.strength >= LessonJudge.MinRepeatStrength) run.cushions.Add(hit);
            last = hit.cushion;
        }
        return run;
    }

    public static CueRun Shoot(NumberSystem system, double start, double aim, Stroke stroke, AimLine line = AimLine.Diamond, double along = 0.15)
    {
        Vec3 from = Point(system.StartAt(start), line), to = Point(system.AimAt(aim), line);
        return Shoot(Place(from, to, along), Math.Atan2(to.z - from.z, to.x - from.x), stroke);
    }

    /// <summary>Điểm đánh thật sự cần để bi tới điểm trúng, tìm bằng cách chia đôi quanh công thức gốc. NaN là không có.</summary>
    public static double SolveAim(NumberSystem system, double start, double arrive, Stroke stroke, AimLine line = AimLine.Diamond, double along = 0.15)
    {
        double guess = system.aimFor(start, arrive), step = system.aimStep > 0 ? system.aimStep : system.perNode / 20, best = double.NaN;
        double previous = double.NaN, previousAim = 0;
        for (int i = -40; i <= 40; i++)
        {
            double aim = guess + i * step;
            double off = system.aim.Locate(aim, out _) ? Arrival(system, start, aim, stroke, line, along) - arrive : double.NaN;
            if (!double.IsNaN(previous) && !double.IsNaN(off) && off * previous <= 0 && off != previous)
            {
                double found = previousAim + (aim - previousAim) * previous / (previous - off);
                if (double.IsNaN(best) || Math.Abs(found - guess) < Math.Abs(best - guess)) best = found;
            }
            previous = off;
            previousAim = aim;
        }
        return best;
    }

    /// <summary>Số ở băng thứ n. NaN là bi không đi đúng thứ tự băng hoặc không tới.</summary>
    public static double Arrival(NumberSystem system, CueRun run)
    {
        int cushion = system.arriveCushion;
        if (run.cushions.Count < cushion) return double.NaN;
        for (int i = 0; i < cushion; i++) if (run.cushions[i].cushion != system.route[i]) return double.NaN;
        ShotCollision hit = run.cushions[cushion - 1];
        return system.arrival.Read(RailNodes.At(hit.cushion, hit.position));
    }

    public static double Arrival(NumberSystem system, double start, double aim, Stroke stroke, AimLine line = AimLine.Diamond, double along = 0.15) =>
        Arrival(system, Shoot(system, start, aim, stroke, line, along));
}
