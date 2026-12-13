using UnityEngine;

// Luz propia de la arena de Chiyou (QA 2026-12-07). Al entrar a la arena, el ambiente del nivel
// (ArenaAmbience, Integrante 4) pasa a la noche: luz ambiente ~0,03 y sol 0,35. La armadura oscura
// de Chiyou quedaba como una silueta negra sobre el verde. Tiamat, Apofis y Cronos se leen por su
// contraluz, sus antorchas o su dorado; Chiyou no traia nada.
//   - LuzClave: un foco calido que lo sigue desde el lado del jugador (-X) y algo por delante
//     (-Z, hacia la camara). En la niebla (fase 2) baja a casi nada, salvo cuando queda expuesto
//     (castigo, quebrado), para no delatarlo dentro de ella.
//   - LuzRelleno: un punto calido delante del pecho, para los brillos de la armadura metalica.
//   - Braseros: cuatro braseros de bronce a lo largo de la arena, con llama y luz que parpadea.
// Se crea solo en juego (Start), fuera de la jerarquia de Chiyou: asi la niebla no oculta los
// braseros como si fueran parte de su cuerpo. Al vencerlo los braseros siguen y el foco se apaga.
[RequireComponent(typeof(Chiyou))]
public class LucesChiyou : MonoBehaviour
{
    public const string NombreRaiz = "LucesArenaChiyou";

    [Header("Foco sobre Chiyou")]
    public Color colorClave = new Color(1f, 0.74f, 0.5f);
    public float intensidadClave = 220f;
    [Tooltip("Relleno puntual delante del pecho (hacia la camara): saca los brillos de la armadura metalica.")]
    public float intensidadRelleno = 12f;
    [Tooltip("Intensidad del foco en la niebla mientras no esta expuesto (fraccion).")]
    [Range(0f, 1f)] public float claveEnNiebla = 0.08f;
    public Vector3 desdeClave = new Vector3(-7f, 6f, -6f);

    [Header("Braseros de la arena")]
    public Color colorBrasero = new Color(1f, 0.55f, 0.2f);
    public float intensidadBrasero = 4f;
    public float rangoBrasero = 11f;
    [Tooltip("Posiciones respecto a donde empieza Chiyou (x a lo largo de la arena, z hacia el fondo).")]
    public Vector3[] braseros =
    {
        new Vector3(-22f, 0f, 4.5f), new Vector3(-14f, 0f, -4.5f), new Vector3(-6f, 0f, 4.5f), new Vector3(2f, 0f, -4.5f),
    };

    Chiyou chiyou;
    Light clave, relleno;
    float factor;   // 0-1 del foco, con fundido

    public Light LuzClave => clave;
    public Transform Raiz { get; private set; }
    public float IntensidadClaveActual => clave != null ? clave.intensity : 0f;

    void Awake() => chiyou = GetComponent<Chiyou>();

    void Start()
    {
        if (!Application.isPlaying) return;
        Raiz = new GameObject(NombreRaiz).transform;
        Vector3 origen = transform.position;
        float suelo = Suelo(origen.x, origen.z, origen.y);

        var go = new GameObject("LuzClave");
        go.transform.SetParent(Raiz, false);
        clave = go.AddComponent<Light>();
        clave.type = LightType.Spot;
        clave.color = colorClave;
        clave.range = 24f;
        clave.spotAngle = 70f;
        clave.innerSpotAngle = 40f;
        clave.shadows = LightShadows.None;
        clave.intensity = 0f;

        var gr = new GameObject("LuzRelleno");
        gr.transform.SetParent(Raiz, false);
        relleno = gr.AddComponent<Light>();
        relleno.type = LightType.Point;
        relleno.color = colorClave;
        relleno.range = 12f;
        relleno.shadows = LightShadows.None;
        relleno.intensity = 0f;

        for (int i = 0; i < braseros.Length; i++)
        {
            // Sobre el adarve: si a esa distancia del centro no hay suelo a la altura de la arena (la
            // muralla es mas angosta), se acerca al centro.
            float x = origen.x + braseros[i].x, z = origen.z + braseros[i].z, y = Suelo(x, z, suelo);
            for (int k = 0; k < 3 && Mathf.Abs(y - suelo) > 1.5f; k++) { z = origen.z + (z - origen.z) * 0.6f; y = Suelo(x, z, suelo); }
            if (Mathf.Abs(y - suelo) > 1.5f) y = suelo;
            CrearBrasero("Brasero_" + (i + 1), new Vector3(x, y, z));
        }
        Seguir();
    }

