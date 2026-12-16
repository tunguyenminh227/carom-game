using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Carom.Core;
using Carom.Shared;
using Xunit;

/// <summary>
/// Đánh lại 14 cú mẫu đo từ video, rồi so với kết quả chuẩn và với đường bi trong video.
/// Dữ liệu và cách cập nhật chuẩn: Golden/README.md. Chạy riêng: --filter PhysicsGolden.
/// </summary>
public class PhysicsGolden
{
    /// <summary>Đặt biến môi trường này bằng 1 để ghi lại kết quả chuẩn. Lần chạy đó luôn báo hỏng.</summary>
    private const string RewriteVariable = "CAROM_GHI_CHUAN";

    /// <summary>Điểm dừng lệch quá mức này là đường bi đã đổi. Làm tròn số chỉ gây lệch cỡ 1e-9 m.</summary>
    private const double FinalTolerance = 0.001;

    /// <summary>Chỉ so với video trong khoảng này, giây. Về sau sai số nhỏ lớn dần qua mỗi va chạm.</summary>
    private const double VideoDuration = 3;

    /// <summary>Ngưỡng "khớp video" đã chọn ở việc 14, mm.</summary>
    private const double VideoLimitMm = 15;

    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
    private static readonly BallId[] Balls = { BallId.White, BallId.Yellow, BallId.Red };
    private static readonly string[] BallNames = { "trắng", "vàng", "đỏ" };

    public sealed class Baseline
    {
        public int physicsVersion;
        public GoldenShot[] shots;
    }

    public sealed class GoldenShot
    {
        public string id;
        /// <summary>Đồng hồ của video đi trước mô phỏng bao nhiêu giây.</summary>
        public double timeOffset;
        public BallLayout layout;
        public Shot shot;
        /// <summary>Lệch cho phép so với video, mm. Lớn hơn 15 là cú mà lõi vật lý chưa tả đúng.</summary>
        public double videoLimitMm;
        public Expected expected;
    }

    public sealed class Expected
    {
        public bool scored;
        /// <summary>Số lần chạm băng của bi trắng, vàng, đỏ.</summary>
        public int[] cushions;
        public BallLayout finalLayout;
    }

    // Phần cần đọc của cu-XX.json.
    public sealed class Video
    {
        public Measured measured;
    }

    public sealed class Measured
    {
        public TimedPoint[] whitePath;
        public TimedPoint[] yellowPath;
        public TimedPoint[] redPath;

        public TimedPoint[] Get(BallId ball) => ball == BallId.White ? whitePath : ball == BallId.Yellow ? yellowPath : redPath;
    }

    public struct TimedPoint
    {
        public double time;
        public double x;
        public double z;
    }

    public static IEnumerable<object[]> Ids()
    {
        for (int i = 1; i <= 14; i++) yield return new object[] { $"cu-{i:00}" };
    }

