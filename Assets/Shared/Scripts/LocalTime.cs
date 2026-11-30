using UnityEngine;

// Chip Ralenti cronal: ralentiza el tiempo alrededor de UNIT-404 durante unos segundos.
// Enemigos, jefes y proyectiles deben multiplicar su deltaTime por LocalTime.Scale(posicion):
//     transform.position += velocidad * LocalTime.Delta(transform.position);
public static class LocalTime
{
    static Transform center;
    static float radius;
    static float factor = 1f;
    static float endTime = -1f;

    public static bool Active => center != null && Time.time < endTime;
    public static float Radius => radius;
    public static Vector3 Center => center != null ? center.position : Vector3.zero;

    public static void Begin(Transform around, float fieldRadius, float timeFactor, float seconds)
    {
        center = around;
        radius = fieldRadius;
        factor = Mathf.Clamp01(timeFactor);
        endTime = Time.time + seconds;
    }

    public static void Stop() => endTime = -1f;

    public static float Scale(Vector3 position)
    {
        if (!Active) return 1f;
        return (position - center.position).sqrMagnitude <= radius * radius ? factor : 1f;
    }

    public static float Delta(Vector3 position) => Time.deltaTime * Scale(position);
}
