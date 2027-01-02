using System;
using Carom.Core;
using Carom.Shared;
using static Carom.Shared.CushionId;

/// <summary>Cách đánh số của từng bộ. Nguồn và giải thích ở docs/bo-so.md.</summary>
public static class NumberCatalog
{
    /// <summary>Bộ 50, Dài - Ngắn - Dài. Góc 50 ở dưới bên trái, bi lên băng trên.</summary>
    public static readonly NumberSystem Fifty = new NumberSystem
    {
        id = "bo-50",
        name = "Bộ 50",
        start = NumberSystem.Scale(ScaleRead.Start,
            (Left, 3.5, 100), (Left, 3, 90), (Left, 2.5, 80), (Left, 2, 70), (Left, 1, 60), (Left, 0, 50),
            (Bottom, 0, 50), (Bottom, 1, 45), (Bottom, 2, 40), (Bottom, 3, 35), (Bottom, 4, 30), (Bottom, 5, 25), (Bottom, 6, 20)),
        aim = NumberSystem.Scale(ScaleRead.Aim,
            (Top, 8, 0), (Top, 7, 10), (Top, 6, 20), (Top, 5, 30), (Top, 4, 40), (Top, 3, 50), (Top, 2, 70), (Top, 1, 90)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival,
            (Bottom, 8, 0), (Bottom, 7, 10), (Bottom, 6, 20), (Bottom, 5, 30), (Bottom, 4, 40), (Bottom, 3, 60), (Bottom, 2, 90)),
        route = new[] { Top, Right, Bottom, Left, Top },
        stroke = new Stroke(3.5, 0.30, 0.2),
        startMin = 30, startMax = 70, arriveMin = 10, arriveMax = 40,
        aimFor = (start, arrive) => start - arrive,
        gameAim = (start, arrive) => start - arrive + FiftyFix(start, arrive),
        perNode = 10, aimMin = 5, startStep = 5, arriveStep = 5
    };

