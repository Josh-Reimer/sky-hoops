using UnityEngine;

namespace SkyHoops
{
    /// <summary>Decides, from grid coordinates alone, where islands and clouds are in the endless sea.</summary>
    public static class WorldLayout
    {
        public const float Cell = 460f;

        public static bool TryIsland(int cx, int cz, out Vector3 position, out int variant)
        {
            uint h = Hash(cx, cz, 1);
            variant = (int)((h >> 8) % Island.Variants);
            position = new Vector3(cx * Cell + Spread(h >> 12, 70f), 0f, cz * Cell + Spread(h >> 20, 70f));
            return h % 100 < 42;
        }

        public static Vector3 Cloud(int cx, int cz, out int variant)
        {
            uint h = Hash(cx, cz, 2);
            variant = (int)(h % 3);
            return new Vector3(cx * Cell + Spread(h >> 4, 200f), 300f + (h >> 12) % 110, cz * Cell + Spread(h >> 20, 200f));
        }

        /// <summary>Ground height, or 0 for open sea.</summary>
        public static float HeightAt(Vector3 p)
        {
            int cx = CellOf(p.x), cz = CellOf(p.z);
            if (!TryIsland(cx, cz, out Vector3 at, out int variant)) return 0f;
            return Mathf.Max(0f, Island.Height(variant, p.x - at.x, p.z - at.z));
        }

        public static int CellOf(float v) => Mathf.FloorToInt(v / Cell + 0.5f);

        static float Spread(uint bits, float range) => ((bits & 255) / 255f * 2f - 1f) * range;

        static uint Hash(int x, int z, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ (uint)(salt * 83492791);
                h ^= h >> 16; h *= 0x7feb352d; h ^= h >> 15; h *= 0x846ca68b; h ^= h >> 16;
                return h;
            }
        }
    }
}
