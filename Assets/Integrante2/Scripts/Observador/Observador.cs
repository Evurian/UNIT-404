using UnityEngine;

// Campo de vision de un Observador (humano, guardia o sacerdote).
// Va en un hijo (sin tag) del cuerpo del Observador, con un SphereCollider en modo Trigger (Awake le pone
// el radio del alcance: en las escenas guardadas puede ser minimo).
// El forward (eje Z azul) del objeto es hacia donde mira.
// Mientras UNIT-404 este dentro del cono y sin nada en medio, sube la barra de anomalia.
// Ser visto NO quita vida (GDD 5.4).
[RequireComponent(typeof(SphereCollider))]
public class Observador : MonoBehaviour
{
    [Header("Vision")]
    public float alcance = 7f;
    [Tooltip("Apertura total del cono en grados.")]
    [Range(1f, 180f)] public float anguloVision = 70f;
    [Tooltip("Capas que tapan la vision (paredes, columnas...).")]
    public LayerMask capasQueTapan = ~0;

    [Header("Anomalia")]
    [Tooltip("Puntos de anomalia (de 100) por segundo mientras ve al jugador.")]
    public float anomaliaPorSegundo = 25f;
    [Tooltip("Sonido 'Alerta de anomalia' (GDD 5.9) cuando empieza a ver al jugador. Opcional.")]
    public AudioClip sonidoAlerta;

    [Header("Cono visible")]
    [Tooltip("Cono siempre visible (los niveles 1 y 2 lo muestran). Si esta desactivado, solo se ve mientras dura el chip Vision.")]
    public bool mostrarCono = true;
    [Tooltip("Activado: el cono se abre en vertical (2.5D, vista de lado). Desactivado: en horizontal (3D).")]
    public bool conoVertical = true;
    [Tooltip("Cono de verdad (3D) en vez de abanico plano. En los niveles 3D (LevelSettings Mode3D) se activa solo.")]
    public bool cono3D = false;
    public Color colorNormal = new Color(1f, 1f, 0.4f, 0.18f);
    public Color colorViendo = new Color(1f, 0.2f, 0.2f, 0.35f);

    public bool ViendoAlJugador => Time.time - ultimaVezVisto < 0.15f;
    public bool ConoVisible => mostrarCono || Time.time < visionHasta;

    [Tooltip("Cuerpo del guardia (no tapa su propia vista). Vacio = el padre de este objeto.")]
    public Transform cuerpo;

    // El cuerpo del guardia: no tapa su propia vista. EnemigoHumano saca la vision del cuerpo (para que
    // el Pulso no dane al guardia al tocar el cono) y la asigna aqui.
    Transform CuerpoPropio => cuerpo != null ? cuerpo : (transform.parent != null ? transform.parent : transform);

    float ultimaVezVisto = -10f;
    float visionHasta = -10f;       // chip Vision: el cono se ve hasta este Time.time
    Transform jugadorCerca;
    Material materialCono;
    MeshRenderer rendererCono;

    void Reset()
    {
        var esfera = GetComponent<SphereCollider>();
        esfera.isTrigger = true;
        esfera.radius = alcance;
    }

    void Awake()
    {
        var esfera = GetComponent<SphereCollider>();
        esfera.isTrigger = true;
        float escala = Mathf.Max(0.0001f, transform.lossyScale.x);
        esfera.radius = alcance / escala;

        if (LevelSettings.Instance != null && LevelSettings.Instance.mode == FlightMode.Mode3D) cono3D = true;
        CrearCono();
        ActualizarCono();
    }

    // Contrato comun (ACUERDOS 5): el chip Vision muestra los campos de vision N segundos.
    void OnEnable()  { GameEvents.OnVisionActivated += MostrarVision; }
    void OnDisable() { GameEvents.OnVisionActivated -= MostrarVision; }

    void MostrarVision(float segundos)
    {
        visionHasta = Mathf.Max(visionHasta, Time.time + segundos);   // una activacion corta no acorta otra larga
        ActualizarCono();
    }

    // El trigger solo dice si el jugador esta cerca. La comprobacion se hace en FixedUpdate
    // porque OnTriggerStay deja de llamarse cuando el Rigidbody del jugador se "duerme"
    // (por ejemplo, si aterriza y se queda quieto delante del guardia).
    void OnTriggerEnter(Collider otro)
    {
        GameObject g = DanoJugador.JugadorDe(otro);
        if (g != null) jugadorCerca = g.transform;
    }

    void OnTriggerExit(Collider otro)
    {
        GameObject g = DanoJugador.JugadorDe(otro);
        if (g != null && g.transform == jugadorCerca) jugadorCerca = null;
    }

    void FixedUpdate()
    {
        if (jugadorCerca == null || !jugadorCerca.gameObject.activeInHierarchy) return;
        if (!PuedeVer(jugadorCerca)) return;

        if (!ViendoAlJugador)
            SonidosI2.Reproducir(SonidosI2.O(sonidoAlerta, "observador_alerta"), transform.position, 0.8f);

        ultimaVezVisto = Time.time;
        Anomalia.Sumar(anomaliaPorSegundo * Time.fixedDeltaTime);
    }