    /// <summary>3 băng con, Dài - Ngắn - Dài không ép phê: ngắm nửa số nút thì về góc.</summary>
    public static readonly NumberSystem Half = new NumberSystem
    {
        id = "chia-doi",
        name = "3 băng con (chia đôi)",
        start = NumberSystem.Scale(ScaleRead.Start,
            (Left, 4, 12), (Left, 0, 8), (Bottom, 0, 8), (Bottom, 8, 0)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Top, 0, 16), (Top, 8, 0)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Bottom, 0, 8), (Bottom, 8, 0)),
        route = new[] { Top, Right, Bottom, Left, Top },
        stroke = new Stroke(3, 0.30, 0.2),
        startMin = 2, startMax = 8, arriveMin = 0.5, arriveMax = 3,
        aimFor = (start, arrive) => start - arrive,
        gameAim = (start, arrive) => start - 2 * (arrive - 1),
        perNode = 1, aimMin = 0.5, arriveStep = 0.5
    };

    /// <summary>0 - 3 - 6, Ngắn - Dài - Ngắn không ép phê. Bi từ băng trên sang băng phải.</summary>
    public static readonly NumberSystem ZeroThreeSix = new NumberSystem
    {
        id = "0-3-6",
        name = "0 - 3 - 6",
        start = NumberSystem.Scale(ScaleRead.Start, (Top, 0, 8), (Top, 8, 0)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Right, 4, -6), (Right, 0, 6)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Left, 4, 0), (Left, 0, 8)),
        route = new[] { Right, Bottom, Left, Top, Right },
        stroke = new Stroke(3.5, 0, 0.4),
        startMin = 1, startMax = 8, arriveMin = 1, arriveMax = 7,
        aimFor = (start, arrive) => start - arrive,
        gameAim = (start, arrive) => start - arrive + ZeroThreeSixFix(start, arrive),
        perNode = 2
    };

    /// <summary>Tuzul, Ngắn - Dài - Ngắn, 2 ép phê.</summary>
    public static readonly NumberSystem Tuzul = new NumberSystem
    {
        id = "tuzul",
        name = "Tuzul",
        start = NumberSystem.Scale(ScaleRead.Start, (Left, 0, 0), (Left, 4, 20), (Top, 0, 20), (Top, 1, 24), (Top, 4, 30), (Top, 6, 34)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Right, 0, 0), (Right, 4, 40)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Left, 0, 0), (Left, 4, 20)),
        route = new[] { Right, Bottom, Left, Top, Right },
        stroke = new Stroke(3.5, 0.30, 0.2),
        startMin = 5, startMax = 30, arriveMin = 2.5, arriveMax = 17.5,
        aimFor = (start, arrive) => start + 10 - arrive,
        gameAim = (start, arrive) => start + 10 - arrive + Grid(TuzulStarts, TuzulArrivals, TuzulRows, start, arrive),
        perNode = 5, aimMin = 2.5, aimStep = 0.5, startStep = 5, arriveStep = 2.5
    };

    /// <summary>Hệ Plus (bộ số cộng), Ngắn - Dài - Dài, 1 ép phê trong game (nguồn: 2 ép).</summary>
    public static readonly NumberSystem Plus = new NumberSystem
    {
        id = "plus",
        name = "Plus (bộ số cộng)",
        start = NumberSystem.Scale(ScaleRead.Start, (Top, 8, 0), (Top, 0, 80)),
        aim = NumberSystem.Scale(ScaleRead.Aim,
            (Right, 0, 10), (Right, 1, 30), (Right, 2, 50), (Right, 2.25, 60), (Right, 2.5, 70), (Right, 2.75, 80), (Right, 3, 90)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Top, 8, 0), (Top, 0, 80)),
        route = new[] { Right, Bottom, Top },
        stroke = new Stroke(3.5, 0.15, 0.2),
        startMin = 20, startMax = 50, arriveMin = 50, arriveMax = 75,
        aimFor = (start, arrive) => arrive - start,
        gameAim = (start, arrive) => arrive - start + PlusFix(start, arrive),
        perNode = 10, aimMin = 12.5, aimStep = 0.5, startStep = 5, arriveStep = 5
    };

    /// <summary>A-băng Ngắn - Dài - Dài, không ép phê. Điểm trúng ở băng thứ hai.</summary>
    public static readonly NumberSystem ShortLong = new NumberSystem
    {
        id = "a-bang-ngan-dai",
        name = "A-băng Ngắn - Dài - Dài",
        start = NumberSystem.Scale(ScaleRead.Start, (Left, 0, 0), (Left, 4, 4)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Right, 0, 0), (Right, 4, 40)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Bottom, 8, 0), (Bottom, 6, 2), (Bottom, 0, 5)),
        route = new[] { Right, Bottom },
        stroke = new Stroke(3.5, 0, 0.2),
        startMin = 1.5, startMax = 4, arriveMin = 2, arriveMax = 4.5,
        aimFor = (start, arrive) => start * arrive,
        gameAim = (start, arrive) => start * Row(ShortLongArrivals, ShortLongNumbers, arrive),
        perNode = 0.5, aimMin = 2, aimStep = 0.25, startStep = 0.5, arriveStep = 0.5, arriveCushion = 2
    };

    /// <summary>A-băng 3 dài, không ép phê: lệch một phần ba khoảng cách. Điểm trúng ở chỗ bi về lại băng đầu (băng 4).</summary>
    public static readonly NumberSystem ThreeLong = new NumberSystem
    {
        id = "a-bang-3-dai",
        name = "A-băng Dài - Dài - Dài",
        start = NumberSystem.Scale(ScaleRead.Start, (Bottom, 0, 0), (Bottom, 8, 8)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Top, 0, 0), (Top, 8, 8)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Bottom, 0, 0), (Bottom, 8, 8)),
        route = new[] { Top, Bottom, Top, Bottom },
        stroke = new Stroke(5, 0, 0.4),
        startMin = 1, startMax = 6, arriveMin = 2, arriveMax = 7,
        aimFor = (start, arrive) => start + (arrive - start) / 3,
        gameAim = (start, arrive) => start + (arrive - start) / 3,
        allowed = (start, arrive) => arrive - start >= 0.5,
        perNode = 1, arriveCushion = 4
    };

    /// <summary>Cúp bê (1 băng 2 gãy), Dài - Dài - Ngắn không ép phê.</summary>
    public static readonly NumberSystem LongLongShort = new NumberSystem
    {
        id = "cup-be",
        name = "Cúp bê (Dài - Dài - Ngắn)",
        start = NumberSystem.Scale(ScaleRead.Start, (Bottom, 0, 8), (Bottom, 8, 0)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Top, 0, 80), (Top, 8, 0)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Right, 0, 5), (Right, 4, 7)),
        route = new[] { Top, Bottom, Right },
        stroke = new Stroke(2.5, 0, 0.2),
        startMin = 4, startMax = 7, arriveMin = 5.25, arriveMax = 6.75,
        aimFor = (start, arrive) => start * arrive,
        gameAim = (start, arrive) => start * Row(LongLongShortArrivals, LongLongShortNumbers, arrive),
        perNode = 0.5, aimMin = 2, aimStep = 0.25, arriveStep = 0.25
    };

    /// <summary>Cúp bê với 2 ép phê nghịch: ngắm gần góc hơn so với không ép, bớt bao nhiêu tùy điểm đầu.</summary>
    public static readonly NumberSystem LongLongShortReverse = new NumberSystem
    {
        id = "cup-be-nghich",
        name = "Cúp bê, 2 ép phê nghịch",
        start = LongLongShort.start, aim = LongLongShort.aim, arrival = LongLongShort.arrival, route = LongLongShort.route,
        stroke = new Stroke(2.5, -0.30, 0.2),
        startMin = 5, startMax = 7, arriveMin = 5.25, arriveMax = 6.5,
        aimFor = LongLongShort.gameAim,
        gameAim = (start, arrive) => LongLongShort.gameAim(start, arrive) - Row(ReverseStarts, ReverseLess, start),
        perNode = 0.5, aimMin = 2, aimStep = 0.25, arriveStep = 0.25
    };

    /// <summary>A-băng đảo, Dài - Ngắn với ép phê nghịch tối đa. Điểm trúng ở băng thứ hai.</summary>
    public static readonly NumberSystem ReverseCorner = new NumberSystem
    {
        id = "dao",
        name = "A-băng đảo (Dài - Ngắn)",
        start = NumberSystem.Scale(ScaleRead.Start, (Left, 0, 3), (Left, 1, 4), (Left, 3, 8)),
        aim = NumberSystem.Scale(ScaleRead.Aim, (Top, 8, 0), (Top, 0, 160)),
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Right, 4, 0), (Right, 0, 40)),
        route = new[] { Top, Right, Top },
        stroke = new Stroke(3.5, -0.45, 0.2),
        startMin = 4, startMax = 8, arriveMin = 5, arriveMax = 17.5,
        aimFor = (start, arrive) => start * arrive,
        gameAim = (start, arrive) => Grid(ReverseCornerStarts, ReverseCornerArrivals, ReverseCornerRows, start, arrive),
        perNode = 10, aimMin = 5, aimStep = 1, startStep = 0.5, arriveStep = 2.5, arriveCushion = 2
    };

    /// <summary>Bộ 50 tính tới băng 4.</summary>
    public static readonly NumberSystem FiftyFourth = new NumberSystem
    {
        id = "bo-50-bang-4",
        name = "Bộ 50 tới băng 4",
        start = Fifty.start, aim = Fifty.aim, route = Fifty.route,
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Left, 4, 20), (Left, 2, 50), (Left, 1, 90), (Left, 0.75, 100)),
        stroke = new Stroke(4, 0.30, 0.2),
        startMin = 40, startMax = 70, arriveMin = 25, arriveMax = 50,
        aimFor = (start, arrive) => start - arrive + FiftyFourthFix(start),
        gameAim = (start, arrive) => start - arrive + FiftyFourthFix(start) + 4,
        perNode = 10, aimMin = 5, aimStep = 0.5, startStep = 5, arriveStep = 5, arriveCushion = 4
    };

    /// <summary>Lăng: Bộ 50 tính tới băng 5.</summary>
    public static readonly NumberSystem FiftyFifth = new NumberSystem
    {
        id = "lang-5-bang",
        name = "Lăng 5 băng",
        start = Fifty.start, aim = Fifty.aim, route = Fifty.route,
        arrival = NumberSystem.Scale(ScaleRead.Arrival, (Top, 0, 20), (Top, 1, 30), (Top, 2, 50), (Top, 3, 90)),
        stroke = new Stroke(4, 0.30, 0.2),
        startMin = 40, startMax = 70, arriveMin = 25, arriveMax = 50,
        aimFor = (start, arrive) => start - arrive + FiftyFourthFix(start),
        gameAim = (start, arrive) => start - arrive + FiftyFourthFix(start),
        perNode = 10, aimMin = 5, aimStep = 0.5, startStep = 5, arriveStep = 5, arriveCushion = 5
    };

    /// <summary>Sai số của Bộ 50 theo điểm đầu khi tính tới băng 4, theo nguồn.</summary>
    public static double FiftyFourthFix(double start) =>
        Row(new double[] { 20, 30, 35, 40, 45, 50, 60, 70, 80, 90, 100 }, new double[] { -6, -4, -3, -2, -1, 0, 3, 5, 8, 10, 13 }, start);

    public static NumberSystem[] All => new[] { Fifty, Half, ZeroThreeSix, Tuzul, Plus, ShortLong, ThreeLong, LongLongShort, LongLongShortReverse, ReverseCorner, FiftyFourth, FiftyFifth };

    /// <summary>Điểm đánh của A-băng đảo. Lệch khỏi phép nhân quá nhiều nên ghi thẳng số ngắm, không ghi mức bù.</summary>
    public static readonly double[] ReverseCornerStarts = { 4, 4.5, 5, 5.5, 6, 6.5, 7, 7.5, 8 }, ReverseCornerArrivals = { 5, 7.5, 10, 12.5, 15, 17.5 };
    public static readonly double[][] ReverseCornerRows =
    {
        new double[] { 10, 25, 37, 46, 54, 61 },
        new double[] { 12, 28, 41, 50, 59, 65 },
        new double[] { 15, 32, 45, 55, 63, 70 },
        new double[] { 18, 36, 50, 60, 68, 75 },
        new double[] { 22, 41, 55, 65, 74, 80 },
        new double[] { 26, 47, 61, 72, 80, 87 },
        new double[] { 32, 53, 68, 79, 87, 93 },
        new double[] { 38, 61, 76, 86, 94, 101 },
        new double[] { 46, 70, 85, 95, 102, 107 }
    };

    /// <summary>Bảng bù Bộ 50: điểm trúng từ 30 trở lên thì mỗi 5 số bớt 2; điểm đầu 50–55 mà điểm trúng
    /// không quá 25 thì thêm 1,5. Điểm đầu 70 để nguyên.</summary>
    public static double FiftyFix(double start, double arrive)
    {
        if (arrive > 30 && start < 67.5) return -0.4 * (arrive - 30);
        return start >= 50 && start <= 55 && arrive <= 25 ? 1.5 : 0;
    }

    /// <summary>Điểm đầu của từng hàng trong <see cref="ZeroThreeSixRows"/>.</summary>
    public static readonly double[] ZeroThreeSixStarts = { 1, 2, 3, 4, 5, 6, 7, 8 }, ZeroThreeSixArrivals = { 1, 2, 3, 4, 5, 6, 7 };
    /// <summary>Bảng bù 0 - 3 - 6, cột là điểm trúng 1–7.</summary>
    public static readonly double[][] ZeroThreeSixRows =
    {
        new[] { -3, -2.5, -1.5, -1, -0.5, 0.5, 1 },
        new[] { -1.5, -1, -1, -0.5, 0, 0.5, 1 },
        new[] { -0.5, -0.5, -0.5, 0, 0.5, 0.5, 1 },
        new[] { 0, 0, 0, 0, 0.5, 0.5, 1 },
        new[] { 0, 0, 0, 0, 0, 0.5, 0.5 },
        new double[] { 0, 0, 0, 0, 0, 0, 0 },
        new[] { -0.5, -0.5, -0.5, -0.5, -0.5, -0.5, -0.5 },
        new[] { -0.5, -0.5, -0.5, -0.5, -0.5, -0.5, -0.5 }
    };

    public static double ZeroThreeSixFix(double start, double arrive) =>
        Grid(ZeroThreeSixStarts, ZeroThreeSixArrivals, ZeroThreeSixRows, start, arrive);

    /// <summary>Bảng bù Tuzul với 2 ép phê.</summary>
    public static readonly double[] TuzulStarts = { 5, 10, 15, 20, 25, 30 }, TuzulArrivals = { 2.5, 5, 7.5, 10, 12.5, 15, 17.5 };
    public static readonly double[][] TuzulRows =
    {
        new[] { 2.5, 1, 0.5, 0.5, 1, 1.5, 1.5 },
        new[] { 3, 2, 1, 0.5, 0, -0.5, -0.5 },
        new[] { 3.5, 2.5, 1.5, 0.5, -1.5, -2, -2.5 },
        new[] { 4, 3, 2, 0.5, -1, -2.5, -3.5 },
        new[] { 1.5, 0.5, 0, -1, -2.5, -3.5, -5 },
        new[] { -1.5, -1.5, -1.5, -1.5, -1.5, -2, -2.5 }
    };

    /// <summary>Hệ Plus: điểm đầu 20 thì thêm 4, giảm dần tới 25 thì hết.</summary>
    public static double PlusFix(double start, double arrive) => 0.8 * Math.Max(0, 25 - start);

    /// <summary>Số nhân thay cho điểm trúng của nguồn ở A-băng Ngắn - Dài.</summary>
    public static readonly double[] ShortLongArrivals = { 2, 2.5, 3, 3.5, 4, 4.5 }, ShortLongNumbers = { 1.85, 2.75, 3.5, 4.1, 4.6, 5 };

    /// <summary>Số nhân thay cho điểm trúng của nguồn ở cúp bê.</summary>
    public static readonly double[] LongLongShortArrivals = { 5.25, 5.5, 5.75, 6, 6.25, 6.5, 6.75 },
        LongLongShortNumbers = { 5.2, 5.45, 5.7, 5.95, 6.1, 6.25, 6.45 };

    /// <summary>Cúp bê ép nghịch: điểm đánh bớt đi theo điểm đầu.</summary>
    public static readonly double[] ReverseStarts = { 5, 6, 7 }, ReverseLess = { 6, 5, 4 };

    private static readonly double[] PowerSpeeds = { 2.5, 3, 3.5, 4, 4.5 };

    /// <summary>Bảng bù lực: điểm đánh khi đánh khác lực chuẩn. Bộ không có tên ở đây thì từ 2,5 tới 4 m/s không cần bù.</summary>
    public static double AimAtSpeed(NumberSystem s, double start, double arrive, double speed)
    {
        double aim = s.gameAim(start, arrive);
        switch (s.id)
        {
            case "a-bang-ngan-dai": return aim + Row(PowerSpeeds, new[] { 0.25, 0.25, 0, 0, -0.25 }, speed);
            case "cup-be": return aim + Row(PowerSpeeds, new[] { 0, -0.5, -0.75, -1.25, -1.75 }, speed);
            case "cup-be-nghich": return aim + Row(PowerSpeeds, new[] { 0, -0.25, -0.5, -1, -1.5 }, speed);
            case "dao": return aim + Row(PowerSpeeds, new double[] { 3, 2, 0, -2, -5 }, speed);
            case "a-bang-3-dai":
                return start + (arrive - start) * Row(new[] { 3.5, 4, 4.5, 5, 6 }, new[] { 0.28, 0.29, 0.31, 1 / 3.0, 0.37 }, speed);
            default: return aim;
        }
    }

    /// <summary>Số nằm giữa hai cột thì lấy khoảng giữa.</summary>
    public static double Row(double[] columns, double[] row, double at)
    {
        int i = 0;
        while (i < columns.Length - 2 && at > columns[i + 1]) i++;
        return row[i] + (row[i + 1] - row[i]) * (at - columns[i]) / (columns[i + 1] - columns[i]);
    }

    /// <summary>Số nằm giữa hai hàng hay hai cột thì lấy khoảng giữa.</summary>
    public static double Grid(double[] starts, double[] arrivals, double[][] rows, double start, double arrive)
    {
        var column = new double[starts.Length];
        for (int i = 0; i < column.Length; i++) column[i] = Row(arrivals, rows[i], arrive);
        return Row(starts, column, start);
    }
}
