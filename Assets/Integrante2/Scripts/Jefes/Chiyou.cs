using System;
using System.Collections.Generic;
using UnityEngine;

// Jefe 4: Chiyou, el dios de la guerra (GDD 8.4). Nivel 4, China (dinastia Han), 3D.
// Rediseno (2026-12-02): una sola arma, el hacha (antes lanza, hacha y espada).
//   Fase 1: ataca con el hacha en combinaciones de tres golpes; cada golpe lo anuncia el brillo del
//           hacha, de un color distinto: embestida con el hacha por delante (celeste), hachazo al
//           suelo alrededor (naranja) y tajo horizontal barrido (rojo).
//   Fase 2 (desde la mitad de la vida): levanta una niebla espesa y ataca desde dentro de ella.
//           Su cuerpo no se ve; solo brilla el hacha cuando anuncia el golpe que viene.
//   Entre combinaciones camina hacia el jugador por la muralla (PersecucionJefe, solo en 3D).
//   Castigo: tras cada combinacion clava el hacha en el suelo y queda expuesto 2 s (en la niebla,
//            entonces se le ve).
//   Dano (balance 2026-12-02): recibe dano en todo momento salvo en el cambio de fase
//            (tiempoCambioDeFase, cuando levanta la niebla).
//   Postura (2026-12-03): el dano llena una barra; llena, Chiyou queda quebrado ~4,3 s (de rodillas
//            con el hacha clavada, clip "Quebrado"), expuesto y con dano doble.
//   Alivio (2026-12-03): en la niebla los anuncios duran lo mismo que en la fase 1, sin la
//            combinacion de doble embestida, y el tajo se rompe contra los mastiles de la arena.
//   Recompensa: chip Cronoespada (la entrega el Integrante 1 al escuchar OnBossDefeated).
//
// Si "fases" esta vacio al empezar, se configura sola con los valores del GDD.
public class Chiyou : JefeBase
{
    // Para que el nivel (Integrante 4) active su niebla de verdad (RenderSettings.fog, particulas...).
    // Estatico: quien se suscriba debe desuscribirse en OnDisable.
    public static event Action<Chiyou, bool> OnNieblaCambiada;

    [Header("Chiyou")]
    public Renderer hacha;
    [Tooltip("Onda del Tajo (Prefabs/Tajo_Chiyou: media luna roja). Vacio = caja de prueba.")]
    public GameObject ondaTajo;
    [Tooltip("Indice de la fase en que levanta la niebla (1 = fase 2).")]
    public int faseNiebla = 1;
    public float radioNiebla = 16f;
    public Color colorNiebla = new Color(0.75f, 0.78f, 0.8f, 0.55f);

    public bool EnNiebla { get; private set; }
    public GameObject Niebla { get; private set; }

    readonly List<Renderer> cuerpoVisible = new List<Renderer>();
    AtaqueBase[] ataques;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void LimpiarEventosChiyou()
    {
        OnNieblaCambiada = null;
    }

    protected override void Awake()
    {
        if (fases == null || fases.Length == 0) Configurar();
        base.Awake();

        ataques = GetComponents<AtaqueBase>();
        cuerpoVisible.Clear();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            if (!EsArma(r)) cuerpoVisible.Add(r);
        // Luz propia de la arena (la noche del nivel lo dejaba en silueta). Fuera de su jerarquia.
        if (GetComponent<LucesChiyou>() == null) gameObject.AddComponent<LucesChiyou>();
    }

    void OnDestroy()
    {
        if (Niebla != null) Destroy(Niebla);
    }

    void Update()
    {
        bool debe = FaseActual >= faseNiebla && Estado != EstadoJefe.Inactivo && Estado != EstadoJefe.Derrotado;
        if (debe != EnNiebla) PonerNiebla(debe);
        if (EnNiebla) ActualizarVisibilidad();
        // Cuando camina hacia el jugador (3D) la niebla lo acompana; al embestir se queda donde estaba.
        if (EnNiebla && Niebla != null && Estado == EstadoJefe.Esperando)
            Niebla.transform.position = Vector3.MoveTowards(Niebla.transform.position, Posicion, 6f * LocalTime.Delta(Posicion));
    }

