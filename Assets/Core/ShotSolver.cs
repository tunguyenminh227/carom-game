using System;
using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Một cú ghi điểm do bộ giải tìm ra, kèm số đo độ dễ trúng.</summary>
    public sealed class SolvedShot
    {
        public Shot shot;

        /// <summary>
        /// Tỷ lệ cú lệch vẫn ghi điểm, từ 0 tới 1. Cú lệch là cú gốc đổi một thông số theo
        /// <see cref="ShotSolver.AngleErrors"/>, <see cref="ShotSolver.SpeedErrors"/> hoặc
        /// <see cref="ShotSolver.SpinError"/>.
        /// </summary>
        public double robustness;

        /// <summary>Độ rộng khoảng góc liền nhau vẫn ghi điểm quanh cú này, radian.</summary>
        public double angleWindow;
    }

    /// <summary>Kết quả của <see cref="ShotSolver.Solve"/>.</summary>
    public sealed class SolveResult
    {
        /// <summary>Xếp từ tốt nhất. Rỗng nếu không tìm được cú ghi điểm nào.</summary>
        public List<SolvedShot> solutions = new List<SolvedShot>();

        /// <summary>Số cú trong lưới thử ban đầu có ghi điểm.</summary>
        public int scoredInGrid;

        /// <summary>Tổng số lần gọi <see cref="ShotSimulator.Run"/>.</summary>
        public int simulations;

        public bool Found => solutions.Count > 0;
        public SolvedShot Best => solutions.Count > 0 ? solutions[0] : null;
    }

    /// <summary>Lưới thử của bộ giải. Mặc định đủ cho thế bi soạn tay; test có thể thu nhỏ.</summary>
    public sealed class SolverOptions
    {
        /// <summary>Số hướng chia đều trên 2π. 720 là mỗi 0,5°.</summary>
        public int angleSteps = 720;

        /// <summary>Vận tốc thử, m/s, không quá <see cref="TableSpec.MaxSpeed"/>.</summary>
        public double[] speeds = { 2.0, 2.75, 3.5, 4.25, 5.0 };

        /// <summary>
        /// Điểm chạm thử (sideSpin, topSpin), trong hình tròn bán kính
        /// <see cref="TableSpec.MaxSpinOffset"/>.
        /// </summary>
        public (double side, double top)[] spins =
        {
            (0, 0),
            (-0.35, 0), (0.35, 0), (0, -0.35), (0, 0.35),
            (-0.25, 0.25), (0.25, 0.25), (-0.25, -0.25), (0.25, -0.25),
        };

        /// <summary>Số cú tốt nhất (theo độ dễ trúng) được dời góc vào giữa khoảng ghi điểm.</summary>
        public int refineCount = 12;

        /// <summary>Số lời giải trả về tối đa.</summary>
        public int maxSolutions = 5;
    }

    /// <summary>
    /// Bộ giải: thử cả lưới cú đánh, giữ cú ghi điểm, rồi chọn cú dễ trúng nhất.
    ///
    /// Cách chấm "tốt nhất", theo thứ tự ưu tiên:
    /// 1. <see cref="SolvedShot.robustness"/> cao hơn: đánh lệch góc, lực hay điểm chạm một
    ///    chút vẫn ghi điểm.
    /// 2. <see cref="SolvedShot.angleWindow"/> rộng hơn.
    /// 3. Điểm chạm gần tâm hơn, rồi lực gần <see cref="ComfortSpeed"/> hơn: dễ đánh hơn.
    /// 4. Thứ tự trong lưới, để cùng đầu vào luôn ra cùng kết quả.
    ///
    /// Không có số ngẫu nhiên, không chạy song song, nên kết quả lặp lại được.
    /// </summary>
    public static class ShotSolver
    {
        private const double Degree = Math.PI / 180;

        /// <summary>Độ lệch góc dùng để đo độ dễ trúng.</summary>
        public static readonly double[] AngleErrors = { -1 * Degree, -0.5 * Degree, -0.25 * Degree, 0.25 * Degree, 0.5 * Degree, 1 * Degree };

        /// <summary>Hệ số nhân vận tốc dùng để đo độ dễ trúng.</summary>
        public static readonly double[] SpeedErrors = { 0.9, 1.1 };

        /// <summary>Độ lệch điểm chạm (theo bán kính bi) dùng để đo độ dễ trúng.</summary>
        public const double SpinError = 0.1;

        /// <summary>Lực dễ chỉnh nhất, dùng để chọn giữa hai cú ngang nhau.</summary>
        public const double ComfortSpeed = 3.5;

        // Dời góc vào giữa khoảng ghi điểm: dò mỗi 0,05°, xa nhất 3° mỗi phía.
        private const double WindowStep = 0.05 * Degree;
        private const int WindowMaxSteps = 60;

        /// <summary>Tìm cú ghi điểm tốt nhất cho thế bi.</summary>
        /// <param name="layout">Thế bi, theo cùng điều kiện với <see cref="ShotSimulator.Run"/>.</param>
        /// <param name="cueBall">Trắng hoặc vàng.</param>
        /// <param name="options">Bỏ trống để dùng lưới mặc định.</param>
        public static SolveResult Solve(BallLayout layout, BallId cueBall, SolverOptions options = null)
        {
            if (cueBall != BallId.White && cueBall != BallId.Yellow)
                throw new ArgumentException("Bi cái phải là trắng hoặc vàng.", nameof(cueBall));
            options = options ?? new SolverOptions();
            var search = new Search(layout);

            // 1. Lưới thô.
            var candidates = new List<Candidate>();
            int order = 0;
            for (int s = 0; s < options.speeds.Length; s++)
            {
                for (int p = 0; p < options.spins.Length; p++)
                {
                    for (int a = 0; a < options.angleSteps; a++)
                    {
                        var shot = new Shot
                        {
                            cueBall = cueBall,
                            angle = Angles.Normalize(2 * Math.PI * a / options.angleSteps),
                            speed = options.speeds[s],
                            sideSpin = options.spins[p].side,
                            topSpin = options.spins[p].top,
                        };
                        if (search.Scores(shot)) candidates.Add(new Candidate { shot = shot, order = order });
                        order++;
                    }
                }
            }

            var result = new SolveResult { scoredInGrid = candidates.Count };
            if (candidates.Count == 0)
            {
                result.simulations = search.count;
                return result;
            }

            // 2. Đo độ dễ trúng cho mọi cú ghi điểm.
            foreach (Candidate c in candidates) c.robustness = search.Robustness(c.shot);
            candidates.Sort(CompareByRobustness);

            // 3. Với vài cú tốt nhất: dời góc vào giữa khoảng ghi điểm rồi đo lại.
            int refine = Math.Min(options.refineCount, candidates.Count);
            var refined = new List<Candidate>(refine);
            for (int i = 0; i < refine; i++)
            {
                Candidate c = candidates[i];
                search.CenterAngle(ref c.shot, out c.angleWindow);
                c.robustness = search.Robustness(c.shot);
                refined.Add(c);
            }

            refined.Sort(CompareFinal);

            // Bỏ cú gần trùng (cùng lực, cùng điểm chạm, góc cách nhau dưới 0,5°).
            foreach (Candidate c in refined)
            {
                if (result.solutions.Count >= options.maxSolutions) break;
                bool duplicate = false;
                foreach (SolvedShot kept in result.solutions)
                {
                    if (IsSameShot(kept.shot, c.shot)) { duplicate = true; break; }
                }

                if (!duplicate) result.solutions.Add(new SolvedShot { shot = c.shot, robustness = c.robustness, angleWindow = c.angleWindow });
            }

            result.simulations = search.count;
            return result;
        }

        private static int CompareByRobustness(Candidate a, Candidate b)
        {
            int byRobustness = b.robustness.CompareTo(a.robustness);
            return byRobustness != 0 ? byRobustness : CompareEase(a, b);
        }

        private static int CompareFinal(Candidate a, Candidate b)
        {
            int byRobustness = b.robustness.CompareTo(a.robustness);
            if (byRobustness != 0) return byRobustness;
            int byWindow = b.angleWindow.CompareTo(a.angleWindow);
            return byWindow != 0 ? byWindow : CompareEase(a, b);
        }

        private static int CompareEase(Candidate a, Candidate b)
        {
            double spinA = a.shot.sideSpin * a.shot.sideSpin + a.shot.topSpin * a.shot.topSpin;
            double spinB = b.shot.sideSpin * b.shot.sideSpin + b.shot.topSpin * b.shot.topSpin;
            int bySpin = spinA.CompareTo(spinB);
            if (bySpin != 0) return bySpin;
            int bySpeed = Math.Abs(a.shot.speed - ComfortSpeed).CompareTo(Math.Abs(b.shot.speed - ComfortSpeed));
            return bySpeed != 0 ? bySpeed : a.order.CompareTo(b.order);
        }

        private static bool IsSameShot(Shot a, Shot b)
        {
            double diff = Math.Abs(a.angle - b.angle);
            diff = Math.Min(diff, 2 * Math.PI - diff);
            return a.speed == b.speed && a.sideSpin == b.sideSpin && a.topSpin == b.topSpin && diff < 0.5 * Degree;
        }

        private sealed class Candidate
        {
            public Shot shot;
            public int order;
            public double robustness;
            public double angleWindow;
        }

        private sealed class Search
        {
            private readonly BallLayout layout;
            public int count;

            public Search(BallLayout layout)
            {
                this.layout = layout;
            }

            public bool Scores(Shot shot)
            {
                count++;
                return ShotSimulator.Run(layout, shot, false).scored;
            }

            public double Robustness(Shot shot)
            {
                int hits = 0;
                int total = 0;
                foreach (double error in AngleErrors)
                {
                    Shot s = shot;
                    s.angle = Angles.Normalize(shot.angle + error);
                    if (Scores(s)) hits++;
                    total++;
                }

                foreach (double factor in SpeedErrors)
                {
                    Shot s = shot;
                    s.speed = Math.Min(shot.speed * factor, TableSpec.MaxSpeed);
                    if (Scores(s)) hits++;
                    total++;
                }

                foreach ((double side, double top) in new[] { (-SpinError, 0.0), (SpinError, 0.0), (0.0, -SpinError), (0.0, SpinError) })
                {
                    Shot s = shot;
                    ClampSpin(shot.sideSpin + side, shot.topSpin + top, out s.sideSpin, out s.topSpin);
                    if (Scores(s)) hits++;
                    total++;
                }

                return (double)hits / total;
            }

            /// <summary>Dời góc vào giữa đoạn góc liền nhau vẫn ghi điểm quanh góc hiện tại.</summary>
            public void CenterAngle(ref Shot shot, out double window)
            {
                int left = Extent(shot, -1);
                int right = Extent(shot, 1);
                window = (left + right) * WindowStep;
                if (left == right) return;

                // Giữa hai điểm dò vẫn có thể có khe trượt, nên kiểm tra lại trước khi dời.
                Shot centered = shot;
                centered.angle = Angles.Normalize(shot.angle + (right - left) * WindowStep / 2);
                if (Scores(centered)) shot = centered;
            }

            private int Extent(Shot shot, int direction)
            {
                int steps = 0;
                while (steps < WindowMaxSteps)
                {
                    Shot s = shot;
                    s.angle = Angles.Normalize(shot.angle + direction * (steps + 1) * WindowStep);
                    if (!Scores(s)) break;
                    steps++;
                }

                return steps;
            }

            private static void ClampSpin(double side, double top, out double clampedSide, out double clampedTop)
            {
                double length = Math.Sqrt(side * side + top * top);
                double scale = length > TableSpec.MaxSpinOffset ? TableSpec.MaxSpinOffset / length : 1;
                clampedSide = side * scale;
                clampedTop = top * scale;
            }
        }
    }
}
