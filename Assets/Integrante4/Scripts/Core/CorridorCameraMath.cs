using System;

namespace Unit404.Integrante4.Core
{
    // Pure maths for the level-4 corridor camera (ODD arte-hud S17, T23). No engine references.
    public static class CorridorCameraMath
    {
        // Camera depth kept between the corridor walls: while the target is inside [xMin, xMax] and the camera is lower
        // than the wall tops, |z| is limited to halfWidth; anywhere else the camera z is returned unchanged.
        public static float ConstrainZ(float targetX, float cameraY, float cameraZ, float xMin, float xMax, float halfWidth, float wallTop)
        {
            if (targetX < xMin || targetX > xMax || cameraY >= wallTop) return cameraZ;
            return Math.Max(-halfWidth, Math.Min(halfWidth, cameraZ));
        }
    }
}
