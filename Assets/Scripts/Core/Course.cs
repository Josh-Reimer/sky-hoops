using UnityEngine;

namespace SkyHoops
{
    public struct Hoop
    {
        public Vector3 Position;
        public Vector3 Normal;   // direction of travel through the hoop
        public float Radius;
        public float Heading;    // yaw of the leg that leads to this hoop
        public bool Gold;        // worth extra
        public bool Guarded;     // a balloon floats on the way to this hoop
        public Vector3 Balloon;
    }

    public enum Crossing { None, Through, Missed }

    /// <summary>Endless hoop course that gets faster, tighter and twistier.</summary>
    public class Course
    {
        public const float MinAltitude = 75f, MaxAltitude = 205f;
        public const float BalloonRadius = 5.5f;
        const float RampHoops = 45f;
        const int FirstBalloon = 3;

        readonly System.Random random;
        int index;
        Hoop last;

        public Course(int seed) { random = new System.Random(seed); }

        public static float Difficulty(int hoop) => Mathf.Clamp01(hoop / RampHoops);
        public static float SpeedAt(int hoop) => Mathf.Lerp(34f, 60f, Difficulty(hoop));

        /// <summary>Restart generation from a position and heading, keeping the difficulty reached.</summary>
        public void StartFrom(Vector3 position, float heading)
        {
            last = new Hoop { Position = position, Heading = heading };
            straight = 2;
        }
        int straight;

        public Hoop Next()
        {
            float d = Difficulty(index);
            bool settled = straight == 0;
            float maxTurn = straight > 0 ? 6f : Mathf.Lerp(16f, 52f, d);
            float maxClimb = straight > 0 ? 3f : Mathf.Lerp(7f, 17f, d);
            if (straight > 0) straight--;

            float heading = last.Heading + Range(-maxTurn, maxTurn);
            float climb = Range(-maxClimb, maxClimb);
            float distance = Mathf.Lerp(150f, 195f, d);

            Vector3 step = FlightModel.Direction(heading, climb) * distance;
            // Bounce the course off its altitude limits rather than flattening against them.
            float y = last.Position.y + step.y;
            if (y > MaxAltitude || y < MinAltitude) step.y = -step.y;
            Vector3 position = last.Position + step;
            position.y = Mathf.Clamp(position.y, MinAltitude, MaxAltitude);

            var hoop = new Hoop
            {
                Position = position,
                Normal = (position - last.Position).normalized,
                Radius = Mathf.Lerp(13f, 8f, d),
                Heading = heading,
                Gold = index % 5 == 4
            };
            // Every third leg has a balloon, and later on many of the others do too. It sits beside the
            // straight line to the hoop, so the player has to aim at it.
            if (settled && index >= FirstBalloon && (index % 3 == 0 || random.NextDouble() < d * .45f))
            {
                float angle = Range(0f, 2f * Mathf.PI), offset = Range(8f, 14f);
                Vector3 side = new Vector3(Mathf.Cos(heading * Mathf.Deg2Rad), 0, -Mathf.Sin(heading * Mathf.Deg2Rad));
                hoop.Guarded = true;
                hoop.Balloon = Vector3.Lerp(last.Position, position, .65f)
                    + side * (Mathf.Cos(angle) * offset) + Vector3.up * (Mathf.Sin(angle) * offset * .7f);
            }
            index++;
            last = hoop;
            return hoop;
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        /// <summary>
        /// Tests one frame of movement against the hoop. Swept, so a fast plane can't skip past it.
        /// </summary>
        public static Crossing Test(Vector3 from, Vector3 to, in Hoop hoop)
        {
            float a = Vector3.Dot(from - hoop.Position, hoop.Normal);
            float b = Vector3.Dot(to - hoop.Position, hoop.Normal);
            if (a >= 0f || b < 0f) return Crossing.None;
            Vector3 hit = Vector3.Lerp(from, to, a / (a - b));
            return (hit - hoop.Position).magnitude <= hoop.Radius ? Crossing.Through : Crossing.Missed;
        }
    }
}
