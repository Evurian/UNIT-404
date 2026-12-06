namespace Unit404.Integrante4.Core
{
    // Pure logic for the schematic minimap (ODD S54).
    public static class MinimapMath
    {
        // Place of value inside [min, max] as 0-1; centred when the range is empty.
        public static float Fraction(float value, float min, float max)
        {
            if (max <= min) return 0.5f;
            float f = (value - min) / (max - min);
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }
    }
}
