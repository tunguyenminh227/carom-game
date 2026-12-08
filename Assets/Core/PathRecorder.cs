using System;
using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Ghi đường đi và góc xoay của một bi, cách đều theo TableSpec.PathPointsPerSecond.</summary>
    internal sealed class PathRecorder
    {
        // Điểm cách lúc dừng dưới mức này (giây) thì nhường chỗ cho điểm dừng.
        private const double TimeEpsilon = 1e-9;

        private readonly List<PathPoint> points = new List<PathPoint>();
        private Quat rotation = new Quat(0, 0, 0, 1);
        private PathPoint stop;

        public PathRecorder(Vec3 position)
        {
            stop = new PathPoint { position = position, rotation = rotation };
            points.Add(stop);
        }

        /// <summary>Ghi đoạn chuyển động kéo dài <paramref name="length"/> giây từ thời điểm start.</summary>
        public void Add(in BallMotion motion, double start, double length)
        {
            double from = 0;
            while (true)
            {
                double time = (double)points.Count / TableSpec.PathPointsPerSecond;
                double to = Math.Max(time - start, from);
                if (to >= length) break;

                Turn(motion, from, to);
                points.Add(new PathPoint { time = time, position = motion.At(to).position, rotation = rotation });
                from = to;
            }

            Turn(motion, from, length);
            if (motion.phase != MotionPhase.Resting)
            {
                stop = new PathPoint { time = start + length, position = motion.At(length).position, rotation = rotation };
            }
        }

        /// <summary>Đường đi tới lúc bi dừng hẳn. Bi không di chuyển thì chỉ có một điểm.</summary>
        public PathPoint[] ToArray()
        {
            int count = points.Count;
            while (count > 0 && points[count - 1].time > stop.time - TimeEpsilon) count--;

            var path = new PathPoint[count + 1];
            points.CopyTo(0, path, 0, count);
            path[count] = stop;
            return path;
        }

        // Xoáy đổi đều trong một đoạn nên lấy xoáy ở giữa là đủ chính xác để vẽ.
        private void Turn(in BallMotion motion, double from, double to)
        {
            Vec3 spin = motion.At((from + to) / 2).spin;
            double speed = spin.Length();
            double half = speed * (to - from) / 2;
            if (half == 0) return;

            Vec3 axis = spin * (Math.Sin(half) / speed);
            double w = Math.Cos(half);
            Quat q = rotation;
            var next = new Quat(
                w * q.x + axis.x * q.w + axis.y * q.z - axis.z * q.y,
                w * q.y + axis.y * q.w + axis.z * q.x - axis.x * q.z,
                w * q.z + axis.z * q.w + axis.x * q.y - axis.y * q.x,
                w * q.w - axis.x * q.x - axis.y * q.y - axis.z * q.z);
            double size = Math.Sqrt(next.x * next.x + next.y * next.y + next.z * next.z + next.w * next.w);
            rotation = new Quat(next.x / size, next.y / size, next.z / size, next.w / size);
        }
    }
}
