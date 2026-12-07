using System.Collections;
using UnityEngine;

// Mordida: el jefe ataca desde donde esta, como una serpiente real que muerde desde su enroscado.
// El cuerpo se desliza un poco por el suelo hacia el jugador (sin despegarse: la altura no cambia),
// la cabeza llega hasta "alcance" metros por delante y se queda clavada un momento; despues el
// cuerpo vuelve reptando despacio a su sitio.
// La zona de la mordida es una franja baja delante del jefe (del centro hasta el alcance): se
// esquiva alejandose o pasando por encima.
// Ejemplo: Apofis. La animacion (clip "Mordida") dura lo mismo: anuncio + avance + mordida + regreso + castigo.
public class AtaqueMordida : AtaqueBase
{
    [Header("Mordida")]
    [Tooltip("Metros por delante del centro del jefe hasta donde llega la cabeza (sin contar el avance).")]
    public float alcance = 6f;
    [Tooltip("Metros que el cuerpo se desliza por el suelo hacia el jugador al morder.")]
    public float avance = 3f;
    [Tooltip("Segundos que tarda en lanzarse (avance y cabeza estirada).")]
    public float tiempoLanzarse = 0.3f;
    [Tooltip("Segundos que la cabeza se queda abajo, mordiendo.")]
    public float tiempoMordida = 0.4f;
    [Tooltip("Velocidad (m/s) con que vuelve reptando a su sitio.")]
    public float velocidadRegreso = 2.5f;
    [Tooltip("Alto de la franja que muerde, desde la base del collider del jefe.")]
    public float alto = 2.5f;
    [Tooltip("Holgura para el tamano del jugador.")]
    public float margen = 0.5f;

    // Para las pruebas y la depuracion.
    public Vector3 UltimaDireccion { get; private set; }

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 inicio = jefe.Posicion;
        Vector3 direccion = jefe.Plano(objetivo.position - inicio);
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.0001f) direccion = Vector3.left;
        direccion.Normalize();
        UltimaDireccion = direccion;

        Collider propio = jefe.GetComponent<Collider>();
        float baseY = propio != null ? propio.bounds.min.y : inicio.y;
        bool golpeo = false;

        // 1) Se lanza: el cuerpo avanza pegado al suelo con aceleracion suave.
        float t = 0f;
        while (t < tiempoLanzarse)
        {
            t += jefe.DeltaFijo;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(tiempoLanzarse, 0.0001f)));
            jefe.MoverA(inicio + direccion * avance * k);
            golpeo |= Morder(jefe, objetivo, direccion, baseY, golpeo, k);
            yield return new WaitForFixedUpdate();
        }

        // 2) Muerde: la cabeza queda estirada.
        t = 0f;
        while (t < tiempoMordida)
        {
            t += jefe.DeltaFijo;
            golpeo |= Morder(jefe, objetivo, direccion, baseY, golpeo, 1f);
            yield return new WaitForFixedUpdate();
        }

        // 3) Vuelve reptando (en el suelo, sin prisa).
        while (Vector3.Distance(jefe.Posicion, inicio) > 0.05f)
        {
            jefe.MoverA(Vector3.MoveTowards(jefe.Posicion, inicio, velocidadRegreso * jefe.DeltaFijo));
            yield return new WaitForFixedUpdate();
        }
        jefe.MoverA(inicio);
    }

    // Golpea una vez si el jugador esta en la franja de la mordida. estirado: 0-1, cuanto llega la cabeza.
    bool Morder(JefeBase jefe, Transform objetivo, Vector3 direccion, float baseY, bool yaGolpeo, float estirado)
    {
        if (yaGolpeo || objetivo == null) return false;
        if (!Dentro(objetivo.position, jefe.Posicion, direccion, baseY, alcance * estirado)) return false;
        DanoJugador.Golpear(objetivo.gameObject);
        return true;
    }

    // El punto esta en la franja que va del centro del jefe hasta "hasta" metros por delante?
    public bool Dentro(Vector3 punto, Vector3 centro, Vector3 direccion, float baseY, float hasta)
    {
        Vector3 d = punto - centro;
        float adelante = Vector3.Dot(new Vector3(d.x, 0f, d.z), direccion);
        Vector3 lateral = new Vector3(d.x, 0f, d.z) - direccion * adelante;
        return adelante >= -margen && adelante <= hasta + margen
            && punto.y >= baseY - margen && punto.y <= baseY + alto + margen
            && lateral.magnitude <= 3f + margen;      // en 2.5D el lateral es la profundidad
    }

    // Duracion del golpe sin anuncio ni castigo (para la animacion y las pruebas).
    public float DuracionGolpe => tiempoLanzarse + tiempoMordida + avance / Mathf.Max(velocidadRegreso, 0.01f);
}
