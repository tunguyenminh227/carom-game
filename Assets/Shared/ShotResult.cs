using System;

namespace Carom.Shared
{
    public enum CushionId
    {
        Top = 0,    // +z
        Bottom = 1, // −z
        Left = 2,   // −x
        Right = 3   // +x
    }

    public enum CollisionKind
    {
        Ball = 0,
        Cushion = 1
    }

    public enum MissReason
    {
        /// <summary>Có ăn điểm.</summary>
        None = 0,
        NoBallHit = 1,
        SecondBallNotHit = 2,
        /// <summary>Chạm bi thứ hai khi chưa đủ 3 băng.</summary>
        NotEnoughCushions = 3
    }

    [Serializable]
    public struct PathPoint
    {
        /// <summary>Giây, tính từ lúc chạm cơ.</summary>
        public double time;
        public Vec3 position;
        public Quat rotation;
    }

    [Serializable]
    public struct ShotCollision
    {
        /// <summary>Giây, tính từ lúc chạm cơ.</summary>
        public double time;
        public BallId ball;
        public CollisionKind kind;
        /// <summary>Chỉ có nghĩa khi kind là Ball.</summary>
        public BallId otherBall;
        /// <summary>Chỉ có nghĩa khi kind là Cushion.</summary>
        public CushionId cushion;
        /// <summary>Tâm của <see cref="ball"/> lúc va chạm.</summary>
        public Vec3 position;
        /// <summary>Độ mạnh: vận tốc lao vào nhau theo phương va chạm, m/s.</summary>
        public double strength;
    }

    /// <summary>Kết quả do Core tính. App chỉ hiển thị, không tự tính lại điểm.</summary>
    [Serializable]
    public class ShotResult
    {
        // Mỗi bi một đường đi, TableSpec.PathPointsPerSecond điểm mỗi giây, luôn có điểm ở
        // time = 0. Điểm cuối ghi đúng lúc bi dừng nên có thể cách điểm trước ngắn hơn.
        public PathPoint[] whitePath = Array.Empty<PathPoint>();
        public PathPoint[] yellowPath = Array.Empty<PathPoint>();
        public PathPoint[] redPath = Array.Empty<PathPoint>();

        /// <summary>Xếp theo thời gian.</summary>
        public ShotCollision[] collisions = Array.Empty<ShotCollision>();

        public bool scored;
        public MissReason missReason;

        /// <summary>Vị trí khi dừng, trùng điểm cuối của từng đường đi.</summary>
        public BallLayout finalLayout;

        public PathPoint[] GetPath(BallId ball)
        {
            switch (ball)
            {
                case BallId.White: return whitePath;
                case BallId.Yellow: return yellowPath;
                case BallId.Red: return redPath;
                default: throw new ArgumentOutOfRangeException(nameof(ball));
            }
        }
    }
}
