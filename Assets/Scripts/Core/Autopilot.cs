using UnityEngine;

namespace SkyHoops
{
    /// <summary>Flies the title screen demo, using the same two stick axes as the player.</summary>
    public static class Autopilot
    {
        public static void Steer(FlightModel plane, in Hoop hoop, out float stickX, out float climb)
        {
            Vector3 to = hoop.Position - plane.Position;
            float flat = Mathf.Sqrt(to.x * to.x + to.z * to.z);
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg;
            stickX = Mathf.Clamp(Mathf.DeltaAngle(plane.Yaw, yaw) / 22f, -1f, 1f);
            climb = Mathf.Clamp(pitch / FlightModel.MaxPitch, -1f, 1f);
        }
    }
}
