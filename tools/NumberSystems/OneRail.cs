using System;
using Carom.Core;
using Carom.Shared;

/// <summary>Ép phê nghịch trên một băng: bi vào xiên bao nhiêu nút thì ra xiên bao nhiêu nút. Một nút ở đây
/// tính trên cả bề ngang bàn (băng dài) hoặc cả chiều dài bàn (băng ngắn).</summary>
public static class OneRail
{
    /// <returns>Dương là bi đi tiếp, 0 là bật thẳng, âm là bật ngược lại phía vừa tới. NaN là không có lần chạm thứ hai.</returns>
    public static double Out(bool longRail, double nodesIn, double reverse, double speed = 3.5, double top = 0.2)
    {
        double across = longRail ? RailNodes.ShortNodes : RailNodes.LongNodes;
        double distance = longRail ? 1.2 : 2;
        // Bi chạm giữa băng, đi theo chiều kim đồng hồ nên ép nghịch là số âm.
        double slide = nodesIn / across * distance;
        Vec3 cue = longRail ? new Vec3(-slide, 0, TableSpec.MaxBallZ - distance) : new Vec3(TableSpec.MaxBallX - distance, 0, slide);
        double angle = longRail ? Math.Atan2(distance, slide) : Math.Atan2(-slide, distance);
        CueRun run = NumberRunner.Shoot(cue, angle, new Stroke(speed, -reverse, top));
        if (run.cushions.Count < 2) return double.NaN;
        Vec3 a = run.cushions[0].position, b = run.cushions[1].position;
        return longRail ? (b.x - a.x) / (a.z - b.z) * across : (a.z - b.z) / (a.x - b.x) * across;
    }

    /// <summary>Góc vào (nút) mà ép nghịch này vừa đủ làm bi bật thẳng ra.</summary>
    public static double StraightOut(bool longRail, double reverse)
    {
        double low = 0.2, high = 3.4;
        for (int i = 0; i < 30; i++)
        {
            double middle = (low + high) / 2;
            if (Out(longRail, middle, reverse) < 0) low = middle; else high = middle;
        }
        return (low + high) / 2;
    }
}
