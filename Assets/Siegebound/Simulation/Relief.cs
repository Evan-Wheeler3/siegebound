using System;
using V = System.Numerics.Vector2;

namespace Siegebound
{
    public sealed partial class Battle
    {
        const int Stride = Width + 1;
        public readonly float[] Heights = new float[Stride * Stride];
        readonly int[] effort = new int[Cells];

        static float Hill(float x, float z, float radius, float peak)
        {
            float t = Math.Max(0, 1 - (x * x + z * z) / (radius * radius));
            return peak * t * t;
        }

        void RaiseHills()
        {
            for (int z = 0; z <= Width; z++)
                for (int x = 0; x <= Width; x++)
                {
                    float u = x * 2, v = z * 2;
                    Heights[z * Stride + x] =
                        Hill(u - 67, v - 79, 17, 6) + Hill(u - 125, v - 77, 19, 7) +
                        Hill(u - 62, v - 131, 20, 8) + Hill(u - 126, v - 130, 19, 6) +
                        Hill(u - 48, v - 52, 20, 5) + Hill(u - 143, v - 148, 23, 9);
                }
        }

        // Same diagonal as the two mesh triangles in each grid square.
        public float Height(V p)
        {
            if (Mode != Trial.Mixed || p.X < 0 || p.Y < 0 || p.X >= Width * 2 || p.Y >= Width * 2) return 0;
            float x = p.X * .5f, z = p.Y * .5f;
            int n = (int)z * Stride + (int)x;
            x -= (int)x; z -= (int)z;
            float a = Heights[n], b = Heights[n + 1], c = Heights[n + Stride], d = Heights[n + Stride + 1];
            return x + z <= 1 ? a + (b - a) * x + (c - a) * z : d + (c - d) * (1 - x) + (b - d) * (1 - z);
        }

        void MeasureSlopes()
        {
            for (int c = 0; c < Cells; c++)
            {
                int n = c + c / Width;
                float a = Heights[n], b = Heights[n + 1], e = Heights[n + Stride], d = Heights[n + Stride + 1];
                float grade = Math.Max(Math.Max(Math.Abs(a - b), Math.Abs(a - e)), Math.Max(Math.Abs(d - b), Math.Abs(d - e)));
                effort[c] = travel[(int)Land[c]] + (int)Math.Round(grade * 7);
            }
        }
    }
}