    [Fact]
    public void Chuan_du_14_cu_va_dung_phien_ban_vat_ly()
    {
        Baseline baseline = LoadBaseline();
        if (Environment.GetEnvironmentVariable(RewriteVariable) == "1")
        {
            Rewrite(baseline);
            Assert.Fail($"Đã ghi lại chuan.json. Bỏ biến {RewriteVariable} rồi chạy lại.");
        }

        Assert.Equal(14, baseline.shots.Length);
        Assert.True(baseline.physicsVersion == TableSpec.PhysicsVersion,
            $"Chuẩn ghi cho vật lý phiên bản {baseline.physicsVersion}, code đang là {TableSpec.PhysicsVersion}. Xem lại chuẩn theo Golden/README.md.");
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Ket_qua_khong_lech_so_voi_chuan(string id)
    {
        GoldenShot golden = Find(id);
        Assert.True(golden.shot.IsValid(), id);
        Expected actual = Outcome(ShotSimulator.Run(golden.layout, golden.shot, false));

        bool same = golden.expected.scored == actual.scored;
        var report = new StringBuilder($"{id} lệch so với chuẩn (chuẩn -> mới):\n");
        report.Append($"  ghi điểm: {YesNo(golden.expected.scored)} -> {YesNo(actual.scored)}\n");
        foreach (BallId ball in Balls)
        {
            int i = (int)ball;
            Vec3 from = golden.expected.finalLayout.Get(ball);
            Vec3 to = actual.finalLayout.Get(ball);
            double moved = (to - from).Length();
            same &= golden.expected.cushions[i] == actual.cushions[i] && moved <= FinalTolerance;
            report.Append($"  bi {BallNames[i]}: {golden.expected.cushions[i]} -> {actual.cushions[i]} băng, " +
                $"dừng ({from.x:F3}; {from.z:F3}) -> ({to.x:F3}; {to.z:F3}), lệch {moved * 1000:F1} mm\n");
        }

        Assert.True(same, report.ToString());
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Duong_bi_khong_lech_video_qua_muc_cho_phep(string id)
    {
        GoldenShot golden = Find(id);
        double error = VideoErrorMm(golden);
        Assert.True(error <= golden.videoLimitMm, $"{id} lệch video {error:F1} mm trong {VideoDuration} giây đầu, cho phép {golden.videoLimitMm} mm.");
    }

    [Fact]
    public void It_nhat_8_trong_10_cu_chinh_khop_video()
    {
        // Cú 1, 2, 4, 13 là cú để dành kiểm ("role": "check").
        var check = new HashSet<string> { "cu-01", "cu-02", "cu-04", "cu-13" };
        int matched = 0;
        foreach (GoldenShot golden in LoadBaseline().shots)
        {
            if (!check.Contains(golden.id) && VideoErrorMm(golden) <= VideoLimitMm) matched++;
        }

        Assert.True(matched >= 8, $"Chỉ {matched}/10 cú chính lệch dưới {VideoLimitMm} mm.");
    }

    /// <summary>Căn trung bình bình phương khoảng cách giữa bi mô phỏng và bi trong video, cả ba bi.</summary>
    private static double VideoErrorMm(GoldenShot golden)
    {
        Measured measured = JsonSerializer.Deserialize<Video>(File.ReadAllText(PathOf(golden.id + ".json")), Json).measured;
        ShotResult result = ShotSimulator.Run(golden.layout, golden.shot);
        double sum = 0;
        int count = 0;
        foreach (BallId ball in Balls)
        {
            PathPoint[] path = result.GetPath(ball);
            foreach (TimedPoint point in measured.Get(ball))
            {
                if (point.time > VideoDuration) break;
                Vec3 simulated = PositionAt(path, point.time - golden.timeOffset);
                double dx = simulated.x - point.x;
                double dz = simulated.z - point.z;
                sum += dx * dx + dz * dz;
                count++;
            }
        }

        Assert.True(count > 100, $"{golden.id} có quá ít điểm đo.");
        return Math.Sqrt(sum / count) * 1000;
    }

    private static Vec3 PositionAt(PathPoint[] path, double time)
    {
        if (time <= 0) return path[0].position;
        for (int i = 1; i < path.Length; i++)
        {
            if (path[i].time < time) continue;
            double part = (time - path[i - 1].time) / (path[i].time - path[i - 1].time);
            return path[i - 1].position + (path[i].position - path[i - 1].position) * part;
        }

        return path[path.Length - 1].position;
    }

    private static Expected Outcome(ShotResult result)
    {
        var cushions = new int[3];
        foreach (ShotCollision hit in result.collisions)
        {
            if (hit.kind == CollisionKind.Cushion) cushions[(int)hit.ball]++;
        }

        return new Expected { scored = result.scored, cushions = cushions, finalLayout = result.finalLayout };
    }

    private static void Rewrite(Baseline baseline)
    {
        baseline.physicsVersion = TableSpec.PhysicsVersion;
        foreach (GoldenShot golden in baseline.shots)
        {
            Expected expected = Outcome(ShotSimulator.Run(golden.layout, golden.shot, false));
            foreach (BallId ball in Balls)
            {
                Vec3 p = expected.finalLayout.Get(ball);
                expected.finalLayout.Set(ball, new Vec3(Math.Round(p.x, 6), 0, Math.Round(p.z, 6)));
            }

            golden.expected = expected;
        }

        File.WriteAllText(PathOf("chuan.json"), JsonSerializer.Serialize(baseline, Json).Replace("\r\n", "\n") + "\n");
    }

    private static GoldenShot Find(string id)
    {
        return Array.Find(LoadBaseline().shots, s => s.id == id) ?? throw new InvalidOperationException($"chuan.json thiếu {id}.");
    }

    private static Baseline LoadBaseline() => JsonSerializer.Deserialize<Baseline>(File.ReadAllText(PathOf("chuan.json")), Json);

    private static string YesNo(bool value) => value ? "có" : "không";

    private static string PathOf(string file, [CallerFilePath] string source = "") => Path.Combine(Path.GetDirectoryName(source), "Golden", file);
}
