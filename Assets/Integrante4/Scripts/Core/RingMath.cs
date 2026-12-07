using System;

namespace Unit404.Integrante4.Core
{
    // Direction a Propulsor ring pushes (ODD S51): where the player is going.
    public static class RingMath
    {
        public const float MinSpeed = 0.5f;

        // Unit travel direction, never downward; level forward (+X) when almost still or falling straight.
        public static void PushDirection(float vx, float vy, float vz, out float x, out float y, out float z)
        {
            if (vy < 0f) vy = 0f;
            float speed = (float)Math.Sqrt(vx * vx + vy * vy + vz * vz);
            if (speed < MinSpeed) { x = 1f; y = 0f; z = 0f; return; }
            x = vx / speed;
            y = vy / speed;
            z = vz / speed;
        }

        // Impulse to apply against the push so only `strength` (0-1) of it remains (ODD S59).
        public static float CounterImpulse(float ringImpulse, float strength)
        {
            if (strength < 0f) strength = 0f;
            if (strength > 1f) strength = 1f;
            return ringImpulse * (1f - strength);
        }
    }
}
