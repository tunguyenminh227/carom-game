using System;
using System.Globalization;
using System.Linq;
using Carom.Shared;

// Đo các bộ số trên vật lý của game. Chạy: dotnet run -c Release --project tools/NumberSystems
// Vẽ lại sơ đồ: thêm "-- ve docs/bo-so"
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args.Length == 2 && args[0] == "ve")
{
    System.IO.Directory.CreateDirectory(args[1]);
    Diagram.Save(NumberCatalog.Fifty, 45, 20, args[1] + "/bo-50.svg");
    Diagram.Save(NumberCatalog.Half, 6, 2, args[1] + "/chia-doi.svg");
    Diagram.Save(NumberCatalog.ZeroThreeSix, 6, 4, args[1] + "/0-3-6.svg");
    Diagram.Save(NumberCatalog.Tuzul, 15, 7.5, args[1] + "/tuzul.svg");
    Diagram.Save(NumberCatalog.Plus, 30, 60, args[1] + "/plus.svg");
    Diagram.Save(NumberCatalog.ShortLong, 3, 3, args[1] + "/a-bang-ngan-dai.svg");
    Diagram.Save(NumberCatalog.ThreeLong, 1, 7, args[1] + "/a-bang-3-dai.svg");
    Diagram.Save(NumberCatalog.LongLongShort, 7, 6, args[1] + "/cup-be.svg");
    Diagram.Save(NumberCatalog.ReverseCorner, 6, 7.5, args[1] + "/dao.svg");
    Diagram.Save(NumberCatalog.FiftyFourth, 60, 35, args[1] + "/bo-50-bang-4.svg");
    Diagram.Save(NumberCatalog.FiftyFifth, 60, 35, args[1] + "/lang-5-bang.svg");
    return;
}

Console.WriteLine($"physicsVersion {TableSpec.PhysicsVersion}");

double[] Range(double from, double to, double step) =>
    Enumerable.Range(0, (int)Math.Round((to - from) / step) + 1).Select(i => from + i * step).ToArray();

foreach (NumberSystem s in NumberCatalog.All)
{
    double startStep = s.startStep, arriveStep = s.arriveStep;
    double[] starts = Range(s.startMin, s.startMax, startStep), arrivals = Range(s.arriveMin, s.arriveMax, arriveStep);
    // Điểm kiểm nằm giữa các điểm dùng để lập bảng.
    double[] newStarts = starts.SkipLast(1).Select(x => x + startStep / 2).ToArray();
    double[] newArrivals = arrivals.SkipLast(1).Select(x => x + arriveStep / 2).ToArray();

    Console.WriteLine($"\n=== {s.name}: {s.stroke}");
    Console.WriteLine("Công thức gốc theo chỗ đọc số:");
    foreach (AimLine line in Enum.GetValues<AimLine>())
        Console.WriteLine($"  {line,-12} {Deviation.Measure(s, s.aimFor, starts, arrivals, 0.15, s.stroke, line)}");
    Console.WriteLine($"Sau khi bù     {Deviation.Measure(s, s.gameAim, starts, arrivals, 0.15, s.stroke)}");
    foreach (double along in new[] { 0.05, 0.3, 0.55 })
        Console.WriteLine($"Điểm kiểm, bi ở {along:0.00} đường: {Deviation.Measure(s, s.gameAim, newStarts, newArrivals, along, s.stroke)}");

    Console.WriteLine("Người chơi đánh lệch (điểm kiểm, đã bù):");
    Stroke k = s.stroke;
    foreach ((string name, Stroke off) in new[]
    {
        ("lực -20%", new Stroke(k.speed * 0.8, k.side, k.top)), ("lực +20%", new Stroke(k.speed * 1.2, k.side, k.top)),
        ("ép -0,05", new Stroke(k.speed, k.side - 0.05, k.top)), ("ép +0,05", new Stroke(k.speed, k.side + 0.05, k.top)),
        ("trô -0,1", new Stroke(k.speed, k.side, k.top - 0.1)), ("trô +0,1", new Stroke(k.speed, k.side, k.top + 0.1))
    })
        if (off.side * off.side + off.top * off.top <= TableSpec.MaxSpinOffset * TableSpec.MaxSpinOffset)
            Console.WriteLine($"  {name}: {Deviation.Measure(s, s.gameAim, newStarts, newArrivals, 0.15, off)}");

    void Table(string title, Func<double, double, double> cell)
    {
        Console.WriteLine(title + " (hàng: điểm đầu, cột: điểm trúng)");
        Console.WriteLine("      " + string.Join("", arrivals.Select(a => $"{a,7}")));
        foreach (double start in starts) Console.WriteLine($"{start,5} " + string.Join("", arrivals.Select(a => $"{cell(start, a),7:0.00}")));
    }
    Table("Công thức gốc: điểm trúng lệch", (start, arrive) =>
        Deviation.Playable(s, start, arrive) ? NumberRunner.Arrival(s, start, s.aimFor(start, arrive), k) - arrive : double.NaN);
    Table("Điểm đánh cần cộng thêm", (start, arrive) => NumberRunner.SolveAim(s, start, arrive, k) - s.aimFor(start, arrive));
    Table("Sau khi bù: điểm trúng còn lệch", (start, arrive) =>
        Deviation.Playable(s, start, arrive) ? NumberRunner.Arrival(s, start, s.gameAim(start, arrive), k) - arrive : double.NaN);
}

