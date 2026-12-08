using Carom.Shared;

namespace Carom.Core
{
    internal static class VecMath
    {
        public static readonly Vec3 Up = new Vec3(0, 1, 0);

        public static double Dot(Vec3 a, Vec3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        /// <summary>
        /// Công thức tích có hướng thông thường. Trong hệ trục tay trái của Unity, vận tốc góc
        /// tính bằng hàm này có chiều quay đúng theo quy ước của Unity.
        /// </summary>
        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        }
    }
}
