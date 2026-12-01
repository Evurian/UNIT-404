using System.Collections;
using UnityEngine;

// Zonas lentas: crea varias ZonaLenta, una sobre el jugador y las demas a su alrededor.
// Duran mas que el ataque: siguen frenando al jugador mientras el jefe hace otra cosa.
// Ejemplo: Cronos altera el tiempo (fase 2).
public class AtaqueZonaLenta : AtaqueBase
{
    [Header("Zonas")]
    public int cantidad = 3;
    public float radio = 3.5f;
    [Tooltip("Distancia al jugador de las zonas que no van sobre el.")]
    public float separacion = 6f;
    public float duracion = 6f;
    [Tooltip("Frenado por segundo dentro de la zona (ver ZonaLenta).")]
    public float frenado = 4f;
    public Color color = new Color(0.55f, 0.35f, 1f, 0.3f);

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 centro = objetivo.position;
        int n = Mathf.Max(1, cantidad);
        for (int i = 0; i < n; i++)
            ZonaLenta.Crear(centro + Desplazamiento(jefe, i, n), radio, frenado, duracion, color, jefe.transform);
        yield break;
    }

    // La primera, sobre el jugador; las demas repartidas en circulo (en 2.5D, a izquierda y derecha).
    Vector3 Desplazamiento(JefeBase jefe, int i, int n)
    {
        if (i == 0) return Vector3.zero;
        if (jefe.Es2_5D) return Vector3.right * separacion * ((i % 2 == 1) ? 1f : -1f) * ((i + 1) / 2);
        float angulo = 360f * (i - 1) / Mathf.Max(1, n - 1);
        return Quaternion.Euler(0f, angulo, 0f) * Vector3.forward * separacion;
    }
}