    void PonerNiebla(bool niebla)
    {
        EnNiebla = niebla;
        if (niebla)
        {
            // No sigue a Chiyou cuando embiste; si camina entre ataques, si (Update).
            Niebla = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Niebla.name = "Niebla";
            Destroy(Niebla.GetComponent<Collider>());
            Niebla.transform.position = Posicion;
            Niebla.transform.localScale = Vector3.one * radioNiebla * 2f;
            // Sprites/Default no descarta caras traseras: tambien se ve desde dentro.
            Niebla.GetComponent<Renderer>().material = MaterialPrueba.Transparente(colorNiebla);
            Disenos.Niebla(Niebla, radioNiebla, colorNiebla);   // bancos de vapor en lugar de la esfera lisa
        }
        else
        {
            if (Niebla != null) Destroy(Niebla);
            Niebla = null;
            MostrarTodo();
        }
        if (niebla) ReproducirSonido(SonidoPropio("niebla"));
        Debug.Log("[Chiyou] " + (niebla ? "Levanta una niebla espesa." : "La niebla se disipa."));
        OnNieblaCambiada?.Invoke(this, niebla);
    }

    // En la niebla: el cuerpo solo se ve cuando esta expuesto; el hacha, tambien cuando anuncia un golpe.
    void ActualizarVisibilidad()
    {
        bool cuerpo = Expuesto;
        foreach (Renderer r in cuerpoVisible) if (r != null) r.enabled = cuerpo;
        foreach (Renderer a in Armas()) if (a != null) a.enabled = cuerpo || ArmaAnunciando(a);
    }

    void MostrarTodo()
    {
        foreach (Renderer r in cuerpoVisible) if (r != null) r.enabled = true;
        foreach (Renderer a in Armas()) if (a != null) a.enabled = true;
    }

    public bool CuerpoVisible => cuerpoVisible.Count == 0 || cuerpoVisible[0] == null || cuerpoVisible[0].enabled;

    public bool ArmaAnunciando(Renderer arma)
    {
        if (ataques == null) return false;
        foreach (AtaqueBase a in ataques)
            if (a != null && a.arma == arma && a.Anunciando) return true;
        return false;
    }

    IEnumerable<Renderer> Armas()
    {
        yield return hacha;
    }

    bool EsArma(Renderer r)
    {
        return r != null && r == hacha;
    }

    // ---------------------------------------------------------------- configuracion