    void Update()
    {
        ActualizarCono();
    }

    void ActualizarCono()
    {
        if (rendererCono != null) rendererCono.enabled = ConoVisible;
        if (materialCono != null) materialCono.color = ViendoAlJugador ? colorViendo : colorNormal;
    }

    public bool PuedeVer(Transform jugador)
    {
        Vector3 haciaJugador = jugador.position - transform.position;
        if (haciaJugador.magnitude > alcance) return false;
        if (Vector3.Angle(transform.forward, haciaJugador) > anguloVision * 0.5f) return false;

        // Linea de vision: algo que no sea el jugador ni el propio observador la tapa.
        RaycastHit[] golpes = Physics.RaycastAll(transform.position, haciaJugador.normalized, haciaJugador.magnitude, capasQueTapan, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in golpes)
        {
            if (DanoJugador.EsJugador(h.collider)) continue;
            if (h.transform.IsChildOf(CuerpoPropio)) continue;
            return false;
        }
        return true;
    }

    // Abanico plano semitransparente que muestra el campo de vision (o un cono, con cono3D).
    void CrearCono()
    {
        if (cono3D) { CrearCono3D(); return; }
        const int segmentos = 24;
        Vector3 eje = conoVertical ? Vector3.right : Vector3.up;
        float escala = Mathf.Max(0.0001f, transform.lossyScale.x);
        float largo = alcance / escala;

        var vertices = new Vector3[segmentos + 2];
        var triangulos = new int[segmentos * 3];
        vertices[0] = Vector3.zero;
        for (int i = 0; i <= segmentos; i++)
        {
            float a = -anguloVision * 0.5f + anguloVision * i / segmentos;
            vertices[i + 1] = Quaternion.AngleAxis(a, eje) * Vector3.forward * largo;
        }
        for (int i = 0; i < segmentos; i++)
        {
            triangulos[i * 3] = 0;
            triangulos[i * 3 + 1] = i + 1;
            triangulos[i * 3 + 2] = i + 2;
        }

        var malla = new Mesh { name = "ConoVision" };
        malla.vertices = vertices;
        malla.triangles = triangulos;
        malla.RecalculateNormals();
        malla.RecalculateBounds();

        var cono = new GameObject("ConoVision");
        cono.transform.SetParent(transform, false);
        cono.AddComponent<MeshFilter>().sharedMesh = malla;
        materialCono = MaterialPrueba.Transparente(colorNormal);
        rendererCono = cono.AddComponent<MeshRenderer>();
        rendererCono.sharedMaterial = materialCono;
    }

    // Cono abierto (sin tapa) del alcance y la apertura de la vision, con las caras por los dos lados.
    void CrearCono3D()
    {
        const int segmentos = 28;
        float escala = Mathf.Max(0.0001f, transform.lossyScale.x);
        float largo = alcance / escala;
        float a = anguloVision * 0.5f * Mathf.Deg2Rad;
        float radio = largo * Mathf.Sin(a), fondo = largo * Mathf.Cos(a);

        var vertices = new Vector3[segmentos + 1];
        var triangulos = new int[segmentos * 6];
        vertices[0] = Vector3.zero;
        for (int i = 0; i < segmentos; i++)
        {
            float t = i * Mathf.PI * 2f / segmentos;
            vertices[i + 1] = new Vector3(Mathf.Cos(t) * radio, Mathf.Sin(t) * radio, fondo);
        }
        for (int i = 0; i < segmentos; i++)
        {
            int b = i + 1, c = (i + 1) % segmentos + 1;
            triangulos[i * 6] = 0; triangulos[i * 6 + 1] = b; triangulos[i * 6 + 2] = c;
            triangulos[i * 6 + 3] = 0; triangulos[i * 6 + 4] = c; triangulos[i * 6 + 5] = b;
        }
        var malla = new Mesh { name = "ConoVision3D" };
        malla.vertices = vertices;
        malla.triangles = triangulos;
        malla.RecalculateNormals();
        malla.RecalculateBounds();

        var cono = new GameObject("ConoVision");
        cono.transform.SetParent(transform, false);
        cono.AddComponent<MeshFilter>().sharedMesh = malla;
        materialCono = MaterialPrueba.Transparente(colorNormal);
        rendererCono = cono.AddComponent<MeshRenderer>();
        rendererCono.sharedMaterial = materialCono;
        rendererCono.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 eje = conoVertical ? transform.right : transform.up;
        Vector3 izq = Quaternion.AngleAxis(-anguloVision * 0.5f, eje) * transform.forward;
        Vector3 der = Quaternion.AngleAxis(anguloVision * 0.5f, eje) * transform.forward;
        Gizmos.DrawLine(transform.position, transform.position + izq * alcance);
        Gizmos.DrawLine(transform.position, transform.position + der * alcance);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * alcance);
    }
}
