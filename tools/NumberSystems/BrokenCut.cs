using System;
using System.Collections.Generic;
using System.Linq;
using Carom.Core;
using Carom.Shared;
using static Carom.Shared.CushionId;

/// <summary>Cúp gãy Hàn Quốc: chạm 1/4 bi cadre rồi đi Dài - Dài - Ngắn - Dài. Bộ này tính ép phê chứ không tính
/// điểm đánh, và phải có bi cadre, nên không khai chung kiểu với <see cref="NumberSystem"/>.</summary>
public static class BrokenCut
{
    public const double Speed = 3, Top = 0.2, EpUnit = 0.15;

    /// <summary>Góc bi cái: 0 ở giữa băng dưới, 4 ở góc, rồi 5, 6, 8 ở ba nút băng phải.</summary>
    public static readonly NumberScale Start = NumberSystem.Scale(ScaleRead.Start,
        (Bottom, 4, 0), (Bottom, 8, 4), (Right, 0, 4), (Right, 1, 5), (Right, 2, 6), (Right, 3, 8));

    /// <summary>Ép phê theo nguồn. Dương là ép bên trái, thuận chiều bi chạy.</summary>
    public static double Spin(double cadre, double angle, double arrive) => cadre + arrive - angle;

    /// <summary>Số ở băng trên lúc chạm lần thứ hai, tức băng thứ 4. NaN là đi sai đường.</summary>
    /// <param name="cadre">Nút của bi cadre, đếm từ góc trái.</param>
    /// <param name="gap">Tâm bi cadre cách mép băng trên, mét.</param>
    public static double Arrival(double cadre, double angle, double spin, double gap)
    {
        const double distance = 0.7;
        var ball = new Vec3(cadre * RailNodes.Spacing - TableSpec.Length / 2, 0, TableSpec.Width / 2 - gap);
        Start.Locate(angle, out RailPoint at);
        Vec3 from = NumberRunner.Point(at, AimLine.Diamond);
        double line = Math.Atan2(ball.z - from.z, ball.x - from.x);
        var cue = new Vec3(ball.x - distance * Math.Cos(line), 0, ball.z - distance * Math.Sin(line));
        // Chạm 1/4: hai tâm lệch nhau 1,5 bán kính. Bi cái đi qua phía trên bi cadre.
        double aim = line - Math.Asin(1.5 * TableSpec.BallRadius / distance);

        var physics = new PhysicsParams();
        var shot = new Shot { cueBall = BallId.White, angle = Angles.Normalize(aim), speed = Speed, sideSpin = -spin * EpUnit, topSpin = Top };
        var simulator = new Simulator(CueStrike.Apply(cue, shot, physics), new BallState { position = ball },
            new BallState { position = new Vec3(100, 0, 100) }, physics);
        simulator.Run();
        if (simulator.collisions.Count == 0 || simulator.collisions[0].kind == CollisionKind.Cushion) return double.NaN;
        List<ShotCollision> rails = simulator.collisions.Where(c => c.kind == CollisionKind.Cushion && c.ball == BallId.White).ToList();
        return rails.Count >= 4 && rails.Take(4).Select(r => r.cushion).SequenceEqual(new[] { CushionId.Top, Bottom, Left, CushionId.Top })
            ? RailNodes.At(CushionId.Top, rails[3].position).node : double.NaN;
    }
}