    // Crea el hacha, los golpes, las combinaciones y las fases. Reemplaza lo que hubiera.
    public void Configurar()
    {
        nombreJefe = "Chiyou";
        vidaMaxima = 72f;
        pausaAlActivarse = 1.5f;
        tiempoCambioDeFase = 2f;
        soloRecibeDanoEnCastigo = false;             // dano siempre; inmune solo en el cambio de fase
        colorExpuesto = new Color(1f, 0.6f, 0.3f);

        usaPostura = true;
        posturaMaxima = 20f;                         // ~20 pulsos (1 de dano cada uno)
        tiempoQuebrado = 103f / 24f;                 // clip Quebrado: cuadros 531-634 a 24 fps
        danoQuebrado = 2f;
        esperaRecuperarPostura = 3f;
        recuperacionPostura = 3f;

        foreach (AtaqueBase viejo in GetComponents<AtaqueBase>()) Borrar(viejo);
        CrearArmas();

        // Nivel 4 es 3D: entre combinaciones camina hacia el jugador por el tramo de muralla
        // (x 122-158 con el jefe en x 150; el adarve mide 8 m de ancho).
        var persecucion = GetComponent<PersecucionJefe>();
        if (persecucion == null) persecucion = gameObject.AddComponent<PersecucionJefe>();
        persecucion.velocidad = 2.43f;              // la del ciclo Caminar: los pies no patinan
        persecucion.distanciaDeGolpe = 8f;
        persecucion.limitesX = new Vector2(-28f, 8f);
        persecucion.limitesZ = new Vector2(-2f, 2f);

        // Golpes (no van en las fases: los usan las combinaciones).
        // Embestida: se lanza hacia el jugador con el hacha por delante.
        var estocada = gameObject.AddComponent<AtaqueCarga>();
        estocada.nombre = "Embestida";
        estocada.arma = hacha;
        estocada.tiempoAnuncio = 0.7f;
        estocada.colorAnuncio = new Color(0.4f, 0.9f, 1f);
        estocada.velocidad = 14f;                    // balance: antes 24 m/s, demasiado rapida para esquivarla
        estocada.distanciaMaxima = 10f;
        estocada.radioGolpe = 2.5f;
        estocada.velocidadRegreso = 10f;

        var hachazo = gameObject.AddComponent<AtaqueArea>();
        hachazo.nombre = "Hachazo";
        hachazo.arma = hacha;
        hachazo.tiempoAnuncio = 0.8f;
        hachazo.colorAnuncio = new Color(1f, 0.55f, 0.15f);
        hachazo.donde = AtaqueArea.Donde.AlrededorDelJefe;
        hachazo.radio = 5f;
        hachazo.tiempoAviso = 0.4f;
        hachazo.duracionActiva = 0.3f;

        var tajo = gameObject.AddComponent<AtaqueBarrido>();
        // Tajo horizontal: la onda del barrido del hacha (media luna roja) sale hacia donde esta el
        // robot al soltar el golpe, tambien en el aire, y sigue recta: si se queda quieto le llega.
        tajo.nombre = "Tajo";
        tajo.arma = hacha;
        tajo.tiempoAnuncio = 0.6f;
        tajo.colorAnuncio = new Color(1f, 0.25f, 0.25f);
        tajo.alcance = 14f;
        tajo.velocidad = 16f;                        // balance: antes 22 m/s (como el coletazo de Tiamat)
        tajo.alto = 2.5f;
        tajo.fondo = 10f;
        tajo.prefabOla = ondaTajo;
        tajo.apuntarAlJugador = true;
        tajo.obstaculos = new[] { "Mastil" };         // Mastil_1 del nivel 4: cobertura contra el tajo

        fases = new[]
        {
            new FaseJefe { nombre = "Fase 1: el hacha", empiezaConVida = 1f, pausaEntreAtaques = 1.7f,
                           ataques = new AtaqueBase[]
                           {
                               Combinacion("Embestida y tajo", 1f, estocada, tajo),
                               Combinacion("Hachazo y embestida", 1f, hachazo, estocada),
                               Combinacion("Tajo, hachazo y embestida", 1f, tajo, hachazo, estocada),
                           } },
            new FaseJefe { nombre = "Fase 2: desde la niebla", empiezaConVida = 0.5f, pausaEntreAtaques = 1.4f,
                           ordenAleatorio = true,
                           ataques = new AtaqueBase[]
                           {
                               // Alivio: anuncios normales (no se le ve: ya es bastante) y sin doble embestida.
                               Combinacion("Embestida y tajo (niebla)", 1f, estocada, tajo),
                               Combinacion("Hachazo y embestida (niebla)", 1f, hachazo, estocada),
                               Combinacion("Tajo, hachazo y embestida (niebla)", 1f, tajo, hachazo, estocada),
                           } },
        };
    }

    AtaqueCombinacion Combinacion(string nombre, float escalaAnuncio, params AtaqueBase[] golpes)
    {
        var c = gameObject.AddComponent<AtaqueCombinacion>();
        c.nombre = nombre;
        c.tiempoAnuncio = 0.3f;                      // se pone en guardia; cada golpe tiene su brillo
        c.colorAnuncio = new Color(0.9f, 0.75f, 0.4f);
        c.ventanaCastigo = 2f;                       // clava el hacha en el suelo
        c.golpes = golpes;
        c.escalaAnuncioGolpes = escalaAnuncio;
        return c;
    }

    void CrearArmas()
    {
        foreach (string n in new[] { "Lanza", "Hacha", "Espada" })   // tambien las de la version con 3 armas
        {
            Transform viejo = transform.Find(n);
            if (viejo != null) Borrar(viejo.gameObject);
        }

        // Sustituto hasta que el prefab ponga el modelo: una hoja de hacha de bronce junto a la capsula.
        GameObject h = PiezaPrueba.Crear(PrimitiveType.Cube, "Hacha", transform,
                                         new Vector3(-0.65f, 0.25f, -0.25f), new Vector3(1f, 1f, 0.15f));
        PiezaPrueba.Colorear(h, new Color(0.55f, 0.42f, 0.2f), false);
        hacha = h.GetComponent<Renderer>();
    }

    static void Borrar(UnityEngine.Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
