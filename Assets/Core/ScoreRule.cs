using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Luật 3 băng: bi cái chạm ít nhất 3 lần băng trước khi chạm bi mục tiêu thứ hai.</summary>
    internal static class ScoreRule
    {
        private const int RequiredCushions = 3;

        // Bi còn trô tì vào băng tạo ra chuỗi va chạm cực nhẹ với cùng một băng. Chạm lại ngay
        // băng vừa chạm chỉ tính khi đủ mạnh (m/s), tức là bi đã rời băng gần 1 mm.
        private const double MinRepeatStrength = 0.05;

        public static MissReason Judge(BallId cueBall, IReadOnlyList<ShotCollision> collisions)
        {
            int cushions = 0;
            BallId? firstBall = null;
            CushionId? lastCushion = null;
            foreach (ShotCollision hit in collisions)
            {
                if (hit.kind == CollisionKind.Cushion)
                {
                    if (hit.ball != cueBall) continue;
                    if (hit.cushion != lastCushion || hit.strength >= MinRepeatStrength) cushions++;
                    lastCushion = hit.cushion;
                    continue;
                }

                if (hit.ball != cueBall && hit.otherBall != cueBall) continue;
                BallId target = hit.ball == cueBall ? hit.otherBall : hit.ball;
                lastCushion = null;
                if (firstBall == null) firstBall = target;
                else if (firstBall != target)
                {
                    return cushions >= RequiredCushions ? MissReason.None : MissReason.NotEnoughCushions;
                }
            }

            return firstBall == null ? MissReason.NoBallHit : MissReason.SecondBallNotHit;
        }
    }
}
