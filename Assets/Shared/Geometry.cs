using System;

namespace Carom.Shared
{
    /// <summary>
    /// Vị trí hoặc vectơ, mét. Gốc ở giữa bàn, x theo chiều dài, z theo chiều rộng.
    /// Với vị trí bi, y là độ cao so với lúc bi nằm trên vải (bản đầu luôn bằng 0).
    /// </summary>
    [Serializable]
    public struct Vec3
    {
        public double x;
        public double y;
        public double z;

        public Vec3(double x, double y, double z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        // Hàm chứ không phải property, để System.Text.Json không ghi vào file.
        public double Length() => Math.Sqrt(x * x + y * y + z * z);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vec3 operator *(Vec3 a, double k) => new Vec3(a.x * k, a.y * k, a.z * k);
    }

    /// <summary>Góc xoay của bi theo quy ước của Unity (hệ trục tay trái), gán thẳng vào Transform.</summary>
    [Serializable]
    public struct Quat
    {
        public double x;
        public double y;
        public double z;
        public double w;

        public Quat(double x, double y, double z, double w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }
    }

    /// <summary>Góc trên mặt bàn, radian: 0 là +x, tăng về phía +z.</summary>
    public static class Angles
    {
        private const double TwoPi = 2 * Math.PI;

        /// <summary>Đưa góc về [0, 2π).</summary>
        public static double Normalize(double angle)
        {
            double a = angle % TwoPi;
            if (a < 0) a += TwoPi;
            // Góc âm cực nhỏ cộng 2π bị làm tròn thành đúng 2π.
            return a >= TwoPi ? 0 : a;
        }

        public static Vec3 ToDirection(double angle) => new Vec3(Math.Cos(angle), 0, Math.Sin(angle));

        /// <summary>Đổi sang góc quay Y của Unity, tính bằng độ.</summary>
        public static double ToUnityYaw(double angle) => 90 - angle * 180 / Math.PI;

        /// <summary>Đổi góc quay Y của Unity (độ) về radian trong [0, 2π).</summary>
        public static double FromUnityYaw(double yawDegrees) => Normalize((90 - yawDegrees) * Math.PI / 180);
    }
}
