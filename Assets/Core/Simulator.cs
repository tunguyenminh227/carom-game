using System;
using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>
    /// Chạy ba bi bằng cách nhảy thẳng tới sự kiện kế tiếp: một bi đổi trạng thái (trượt, lăn,
    /// dừng), chạm băng, hoặc hai bi chạm nhau.
    /// </summary>
    internal sealed class Simulator
    {
        private const int BallCount = 3;
        private const int CushionCount = 4;
        // Cú dài nhất trong thử nghiệm cần khoảng 35 bước.
        private const int MaxSteps = 5000;

        /// <summary>Theo thứ tự <see cref="BallId"/>.</summary>
        public readonly BallState[] balls;
        /// <summary>Xếp theo thời gian.</summary>
        public readonly List<ShotCollision> collisions = new List<ShotCollision>();
        /// <summary>Giây, tính từ lúc bắt đầu.</summary>
        public double time;
        /// <summary>Đường đi của từng bi, null nếu chưa gọi <see cref="RecordPaths"/>.</summary>
        public PathRecorder[] paths;

        private readonly PhysicsParams physics;
        private readonly BallMotion[] motions = new BallMotion[BallCount];

        public Simulator(BallState white, BallState yellow, BallState red, PhysicsParams physics)
        {
            balls = new[] { white, yellow, red };
            this.physics = physics;
        }

        /// <summary>Gọi trước khi chạy để ghi đường đi.</summary>
        public void RecordPaths()
        {
            paths = new PathRecorder[BallCount];
            for (int i = 0; i < BallCount; i++) paths[i] = new PathRecorder(balls[i].position);
        }

        /// <summary>Chạy tới khi cả ba bi hết di chuyển. Xoáy tại chỗ còn lại thì bỏ qua.</summary>
        public void Run()
        {
            for (int i = 0; i < MaxSteps; i++)
            {
                if (!Step()) return;
            }

            throw new InvalidOperationException($"Cú đánh chưa dừng sau {MaxSteps} bước.");
        }

        /// <summary>Nhảy tới sự kiện kế tiếp. Trả về false khi cả ba bi đã dừng.</summary>
        public bool Step()
        {
            double next = double.PositiveInfinity;
            for (int i = 0; i < BallCount; i++)
            {
                motions[i] = new BallMotion(balls[i], physics);
                next = Math.Min(next, motions[i].duration);
            }

            if (double.IsPositiveInfinity(next)) return false;

            // Trùng thời điểm thì băng trước bi, số nhỏ trước, để kết quả luôn như nhau.
            int first = -1;
            int second = -1;
            int cushion = -1;
            for (int i = 0; i < BallCount; i++)
            {
                if (motions[i].phase == MotionPhase.Resting) continue;

                for (int c = 0; c < CushionCount; c++)
                {
                    double contact = CushionCollision.TimeToContact(motions[i], (CushionId)c, physics, next);
                    if (contact >= next) continue;
                    next = contact;
                    first = i;
                    cushion = c;
                }
            }

            for (int i = 0; i < BallCount; i++)
            {
                for (int j = i + 1; j < BallCount; j++)
                {
                    if (motions[i].phase == MotionPhase.Resting && motions[j].phase == MotionPhase.Resting) continue;

                    double contact = BallCollision.TimeToContact(motions[i], motions[j], physics.ballRadius, next);
                    if (contact >= next) continue;
                    next = contact;
                    first = i;
                    second = j;
                    cushion = -1;
                }
            }

            for (int i = 0; i < BallCount; i++)
            {
                paths?[i].Add(motions[i], time, next);
                balls[i] = motions[i].At(next);
            }

            time += next;

            if (cushion >= 0)
            {
                double strength = CushionCollision.Resolve(ref balls[first], (CushionId)cushion, physics);
                collisions.Add(new ShotCollision
                {
                    time = time,
                    ball = (BallId)first,
                    kind = CollisionKind.Cushion,
                    cushion = (CushionId)cushion,
                    position = balls[first].position,
                    strength = strength
                });
            }
            else if (first >= 0)
            {
                double strength = BallCollision.Resolve(ref balls[first], ref balls[second], physics);
                collisions.Add(new ShotCollision
                {
                    time = time,
                    ball = (BallId)first,
                    kind = CollisionKind.Ball,
                    otherBall = (BallId)second,
                    position = balls[first].position,
                    strength = strength
                });
            }

            return true;
        }
    }
}
