using UnityEngine;

namespace SkyHoops
{
    /// <summary>Island shape. The mesh and the crash test share the same height function.</summary>
    public static class Island
    {
        public const float Radius = 150f;
        public const int Variants = 4;

        /// <summary>Height above the sea at an offset from the island's centre; negative means under water.</summary>
        public static float Height(int variant, float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z) / Radius;
            if (r >= 1f) return -6f;
            float a = Mathf.Atan2(z, x), p = variant * 1.7f;
            float coast = 0.72f + 0.12f * Mathf.Sin(2f * a + p) + 0.07f * Mathf.Sin(5f * a + p * 2.3f);
            float t = 1f - r / coast;
            if (t <= 0f) return Mathf.Max(-6f, t * 20f);
            float peak = 34f + 6f * (variant % 3);
            float bumps = 1f + 0.22f * Mathf.Sin(x * 0.07f + p) * Mathf.Cos(z * 0.06f - p);
            // Flat beach first, then a steepening hill.
            return 2.5f * Mathf.Min(1f, t * 6f) + peak * bumps * t * t * (1.6f - 0.6f * t);
        }

        public static MeshBuilder Build(int variant)
        {
            var mb = new MeshBuilder();
            const int sides = 26, rings = 11;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = Point(variant, r, s, rings, sides), b = Point(variant, r + 1, s, rings, sides);
                    Vector3 c = Point(variant, r + 1, s + 1, rings, sides), d = Point(variant, r, s + 1, rings, sides);
                    if (Mathf.Max(b.y, c.y) < -5f && Mathf.Max(a.y, d.y) < -5f) continue;
                    Face(mb, a, b, c);
                    if (r > 0) Face(mb, a, c, d);
                }

            var random = new System.Random(variant * 97 + 5);
            Color32 trunk = new Color32(110, 78, 52, 255);
            for (int i = 0, placed = 0; i < 400 && placed < 42; i++)
            {
                float x = ((float)random.NextDouble() - 0.5f) * 1.5f * Radius;
                float z = ((float)random.NextDouble() - 0.5f) * 1.5f * Radius;
                float y = Height(variant, x, z);
                if (y < 3.5f || y > 19f) continue;
                float size = 1f + (float)random.NextDouble() * 0.8f;
                byte g = (byte)(100 + random.Next(45));
                var at = new Vector3(x, y - 1f, z);
                mb.Lathe(at, new[] { new Vector2(0.6f, 0), new Vector2(0.5f, 3f) }, 4, trunk, false);
                mb.Lathe(at, new[] { new Vector2(3f * size, 2.6f), new Vector2(0.02f, 10f * size) }, 6, new Color32(44, g, 58, 255), false);
                placed++;
            }
            return mb;
        }

        static Vector3 Point(int variant, int r, int s, int rings, int sides)
        {
            float a = (s % sides) * 2f * Mathf.PI / sides, d = Radius * r / rings;
            float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            return new Vector3(x, Height(variant, x, z), z);
        }

        static void Face(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c)
        {
            float y = (a.y + b.y + c.y) / 3f;
            Vector3 n = Vector3.Cross(b - a, c - a);
            float steep = Mathf.Abs(n.y) / Mathf.Max(n.magnitude, 1e-5f);
            Color32 color = y < 2.4f ? new Color32(238, 217, 160, 255)
                : steep < 0.72f || y > 30f ? new Color32(146, 138, 128, 255)
                : y > 14f ? new Color32(88, 146, 74, 255) : new Color32(122, 178, 86, 255);
            mb.Triangle(a, b, c, Vector3.up, color);
        }
    }
}
