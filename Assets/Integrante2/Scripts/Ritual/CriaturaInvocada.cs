using UnityEngine;

// Criatura invocada por un ritual completado (GDD 4 y 5.4): "variante de los enemigos base" (GDD 15).
// Es una copia de un enemigo del nivel (un lancero si hay; si no, el propio sacerdote) mas grande, oscura y
// morada, envuelta en un aura morada translucida que late (hijo "Aura") y con luz morada, el doble de vida y mas rapida, que sabe siempre donde esta el jugador (cazador).
// Mas debil que el jefe. Al morir siempre suelta 2 fragmentos de combustible y, a veces, un chip de apoyo
// (ChipPickup.Spawn, del Integrante 1).
[RequireComponent(typeof(EnemigoHumano))]
public class CriaturaInvocada : MonoBehaviour
{
    public const int Fragmentos = 2;
    public const string Nombre = "CriaturaInvocada";
    public const float Escala = 1.25f;
    public const string NombreAura = "Aura";
    static readonly Color Tinte = new Color(0.45f, 0.3f, 0.62f);
    public static readonly ChipId[] ChipsDeApoyo = { ChipId.PulsoTriple, ChipId.Iman, ChipId.Vision, ChipId.Bateria };
    static readonly Color Aura = new Color(0.6f, 0.2f, 0.9f);

    [Range(0f, 1f)] public float probabilidadChip = 0.35f;

    public bool Solto { get; private set; }
    public Renderer RendererAura => aura;
    EnemigoHumano enemigo;
    Renderer aura;
    Light luz;

    void Awake()
    {
        enemigo = GetComponent<EnemigoHumano>();
        enemigo.AlMorir += Soltar;
        CrearAura();
        luz = GetComponentInChildren<Light>();
    }

    // El aura late (y la luz con ella) para que se distinga de un enemigo normal tambien en 2.5D.
    void Update()
    {
        if (aura == null) return;
        if (enemigo.Muerto) { aura.enabled = false; if (luz != null) luz.enabled = false; return; }
        float l = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        Color c = Aura; c.a = Mathf.Lerp(0.12f, 0.3f, l);
        aura.sharedMaterial.color = c;
        if (luz != null) luz.intensity = Mathf.Lerp(2f, 4f, l);
    }

