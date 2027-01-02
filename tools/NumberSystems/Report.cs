using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Độ lệch của một bộ trên nhiều cú, đơn vị là nút.</summary>
public sealed class Deviation
{
    public int shots, missed;
    public double rms, p95, worst;
    public string worstAt = "";

    /// <param name="aimFor">Cách tính điểm đánh: công thức gốc hoặc công thức đã bù.</param>
    public static Deviation Measure(NumberSystem system, Func<double, double, double> aimFor, IEnumerable<double> starts,
        IReadOnlyList<double> arrivals, double along, Stroke stroke, AimLine line = AimLine.Diamond)
    {
        var result = new Deviation();
        var all = new List<double>();
        foreach (double start in starts)
            foreach (double arrive in arrivals)
            {
                // Chưa bù mà điểm đánh ra ngoài thang thì cú đó không có trong bộ số.
                if (!Playable(system, start, arrive)) continue;
                double aim = aimFor(start, arrive);
                result.shots++;
                double off = system.aim.Locate(aim, out _)
                    ? system.NodesOff(NumberRunner.Arrival(system, start, aim, stroke, line, along), arrive) : double.NaN;
                if (double.IsNaN(off)) { result.missed++; continue; }
                all.Add(off);
                if (off <= result.worst) continue;
                result.worst = off;
                result.worstAt = FormattableString.Invariant($"{start} về {arrive}");
            }
        all.Sort();
        if (all.Count == 0) return result;
        result.rms = Math.Sqrt(all.Average(x => x * x));
        result.p95 = all[Math.Min(all.Count - 1, (int)(all.Count * 0.95))];
        return result;
    }

    /// <summary>Cú có đường đi thật: điểm đánh nằm trên thang và không quá sát góc.</summary>
    public static bool Playable(NumberSystem system, double start, double arrive)
    {
        if (system.allowed != null && !system.allowed(start, arrive)) return false;
        foreach (double aim in new[] { system.aimFor(start, arrive), system.gameAim(start, arrive) })
        {
            if (!system.aim.Locate(aim, out _)) return false;
            if (aim < system.aimMin) return false;
        }
        return true;
    }

    public override string ToString() => FormattableString.Invariant(
        $"{shots} cú, hỏng {missed}, rms {rms:0.00} nút, 95% dưới {p95:0.00}, lớn nhất {worst:0.00} ({worstAt})");
}
