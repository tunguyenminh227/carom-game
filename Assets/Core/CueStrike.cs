using System;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>
    /// Đổi cú đánh thành vận tốc và xoáy ban đầu của bi cái. Bản đầu bi luôn đi đúng hướng ngắm:
    /// chưa tính bi lệch hướng khi đánh lệch tâm (squirt) và cơ nghiêng.
    /// </summary>
    internal static class CueStrike
    {
        public static BallState Apply(Vec3 position, Shot shot, PhysicsParams physics)
        {
            if (!shot.IsValid()) throw new ArgumentException("Cú đánh không hợp lệ.", nameof(shot));

            Vec3 direction = Angles.ToDirection(shot.angle);
            Vec3 right = VecMath.Cross(VecMath.Up, direction);

            // Lực đẩy theo hướng đánh, đặt lệch tâm, tạo mô men trên quán tính 2/5·m·R².
            // topSpin = 0.4 cho đúng xoáy của bi đang lăn.
            Vec3 offset = right * shot.sideSpin + VecMath.Up * shot.topSpin;
            return new BallState
            {
                position = position,
                velocity = direction * shot.speed,
                spin = VecMath.Cross(offset, direction) * (5 * shot.speed / (2 * physics.ballRadius))
            };
        }
    }
}