    // Capsula translucida algo mayor que su collider, sin collider propio (no tapa ni recibe golpes).
    void CrearAura()
    {
        var cap = GetComponent<CapsuleCollider>();
        if (cap == null) return;
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        g.name = NombreAura;
        DestroyImmediate(g.GetComponent<Collider>());
        g.layer = gameObject.layer;
        g.transform.SetParent(transform, false);
        g.transform.localPosition = cap.center;
        float d = cap.radius * 2f * 1.25f;
        g.transform.localScale = new Vector3(d, cap.height * 0.5f * 1.06f, d);   // la capsula primitiva mide 1 x 2 x 1
        aura = g.GetComponent<Renderer>();
        aura.sharedMaterial = MaterialPrueba.Transparente(new Color(Aura.r, Aura.g, Aura.b, 0.2f));
        aura.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnDestroy()
    {
        if (enemigo != null) enemigo.AlMorir -= Soltar;
    }

    // Suelta los fragmentos (y quiza un chip) donde cayo, a la altura del pecho: el robot vuela.
    public void Soltar()
    {
        if (Solto) return;
        Solto = true;
        var col = GetComponent<Collider>();
        Vector3 c = col != null ? col.bounds.center : transform.position;
        for (int i = 0; i < Fragmentos; i++)
            CrearFragmento(c + new Vector3((i - (Fragmentos - 1) * 0.5f) * 1.2f, 0.6f, 0f));
        if (Random.value < probabilidadChip)
            ChipPickup.Spawn(ChipsDeApoyo[Random.Range(0, ChipsDeApoyo.Length)], c + Vector3.up * 1.6f);
    }

    // Igual que los fragmentos de LevelSceneBuilder: esfera verde de 0,6 m, trigger con tag Fragmento.
    public static GameObject CrearFragmento(Vector3 posicion)
    {
        // Con el mismo aspecto que los fragmentos del nivel, si hay alguno a la vista.
        foreach (GameObject modelo in GameObject.FindGameObjectsWithTag(Tags.Fragmento))
        {
            if (modelo.name.StartsWith("Fragmento_Criatura")) continue;
            GameObject copia = Instantiate(modelo, posicion, modelo.transform.rotation);
            copia.name = "Fragmento_Criatura";
            return copia;
        }
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "Fragmento_Criatura";
        g.tag = Tags.Fragmento;
        int capa = LayerMask.NameToLayer("Coleccionable");
        if (capa >= 0) g.layer = capa;
        g.transform.position = posicion;
        g.transform.localScale = Vector3.one * 0.6f;
        g.GetComponent<Collider>().isTrigger = true;
        g.GetComponent<Renderer>().sharedMaterial = MaterialPrueba.Opaco(new Color(0.3f, 0.9f, 0.5f));
        return g;
    }

    // ------------------------------------------------------------------ invocacion
    // Crea la criatura junto al sacerdote, del lado del jugador (si alli no hay suelo, del otro lado o encima).
    public static EnemigoHumano Invocar(RitualSacerdote sacerdote)
    {
        EnemigoHumano plantilla = Plantilla(sacerdote);
        if (plantilla == null) return null;
        Transform origen = sacerdote.transform;

        // Se copia bajo un padre inactivo: asi se arregla antes de que corra su Awake.
        var espera = new GameObject("EsperaCriatura");
        espera.SetActive(false);
        GameObject g = Instantiate(plantilla.gameObject, espera.transform);
        g.name = Nombre;

        foreach (var r in g.GetComponents<RitualSacerdote>()) DestroyImmediate(r);
        foreach (var r in g.GetComponents<CriaturaInvocada>()) DestroyImmediate(r);
        Transform ritual = g.transform.Find(RitualSacerdote.NombreVisual);
        if (ritual != null) DestroyImmediate(ritual.gameObject);

        var e = g.GetComponent<EnemigoHumano>();
        if (e.tipo == TipoEnemigo.Arquero) e.Configurar(TipoEnemigo.Lancero);   // el arquero no deja su puesto: esta caza
        else e.Configurar(e.tipo);
        e.observador = null;                     // la vision es de la plantilla (y la criatura no la necesita)
        if (e.visual != null)
        {
            e.visual.observador = null;
            e.visual.colorOjosAlerta = new Color(0.8f, 0.3f, 1f) * 5f;
        }
        e.cazador = true;
        e.vidaMaxima *= 2f;
        e.velocidadPersecucion *= 1.3f;
        e.velocidadPatrulla = Mathf.Max(e.velocidadPatrulla, 1f);

        // Mas grande y con los pies en el suelo del sacerdote.
        var colP = plantilla.GetComponent<Collider>();
        float bajo = (plantilla.transform.position.y - (colP != null ? colP.bounds.min.y : plantilla.transform.position.y - 1.5f)) * Escala;   // del pivote a los pies
        var colS = origen.GetComponent<Collider>();
        float piesSacerdote = colS != null ? colS.bounds.min.y : origen.position.y - 1.5f;
        Vector3 escala = plantilla.transform.lossyScale * Escala;
        Vector3 pos = Lugar(origen, colS, piesSacerdote) + Vector3.up * bajo;

        Oscurecer(g);
        var luz = new GameObject("AuraLuz").AddComponent<Light>();
        luz.transform.SetParent(g.transform, false);
        luz.type = LightType.Point; luz.color = Aura; luz.range = 4f; luz.intensity = 3f; luz.shadows = LightShadows.None;

        // Colocada antes de activarse (EnemigoHumano.Awake toma su puesto de alli). El padre de espera esta en
        // el origen y sin escala: local = mundo.
        g.transform.localPosition = pos;
        g.transform.localRotation = plantilla.transform.rotation;
        g.transform.localScale = escala;
        g.AddComponent<CriaturaInvocada>();
        g.SetActive(true);
        g.transform.SetParent(plantilla.transform.parent, true);   // aqui se activa y corre Awake
        Destroy(espera);
        return e;
    }

    // Un lancero vivo del nivel (el mas cercano al sacerdote); si no hay, el propio sacerdote.
    static EnemigoHumano Plantilla(RitualSacerdote sacerdote)
    {
        EnemigoHumano mejor = null;
        float mejorD = float.MaxValue;
        foreach (EnemigoHumano e in FindObjectsByType<EnemigoHumano>(FindObjectsSortMode.None))
        {
            if (e.Muerto || e.cazador || e.tipo != TipoEnemigo.Lancero) continue;
            float d = (e.transform.position - sacerdote.transform.position).sqrMagnitude;
            if (d < mejorD) { mejor = e; mejorD = d; }
        }
        return mejor != null ? mejor : sacerdote.Enemigo;
    }

    // Punto en el suelo a 1,8 m del sacerdote hacia el jugador; si alli no hay suelo, del otro lado; si tampoco, el suyo.
    static Vector3 Lugar(Transform origen, Collider propio, float pies)
    {
        GameObject j = GameObject.FindGameObjectWithTag(Tags.Player);
        Vector3 hacia = j != null ? j.transform.position - origen.position : Vector3.left;
        bool es3D = LevelSettings.Instance != null && LevelSettings.Instance.mode == FlightMode.Mode3D;
        hacia.y = 0f;
        if (!es3D) hacia.z = 0f;
        if (hacia.sqrMagnitude < 0.01f) hacia = Vector3.left;
        hacia = hacia.normalized;

        Vector3 suelo = new Vector3(origen.position.x, pies, origen.position.z);
        foreach (Vector3 d in new[] { hacia, -hacia })
        {
            Vector3 p = suelo + d * 1.8f;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider != propio && !DanoJugador.EsJugador(h.collider) && h.collider.GetComponentInParent<EnemigoHumano>() == null) return new Vector3(p.x, h.point.y, p.z);
        }
        return suelo;
    }

    // Copias oscuras y algo moradas de los materiales del modelo, y un aura transparente alrededor.
    static void Oscurecer(GameObject g)
    {
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.enabled) continue;                         // la capsula va oculta
            Material[] ms = r.materials;                      // copias propias: no cambia el modelo original
            foreach (Material m in ms)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * Tinte);
                else if (m.HasProperty("_Color")) m.color *= Tinte;
            }
            r.materials = ms;
        }
    }
}
