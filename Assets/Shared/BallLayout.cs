using System;

namespace Carom.Shared
{
    /// <summary>Không đổi số vì JSON lưu bằng số.</summary>
    public enum BallId
    {
        White = 0,
        Yellow = 1,
        Red = 2
    }

    /// <summary>Vị trí tâm của ba bi.</summary>
    [Serializable]
    public struct BallLayout
    {
        public Vec3 white;
        public Vec3 yellow;
        public Vec3 red;

        public BallLayout(Vec3 white, Vec3 yellow, Vec3 red)
        {
            this.white = white;
            this.yellow = yellow;
            this.red = red;
        }

        public Vec3 Get(BallId ball)
        {
            switch (ball)
            {
                case BallId.White: return white;
                case BallId.Yellow: return yellow;
                case BallId.Red: return red;
                default: throw new ArgumentOutOfRangeException(nameof(ball));
            }
        }

        public void Set(BallId ball, Vec3 position)
        {
            switch (ball)
            {
                case BallId.White: white = position; break;
                case BallId.Yellow: yellow = position; break;
                case BallId.Red: red = position; break;
                default: throw new ArgumentOutOfRangeException(nameof(ball));
            }
        }

        /// <summary>
        /// Dùng khi soạn thế bi: ba bi nằm trên vải, trong băng và không sát nhau.
        /// Đừng dùng để chặn vị trí sau cú đánh, vì lúc đó hai bi có thể dính nhau.
        /// </summary>
        public bool IsValid()
        {
            return IsOnTable(white) && IsOnTable(yellow) && IsOnTable(red)
                && AreApart(white, yellow) && AreApart(white, red) && AreApart(yellow, red);
        }

        // Cộng PhysicsEpsilon để bi đặt đúng ngay giới hạn không bị loại vì làm tròn.
        // So sánh với NaN luôn sai, nên vị trí NaN là không hợp lệ.
        private static bool IsOnTable(Vec3 p)
        {
            return Math.Abs(p.x) <= TableSpec.MaxBallX + TableSpec.PhysicsEpsilon
                && Math.Abs(p.z) <= TableSpec.MaxBallZ + TableSpec.PhysicsEpsilon
                && Math.Abs(p.y) <= TableSpec.PhysicsEpsilon;
        }

        private static bool AreApart(Vec3 a, Vec3 b)
        {
            return (a - b).Length() >= 2 * TableSpec.BallRadius + TableSpec.LayoutGap - TableSpec.PhysicsEpsilon;
        }
    }
}
