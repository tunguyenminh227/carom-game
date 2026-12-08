using System;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Cửa vào của lõi vật lý: App, bộ giải và công cụ đều gọi hàm này.</summary>
    public static class ShotSimulator
    {
        /// <summary>
        /// Tính trọn một cú đánh. Cùng đầu vào luôn cho cùng kết quả.
        /// Góc xoay trong đường đi bắt đầu từ 0 ở mỗi cú; muốn nối tiếp cú trước thì App nhân
        /// thêm góc xoay hiện có của bi: rotation * gócCũ.
        /// </summary>
        /// <param name="layout">Bi được phép dính nhau hoặc dính băng, không được chồng lên nhau.</param>
        /// <param name="shot">Cú đánh hợp lệ theo <see cref="Shot.IsValid"/>.</param>
        /// <param name="recordPaths">Bộ giải đặt false cho nhanh; khi đó ba đường đi để trống.</param>
        public static ShotResult Run(BallLayout layout, Shot shot, bool recordPaths = true)
        {
            return Run(layout, shot, recordPaths, new PhysicsParams());
        }

        internal static ShotResult Run(BallLayout layout, Shot shot, bool recordPaths, PhysicsParams physics)
        {
            if (!IsPlayable(layout, physics)) throw new ArgumentException("Bi chồng lên nhau hoặc ngoài bàn.", nameof(layout));

            var balls = new BallState[3];
            for (int i = 0; i < balls.Length; i++) balls[i].position = layout.Get((BallId)i);
            BallState cue = CueStrike.Apply(layout.Get(shot.cueBall), shot, physics);
            balls[(int)shot.cueBall] = cue;

            var simulator = new Simulator(balls[0], balls[1], balls[2], physics);
            if (recordPaths) simulator.RecordPaths();
            simulator.Run();

            MissReason reason = ScoreRule.Judge(shot.cueBall, simulator.collisions);
            var result = new ShotResult
            {
                collisions = simulator.collisions.ToArray(),
                scored = reason == MissReason.None,
                missReason = reason,
                finalLayout = new BallLayout(simulator.balls[0].position, simulator.balls[1].position, simulator.balls[2].position)
            };
            if (recordPaths)
            {
                result.whitePath = simulator.paths[0].ToArray();
                result.yellowPath = simulator.paths[1].ToArray();
                result.redPath = simulator.paths[2].ToArray();
            }

            return result;
        }

        // Nới hơn BallLayout.IsValid() vì sau một cú đánh bi có thể dính nhau hoặc dính băng.
        // Viết dạng "phải đúng" để vị trí NaN bị loại.
        private static bool IsPlayable(BallLayout layout, PhysicsParams physics)
        {
            const double slack = TableSpec.PhysicsEpsilon;
            for (int i = 0; i < 3; i++)
            {
                Vec3 p = layout.Get((BallId)i);
                bool onTable = Math.Abs(p.x) <= physics.maxBallX + slack
                    && Math.Abs(p.z) <= physics.maxBallZ + slack
                    && p.y == 0;
                if (!onTable) return false;

                for (int j = i + 1; j < 3; j++)
                {
                    bool apart = (p - layout.Get((BallId)j)).Length() >= 2 * physics.ballRadius - slack;
                    if (!apart) return false;
                }
            }

            return true;
        }
    }
}
