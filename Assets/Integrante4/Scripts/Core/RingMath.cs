using System;

namespace Unit404.Integrante4.Core
{
    // Direction a Propulsor ring pushes (ODD S51): where the player is going.
    public static class RingMath
    {
        public const float MinSpeed = 0.5f;

        // Unit travel direction; level forward (+X) when almost still.
        public static void PushDirection(float vx, float vy, float vz, out float x, out float y, out float z)
        {
            float speed = (float)Math.Sqrt(vx * vx + vy * vy + vz * vz);
            if (speed < MinSpeed) { x = 1f; y = 0f; z = 0f; return; }
            x = vx / speed;
            y = vy / speed;
            z = vz / speed;
        }
    }
}