Console.WriteLine($"\n=== 0 - 3 - 6, điểm đầu 4–8, không bù: {Deviation.Measure(NumberCatalog.ZeroThreeSix, NumberCatalog.ZeroThreeSix.aimFor, Range(4, 8, 0.5), Range(1, 7, 0.5), 0.15, NumberCatalog.ZeroThreeSix.stroke)}");

Console.WriteLine("\n=== 3 băng con: ngắm nửa số nút, đổi ép phê (điểm trúng)");
foreach (double side in Range(0, 0.45, 0.05))
    Console.WriteLine($"ép {side:0.00} " + string.Join("", Range(2, 8, 1).Select(start =>
        $"{NumberRunner.Arrival(NumberCatalog.Half, start, start, new Stroke(3, side, 0.2)),7:0.00}")));

Console.WriteLine("\n=== A-băng 3 dài đánh vuông góc: khoảng cách (nút) theo ép phê, 4,5 m/s, trô 0,2");
foreach (double side in Range(0.15, 0.45, 0.05))
    Console.WriteLine($"ép {side:0.00} " + string.Join("", new[] { 0.05, 0.3, 0.55 }.Select(along =>
        $"{NumberRunner.Arrival(NumberCatalog.ThreeLong, 1, 1, new Stroke(4.5, side, 0.2), AimLine.Diamond, along) - 1,7:0.00}")));

Console.WriteLine($"\n=== Cúp gãy Hàn Quốc, chạm 1/4, {BrokenCut.Speed} m/s, trô {BrokenCut.Top}: điểm trúng đo được khi ép theo công thức");
foreach (double gap in new[] { 0.06, 0.1, 0.2 })
    foreach (double cadre in new double[] { 3, 3.5, 4 })
        foreach (double angle in new double[] { 3, 4, 5, 6 })
            Console.WriteLine($"cadre {cadre} cách băng {gap:0.00}, góc {angle}: " + string.Join("", new[] { 0.5, 1, 1.5, 2, 2.5, 3 }.Select(arrive =>
            {
                double spin = BrokenCut.Spin(cadre, angle, arrive);
                return Math.Abs(spin) > 3 ? "      -" : $"{BrokenCut.Arrival(cadre, angle, spin, gap),7:0.00}";
            })));

Console.WriteLine("\n=== Số băng đi được theo lực");
foreach (double speed in new[] { 1.5, 2, 2.5, 3, 3.5, 4, 5 })
    Console.WriteLine($"{speed:0.0} m/s: " + string.Join(", ", new[] { (NumberCatalog.Fifty, 50.0, 30.0), (NumberCatalog.Half, 5, 5), (NumberCatalog.ZeroThreeSix, 6, 2) }
        .Select(x => $"{x.Item1.name} {NumberRunner.Shoot(x.Item1, x.Item2, x.Item3, new Stroke(speed, x.Item1.stroke.side, x.Item1.stroke.top)).cushions.Count}")));

Console.WriteLine("\n=== Ép nghịch trên một băng, 3,5 m/s, trô 0,2: bi ra xiên bao nhiêu nút (âm là bật ngược lại)");
foreach (bool longRail in new[] { true, false })
    foreach (double reverse in new[] { 0, 0.15, 0.3, 0.45 })
        Console.WriteLine($"băng {(longRail ? "dài " : "ngắn")} ép {reverse:0.00}: " + string.Join("", new[] { 0.5, 1, 1.5, 2, 2.5, 3 }.Select(n => $"{OneRail.Out(longRail, n, reverse),7:0.00}"))
            + (reverse > 0 ? $"   bật thẳng khi vào {OneRail.StraightOut(longRail, reverse):0.00} nút" : ""));

Console.WriteLine("\n=== Lực ít nhất để bi đủ 5 băng, ép 0,30");
foreach (double start in new double[] { 40, 50, 60, 70 })
    Console.WriteLine($"đầu {start}: " + string.Join("  ", new double[] { 25, 35, 45 }.Where(a => start - a >= 5).Select(a =>
        $"trúng {a}: {Range(1, 4, 0.05).First(v => NumberRunner.Shoot(NumberCatalog.FiftyFifth, start, NumberCatalog.FiftyFifth.gameAim(start, a), new Stroke(v, 0.3, 0.2)).cushions.Count >= 5):0.00} m/s")));

Console.WriteLine("\n=== Đổi lực: rms nút không bù lực > có bù lực / cú hỏng");
foreach (NumberSystem s in NumberCatalog.All)
    Console.WriteLine($"{s.id,-16}" + string.Join("  ", new[] { 2.5, 3, 3.5, 4, 4.5, 5 }.Select(v =>
    {
        double[] starts = Range(s.startMin, s.startMax, s.startStep), arrivals = Range(s.arriveMin, s.arriveMax, s.arriveStep);
        var k = new Stroke(v, s.stroke.side, s.stroke.top);
        Deviation before = Deviation.Measure(s, s.gameAim, starts, arrivals, 0.15, k);
        Deviation after = Deviation.Measure(s, (a, b) => NumberCatalog.AimAtSpeed(s, a, b, v), starts, arrivals, 0.15, k);
        return $"{v:0.0}: {before.rms:0.00}>{after.rms:0.00}/{after.missed}";
    })));
