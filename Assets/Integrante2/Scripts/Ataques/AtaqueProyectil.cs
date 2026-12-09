using System.Collections;
using UnityEngine;

// Proyectil: dispara uno o varios proyectiles, recto o en abanico, en una o varias rafagas.
// Ejemplos: chorros y esferas de agua de Tiamat, veneno de Apofis, columnas de Cronos.
public class AtaqueProyectil : AtaqueBase
{
    [Header("Proyectil")]
    [Tooltip("Prefab con ProyectilJefe. Si esta vacio se crea una esfera de prueba.")]
    public ProyectilJefe prefab;
    [Tooltip("Desde donde se dispara. Si esta vacio, desde el centro del jefe.")]
    public Transform[] puntosDeDisparo;

    public float velocidad = 10f;
    public float tamano = 0.5f;
    public Color colorPrueba = new Color(0.2f, 0.8f, 1f);
    [Tooltip("Forma del proyectil de prueba (sin prefab): esfera, columna (cilindro)...")]
    public PrimitiveType formaPrueba = PrimitiveType.Sphere;

    [Header("Patron")]
    public int proyectilesPorRafaga = 1;
    [Tooltip("Apertura total del abanico en grados (0 = todos rectos).")]
    public float anguloAbanico = 0f;
    public int rafagas = 1;
    public float tiempoEntreRafagas = 0.3f;

    [Header("Direccion")]
    public bool apuntarAlJugador = true;
    [Tooltip("Direccion usada si no apunta al jugador.")]
    public Vector3 direccionFija = Vector3.left;

    [Header("Parabola (escupitajo en arco)")]
    [Tooltip("0 = recto. Con gravedad se lanza hacia arriba con 'anguloLanzamiento' y la velocidad justa " +
             "para caer sobre el jugador; el abanico abre el angulo de salida (unos caen antes y otros despues).")]
    public float gravedad = 0f;
    [Range(5f, 80f)] public float anguloLanzamiento = 45f;

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        for (int r = 0; r < rafagas; r++)
        {
            if (puntosDeDisparo != null && puntosDeDisparo.Length > 0)
            {
                foreach (Transform p in puntosDeDisparo)
                    if (p != null) DispararDesde(jefe, objetivo, p.position, false);
            }
            else
            {
                DispararDesde(jefe, objetivo, jefe.Posicion, true);
            }

            if (r < rafagas - 1) yield return jefe.Esperar(tiempoEntreRafagas);
        }
    }

    void DispararDesde(JefeBase jefe, Transform objetivo, Vector3 origen, bool desdeElCentro)
    {
        Vector3 baseDir = apuntarAlJugador ? jefe.Plano(objetivo.position - origen) : jefe.Plano(direccionFija);
        if (baseDir.sqrMagnitude < 0.0001f) baseDir = Vector3.left;
        baseDir.Normalize();

        // En 2.5D el abanico se abre en el plano XY; en 3D, en horizontal.
        Vector3 eje = jefe.Es2_5D ? Vector3.forward : Vector3.up;

        if (desdeElCentro)
        {
            Collider propio = jefe.GetComponent<Collider>();
            float radio = propio != null ? propio.bounds.extents.magnitude * 0.6f : 1f;
            origen += baseDir * radio;
        }

        if (gravedad > 0f)
        {
            DispararEnParabola(jefe, objetivo, origen, baseDir);
            return;
        }

        int n = Mathf.Max(1, proyectilesPorRafaga);
        for (int i = 0; i < n; i++)
        {
            float angulo = n > 1 ? Mathf.Lerp(-anguloAbanico * 0.5f, anguloAbanico * 0.5f, i / (float)(n - 1)) : 0f;
            Vector3 dir = Quaternion.AngleAxis(angulo, eje) * baseDir;
            Crear(origen).Lanzar(dir, velocidad, jefe.transform);
        }
    }

    // Lanza hacia arriba y hacia el jugador; la velocidad se calcula para que el proyectil
    // central caiga donde esta el jugador. El abanico cambia el angulo de salida.
    void DispararEnParabola(JefeBase jefe, Transform objetivo, Vector3 origen, Vector3 baseDir)
    {
        Vector3 horizontal = baseDir;
        horizontal.y = 0f;
        if (horizontal.sqrMagnitude < 0.0001f) horizontal = Vector3.left;
        horizontal.Normalize();

        float v = VelocidadParaCaerEn(objetivo != null && apuntarAlJugador ? objetivo.position : origen + horizontal * 8f, origen);

        int n = Mathf.Max(1, proyectilesPorRafaga);
        for (int i = 0; i < n; i++)
        {
            float extra = n > 1 ? Mathf.Lerp(-anguloAbanico * 0.5f, anguloAbanico * 0.5f, i / (float)(n - 1)) : 0f;
            float a = Mathf.Clamp(anguloLanzamiento + extra, 1f, 89f) * Mathf.Deg2Rad;
            Vector3 dir = horizontal * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
            ProyectilJefe p = Crear(origen);
            p.Lanzar(dir, v, jefe.transform);
            p.gravedad = gravedad;
        }
    }

    // Tiro parabolico: v^2 = g d^2 / (2 cos^2(a) (d tan(a) - h)). Si no hay solucion, usa "velocidad".
    public float VelocidadParaCaerEn(Vector3 destino, Vector3 origen)
    {
        Vector3 delta = destino - origen;
        float h = delta.y;
        delta.y = 0f;
        float d = delta.magnitude;
        float a = anguloLanzamiento * Mathf.Deg2Rad;
        float cos = Mathf.Cos(a);
        float denominador = 2f * cos * cos * (d * Mathf.Tan(a) - h);
        if (d < 0.1f || denominador <= 0.0001f) return velocidad;
        return Mathf.Clamp(Mathf.Sqrt(gravedad * d * d / denominador), 1f, 60f);
    }

    ProyectilJefe Crear(Vector3 posicion)
    {
        ProyectilJefe p = CrearSinSonido(posicion);
        if (p.sonidoImpacto == null) p.sonidoImpacto = sonidoChoque;
        return p;
    }

    ProyectilJefe CrearSinSonido(Vector3 posicion)
    {
        if (prefab != null)
        {
            // Los prefabs de proyectil miden 1 m: el tamano del ataque sigue mandando (y con el
            // collider, la dificultad). El tag Enemigo es el que golpea al jugador.
            ProyectilJefe p = Instantiate(prefab, posicion, Quaternion.identity);
            p.transform.localScale = Vector3.one * tamano;
            p.tag = Tags.Enemigo;
            return p;
        }

        GameObject go = GameObject.CreatePrimitive(formaPrueba);
        go.name = "Proyectil (prueba)";
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one * tamano;
        go.tag = Tags.Enemigo;
        int capa = LayerMask.NameToLayer("Proyectil");
        if (capa >= 0) go.layer = capa;
        go.GetComponent<Renderer>().material.color = colorPrueba;
        go.AddComponent<Rigidbody>();
        return go.AddComponent<ProyectilJefe>();
    }
}
