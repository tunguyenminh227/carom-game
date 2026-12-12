using System;
using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Sai số cho phép của một cú ghi điểm và độ khó suy ra từ đó.</summary>
    public sealed class ToleranceReport
    {
        public Shot shot;

        /// <summary>Lệch hướng tối đa (radian) về cả hai phía mà mọi cú trong khoảng vẫn ghi điểm.</summary>
        public double angleTolerance;

        /// <summary>Lệch lực tối đa, tính theo tỷ lệ của lực gốc (0,1 là ±10%).</summary>
        public double speedTolerance;

        /// <summary>Lệch điểm chạm tối đa theo cả bốn hướng, tính theo bán kính bi.</summary>
        public double spinTolerance;

        /// <summary>
        /// Tỷ lệ ghi điểm khi đánh lệch như người chơi (<see cref="ShotTolerance.AngleSigma"/>,
        /// <see cref="ShotTolerance.SpeedSigma"/>, <see cref="ShotTolerance.SpinSigma"/>), từ 0 tới 1.
        /// </summary>
        public double successRate;

        /// <summary>Từ 1 (dễ) tới 10 (khó), xem <see cref="ShotTolerance.DifficultyFrom"/>.</summary>
        public double difficulty;
    }

    /// <summary>
    /// Đo độ khó của cú đánh theo sai số cho phép. Không dùng số ngẫu nhiên: các cú lệch lấy
    /// từ dãy Halton cố định nên cùng đầu vào luôn ra cùng kết quả.
    /// </summary>
    public static class ShotTolerance
    {
        private const double Degree = Math.PI / 180;

        // Độ lệch chuẩn của người chơi trên điện thoại. Số tạm, chỉnh sau khi có dữ liệu
        // chơi thử (việc 31).
        /// <summary>Lệch hướng, radian.</summary>
        public const double AngleSigma = 0.5 * Degree;
        /// <summary>Lệch lực, tỷ lệ của lực gốc.</summary>
        public const double SpeedSigma = 0.08;
        /// <summary>Lệch điểm chạm mỗi trục, theo bán kính bi.</summary>
        public const double SpinSigma = 0.08;

        /// <summary>Số cú lệch dùng để đo tỷ lệ ghi điểm.</summary>
        public const int Samples = 256;

        // Bước và giới hạn dò sai số cho phép.
        private const double AngleStep = 0.05 * Degree;
        private const int AngleMaxSteps = 60; // 3°
        private const double SpeedStep = 0.01;
        private const int SpeedMaxSteps = 30; // 30%
        private const double SpinStep = 0.01;
        private const int SpinMaxSteps = 20; // 0,2

        /// <summary>Đo một cú. Cú gốc phải ghi điểm.</summary>
        public static ToleranceReport Measure(BallLayout layout, Shot shot)
        {
            if (!Scores(layout, shot)) throw new ArgumentException("Cú gốc không ghi điểm.", nameof(shot));

            var report = new ToleranceReport
            {
                shot = shot,
                angleTolerance = AngleStep * Math.Min(Extent(layout, shot, (s, n) => AngleBy(s, -n * AngleStep), AngleMaxSteps), Extent(layout, shot, (s, n) => AngleBy(s, n * AngleStep), AngleMaxSteps)),
                speedTolerance = SpeedStep * Math.Min(Extent(layout, shot, (s, n) => SpeedBy(shot, s, -n * SpeedStep), SpeedMaxSteps), Extent(layout, shot, (s, n) => SpeedBy(shot, s, n * SpeedStep), SpeedMaxSteps)),
                spinTolerance = SpinStep * MinSpinExtent(layout, shot),
                successRate = SuccessRate(layout, shot),
            };
            report.difficulty = DifficultyFrom(report.successRate);
            return report;
        }

        /// <summary>
        /// Đo mọi lời giải, xếp lại theo tỷ lệ ghi điểm khi đánh lệch (cao trước).
        /// Độ khó của thế bi là độ khó của cú dễ nhất, tức phần tử đầu.
        /// </summary>
        public static List<ToleranceReport> Rank(BallLayout layout, IEnumerable<Shot> shots)
        {
            var reports = new List<ToleranceReport>();
            foreach (Shot shot in shots) reports.Add(Measure(layout, shot));
            // Sắp xếp ổn định: hai cú bằng nhau giữ thứ tự của bộ giải.
            var indexed = new List<(ToleranceReport report, int index)>();
            for (int i = 0; i < reports.Count; i++) indexed.Add((reports[i], i));
            indexed.Sort((a, b) =>
            {
                int byRate = b.report.successRate.CompareTo(a.report.successRate);
                if (byRate != 0) return byRate;
                int byAngle = b.report.angleTolerance.CompareTo(a.report.angleTolerance);
                return byAngle != 0 ? byAngle : a.index.CompareTo(b.index);
            });
            reports.Clear();
            foreach (var item in indexed) reports.Add(item.report);
            return reports;
        }

        /// <summary>
        /// Đổi tỷ lệ ghi điểm sang độ khó 1–10: 100% là 1, 0% là 10, làm tròn 1 chữ số.
        /// Số 0 dành cho "chưa đo" theo quy ước của <see cref="Puzzle.difficulty"/>.
        /// </summary>
        public static double DifficultyFrom(double successRate)
        {
            double rate = Math.Max(0, Math.Min(1, successRate));
            return Math.Round(1 + 9 * (1 - rate), 1);
        }

        private static double SuccessRate(BallLayout layout, Shot shot)
        {
            int hits = 0;
            for (int i = 1; i <= Samples; i++)
            {
                // Hai cặp số Halton đổi sang phân phối chuẩn bằng Box–Muller.
                Normal(Halton(i, 2), Halton(i, 3), out double angleError, out double speedError);
                Normal(Halton(i, 5), Halton(i, 7), out double sideError, out double topError);

                Shot s = shot;
                s.angle = Angles.Normalize(shot.angle + angleError * AngleSigma);
                s.speed = ClampSpeed(shot.speed * (1 + speedError * SpeedSigma));
                ClampSpin(shot.sideSpin + sideError * SpinSigma, shot.topSpin + topError * SpinSigma, out s.sideSpin, out s.topSpin);
                if (Scores(layout, s)) hits++;
            }

            return (double)hits / Samples;
        }

        private static int MinSpinExtent(BallLayout layout, Shot shot)
        {
            int min = SpinMaxSteps;
            foreach ((double side, double top) in new[] { (-1.0, 0.0), (1.0, 0.0), (0.0, -1.0), (0.0, 1.0) })
            {
                int extent = Extent(layout, shot, (s, n) =>
                {
                    Shot t = shot;
                    ClampSpin(shot.sideSpin + side * n * SpinStep, shot.topSpin + top * n * SpinStep, out t.sideSpin, out t.topSpin);
                    return t;
                }, SpinMaxSteps);
                min = Math.Min(min, extent);
            }

            return min;
        }

        // Đếm số bước liên tiếp vẫn ghi điểm. Bước thứ n tính thẳng từ cú gốc để không cộng dồn
        // sai số làm tròn.
        private static int Extent(BallLayout layout, Shot shot, Func<Shot, int, Shot> at, int maxSteps)
        {
            for (int n = 1; n <= maxSteps; n++)
            {
                if (!Scores(layout, at(shot, n))) return n - 1;
            }

            return maxSteps;
        }

        private static Shot AngleBy(Shot shot, double delta)
        {
            shot.angle = Angles.Normalize(shot.angle + delta);
            return shot;
        }

        private static Shot SpeedBy(Shot origin, Shot shot, double fraction)
        {
            shot.speed = ClampSpeed(origin.speed * (1 + fraction));
            return shot;
        }

        private static bool Scores(BallLayout layout, Shot shot)
        {
            return ShotSimulator.Run(layout, shot, false).scored;
        }

        private static double ClampSpeed(double speed)
        {
            return Math.Max(0.05, Math.Min(TableSpec.MaxSpeed, speed));
        }

        private static void ClampSpin(double side, double top, out double clampedSide, out double clampedTop)
        {
            double length = Math.Sqrt(side * side + top * top);
            double scale = length > TableSpec.MaxSpinOffset ? TableSpec.MaxSpinOffset / length : 1;
            clampedSide = side * scale;
            clampedTop = top * scale;
        }

        private static double Halton(int index, int radix)
        {
            double result = 0;
            double fraction = 1.0 / radix;
            while (index > 0)
            {
                result += (index % radix) * fraction;
                index /= radix;
                fraction /= radix;
            }

            return result;
        }

        private static void Normal(double u1, double u2, out double z1, out double z2)
        {
            // u1 thuộc (0, 1) vì index bắt đầu từ 1, nên Log không gặp 0.
            double radius = Math.Sqrt(-2 * Math.Log(u1));
            z1 = radius * Math.Cos(2 * Math.PI * u2);
            z2 = radius * Math.Sin(2 * Math.PI * u2);
        }
    }
}
