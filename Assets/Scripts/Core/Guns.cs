using UnityEngine;

namespace SkyHoops
{
    /// <summary>
    /// The plane's two wing guns. Bullets are simulated so they take time to arrive, and are
    /// swept so they can't skip past a balloon. No engine calls, so it can be tested outside Unity.
    /// </summary>
    public class Guns
    {
        public struct Bullet { public Vector3 Position, Velocity; public float Life; }

        public const float Range = 260f;
        /// <summary>Aiming this close to a balloon, in degrees, is close enough: the guns do the rest.</summary>
        public const float AssistAngle = 7f;
        public const float BulletLife = Range / MuzzleSpeed;
        const float MuzzleSpeed = 330f, Interval = .1f, WingOffset = 1.9f;

        public readonly Bullet[] Bullets = new Bullet[24];
        float cooldown;
        int next;

        public void Clear()
        {
            cooldown = 0f;
            for (int i = 0; i < Bullets.Length; i++) Bullets[i].Life = 0f;
        }

        public static bool Locked(FlightModel plane, Vector3 target)
        {
            Vector3 to = target - plane.Position;
            float d = to.magnitude;
            return d < Range && d > .01f && Vector3.Dot(to / d, plane.Forward) > Mathf.Cos(AssistAngle * Mathf.Deg2Rad);
        }

        public static Vector3 Muzzle(FlightModel plane, int side)
        {
            float yaw = plane.Yaw * Mathf.Deg2Rad, roll = plane.Roll * Mathf.Deg2Rad;
            Vector3 level = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
            Vector3 right = level * Mathf.Cos(roll) + Vector3.Cross(plane.Forward, level) * Mathf.Sin(roll);
            return plane.Position + right * (side * WingOffset) + plane.Forward * 1.6f;
        }

        /// <summary>Moves the bullets and fires new ones.</summary>
        /// <param name="target">The balloon to shoot at, if there is one.</param>
        /// <param name="fired">True on frames when the guns go off.</param>
        /// <returns>True when a bullet hits the balloon.</returns>
        public bool Step(FlightModel plane, bool trigger, Vector3? target, float dt, out bool fired)
        {
            bool hit = false;
            for (int i = 0; i < Bullets.Length; i++)
            {
                if (Bullets[i].Life <= 0f) continue;
                Vector3 from = Bullets[i].Position, to = from + Bullets[i].Velocity * dt;
                Bullets[i].Position = to;
                Bullets[i].Life -= dt;
                if (hit || !target.HasValue || !Touches(from, to, target.Value, Course.BalloonRadius)) continue;
                hit = true;
                Bullets[i].Life = 0f;
            }

            cooldown = Mathf.Max(0f, cooldown - dt);
            fired = trigger && cooldown <= 0f;
            if (!fired) return hit;
            cooldown = Interval;
            bool aimed = target.HasValue && Locked(plane, target.Value);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 muzzle = Muzzle(plane, side);
                // Unaimed guns converge well ahead, as real wing guns do.
                Vector3 at = aimed ? target.Value : plane.Position + plane.Forward * Range;
                Bullets[next] = new Bullet
                {
                    Position = muzzle,
                    Velocity = (at - muzzle).normalized * (MuzzleSpeed + plane.Speed),
                    Life = BulletLife
                };
                next = (next + 1) % Bullets.Length;
            }
            return hit;
        }

        static bool Touches(Vector3 from, Vector3 to, Vector3 center, float radius)
        {
            Vector3 step = to - from;
            float t = Mathf.Clamp01(Vector3.Dot(center - from, step) / Mathf.Max(step.sqrMagnitude, 1e-6f));
            return (from + step * t - center).sqrMagnitude <= radius * radius;
        }
    }
}
