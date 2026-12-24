using UnityEngine;

namespace SkyHoops
{
    /// <summary>
    /// Arcade flight: the stick commands a turn rate and a climb angle, and the plane
    /// levels itself when the stick is centred. No engine calls, so it can be tested outside Unity.
    /// Angles are degrees. stick.x: +1 = right. climb: +1 = nose up.
    /// </summary>
    public class FlightModel
    {
        public const float TurnRate = 64f, MaxPitch = 42f, MaxBank = 58f;
        public const float Ceiling = 280f;

        public Vector3 Position;
        public float Yaw, Pitch, Roll, Speed;
        float turn;

        public Vector3 Forward => Direction(Yaw, Pitch);

        public static Vector3 Direction(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
        }

        public void Reset(Vector3 position, float speed)
        {
            Position = position;
            Speed = speed;
            Yaw = Pitch = Roll = turn = 0f;
        }

        public void Step(float stickX, float climb, float dt)
        {
            turn = Damp(turn, stickX, 6f, dt);
            Yaw = Mathf.Repeat(Yaw + turn * TurnRate * dt, 360f);
            Roll = Damp(Roll, -turn * MaxBank, 9f, dt);

            float target = climb * MaxPitch;
            // Ease the nose level as the plane nears the ceiling.
            float headroom = Mathf.Clamp01((Ceiling - Position.y) / 40f);
            if (target > 0f) target *= headroom;
            Pitch = Damp(Pitch, target, 4f, dt);

            Position += Forward * (Speed * dt);
            if (Position.y > Ceiling) Position.y = Ceiling;
        }

        /// <summary>Frame-rate independent exponential smoothing.</summary>
        public static float Damp(float from, float to, float rate, float dt)
        {
            return to + (from - to) * Mathf.Exp(-rate * dt);
        }
    }
}
