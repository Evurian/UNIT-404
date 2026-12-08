using System;

namespace Unit404.Integrante4.Core
{
    // Pure logic for the minimap (ODD S54, S64).
    public static class MinimapMath
    {
        // Place of value inside [min, max] as 0-1; centred when the range is empty.
        public static float Fraction(float value, float min, float max)
        {
            if (max <= min) return 0.5f;
            float f = (value - min) / (max - min);
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }

        // Start of a window of `window` metres centred on the player and kept inside [min, max];
        // when the whole world is smaller than the window, the window is centred on it.
        public static float WindowStart(float player, float min, float max, float window)
        {
            float size = max - min;
            if (size <= window) return min - (window - size) * 0.5f;
            float start = player - window * 0.5f;
            return start < min ? min : start > max - window ? max - window : start;
        }

        // Z rotation (degrees) of an arrow sprite that points up when unrotated, so it points along (vx, vv).
        public static float ArrowAngle(float vx, float vv) => (float)(Math.Atan2(vv, vx) * 180.0 / Math.PI) - 90f;
    }
}