    void OnDestroy()
    {
        if (Raiz != null) Destroy(Raiz.gameObject);
    }

    void LateUpdate()
    {
        if (clave == null) return;
        float objetivo;
        if (chiyou.Estado == EstadoJefe.Inactivo || chiyou.Estado == EstadoJefe.Derrotado) objetivo = 0f;
        else if (chiyou.EnNiebla && !chiyou.Expuesto) objetivo = claveEnNiebla;
        else objetivo = 1f;
        factor = Mathf.MoveTowards(factor, objetivo, Time.deltaTime * 2f);
        clave.intensity = intensidadClave * factor;
        clave.enabled = factor > 0.001f;
        relleno.intensity = intensidadRelleno * factor;
        relleno.enabled = clave.enabled;
        Seguir();
    }

    // Centro aproximado del cuerpo (el collider de Chiyou), visto desde el lado del jugador.
    Vector3 Centro()
    {
        var c = GetComponent<Collider>();
        if (c is CapsuleCollider cap) return transform.TransformPoint(cap.center);
        if (c is BoxCollider caja) return transform.TransformPoint(caja.center);
        return transform.position + Vector3.up * 3f;
    }

    void Seguir()
    {
        if (clave == null) return;
        Vector3 centro = Centro();
        clave.transform.position = centro + desdeClave;
        clave.transform.rotation = Quaternion.LookRotation(centro - clave.transform.position);
        if (relleno != null) relleno.transform.position = centro + new Vector3(-4.5f, 1f, -3f);
    }

    void CrearBrasero(string nombre, Vector3 pie)
    {
        var b = new GameObject(nombre).transform;
        b.SetParent(Raiz, false);
        b.position = pie;
        var bronce = new Color(0.42f, 0.27f, 0.12f);
        PiezaPrueba.Colorear(PiezaPrueba.Crear(PrimitiveType.Cylinder, "Pie", b, new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 0.6f, 0.18f)), bronce, false);
        PiezaPrueba.Colorear(PiezaPrueba.Crear(PrimitiveType.Cylinder, "Cuenco", b, new Vector3(0f, 1.25f, 0f), new Vector3(1f, 0.18f, 1f)), bronce, false);
        var llama = new GameObject("Llama").transform;
        llama.SetParent(b, false);
        llama.localPosition = new Vector3(0f, 1.45f, 0f);
        PiezaPrueba.Colorear(PiezaPrueba.Crear(PrimitiveType.Sphere, "Lengua", llama, new Vector3(0f, 0.15f, 0f), new Vector3(0.32f, 0.8f, 0.32f)), new Color(1f, 0.55f, 0.12f), true);
        PiezaPrueba.Colorear(PiezaPrueba.Crear(PrimitiveType.Sphere, "Nucleo", llama, new Vector3(0f, 0.02f, 0f), new Vector3(0.2f, 0.45f, 0.2f)), new Color(1f, 0.92f, 0.6f), true);

        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(b, false);
        luz.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        luz.type = LightType.Point;
        luz.color = colorBrasero;
        luz.range = rangoBrasero;
        luz.intensity = intensidadBrasero;
        luz.shadows = LightShadows.None;
        var p = llama.gameObject.AddComponent<LlamaParpadeo>();
        p.luz = luz;
        SonidosI2.Bucle(SonidosI2.Clip("brasero"), luz.transform, 0.6f, true, 12f);   // crepita solo de cerca
    }

    // Suelo bajo (x, z): el primer collider solido debajo, sin contar a Chiyou ni al jugador.
    float Suelo(float x, float z, float porDefecto)
    {
        float mejor = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(new Vector3(x, transform.position.y + 12f, z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform) || h.collider.CompareTag(Tags.Jefe) || h.collider.CompareTag("Player")) continue;
            if (h.collider.transform.root.name.StartsWith("Limites")) continue;
            if (h.point.y > mejor) mejor = h.point.y;
        }
        return float.IsNegativeInfinity(mejor) ? porDefecto : mejor;
    }
}
