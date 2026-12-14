using System;
using System.Collections.Generic;
using UnityEngine;

// Jefe 2: Apofis, la serpiente del caos (GDD 8.2). Nivel 2, Egipto (Tebas), 2.5D.
//   Fase 1: ondas por el suelo (azota el enroscado y levanta olas de arena que se saltan), mordida
//           (se desliza por el suelo y muerde, como una serpiente real: nunca salta) y veneno en arco.
//   Fase 2 (desde la mitad de la vida): apaga las antorchas; solo se ven sus ojos
//           y cae arena del techo, ademas de los ataques de la fase 1.
//   Castigo: UNIT-404 enciende las antorchas con disparos; la luz aturde a Apofis 2 s.
//           Al pasar el aturdimiento las vuelve a apagar.
//   Recompensa: chip Esquiva de fase y el modulo de profundidad (los entrega el Integrante 1
//               al escuchar OnBossDefeated).
//
// Las antorchas vienen en el prefab (hijo "Antorchas") y al empezar se sueltan del jefe para
// quedarse fijas en la arena. Si el nivel tiene sus propias antorchas, basta con arrastrarlas
// al campo "antorchas" y borrar las del prefab. Se llaman AntorchaApofis_N: el nivel 2 ya tiene
// sus propias "Antorcha_N" (obstaculos con arte de Egipto) y GameObject.Find las confundiria.
// Si "fases" esta vacio al empezar, se configura sola con los valores del GDD.
public class Apofis : JefeBase
{
    // Para que el nivel (Integrante 4) baje sus luces cuando Apofis apaga las antorchas.
    // Estatico: quien se suscriba debe desuscribirse en OnDisable.
    public static event Action<Apofis, bool> OnOscuridadCambiada;

    [Header("Apofis")]
    [Tooltip("Antorchas de la arena. Si esta vacio se usan todas las de la escena.")]
    public Antorcha[] antorchas;
    [Tooltip("Indice de la fase en que apaga las antorchas (1 = fase 2).")]
    public int faseOscura = 1;
    [Tooltip("Antorchas encendidas que hacen falta para aturdirlo.")]
    public int antorchasParaAturdir = 2;
    [Tooltip("Segundos que lo aturde la luz (GDD: 2 s).")]
    public float aturdimientoPorLuz = 2f;
    [Tooltip("Ojos rojos de prueba (capsula): es lo unico que se ve de Apofis a oscuras.")]
    public GameObject ojos;
    [Tooltip("Ojos del modelo de Blender (Eye_L, Eye_R): tampoco se ocultan a oscuras.")]
    public Renderer[] ojosModelo;
    [Tooltip("Bola de veneno del ataque en arco (Prefabs/Proyectil_Veneno). Vacio = esfera de prueba.")]
    public ProyectilJefe proyectilVeneno;
    [Tooltip("Ola de arena de las ondas por el suelo (Prefabs/Ola_Arena). Vacio = caja de prueba.")]
    public GameObject olaArena;
    [Tooltip("Brasero de bronce de las antorchas (Prefabs/Antorcha_Apofis). Vacio = palo y esfera de prueba.")]
    public GameObject modeloAntorcha;

    // Posiciones por defecto de las antorchas, relativas al jefe (Apofis espera a la derecha de
    // la arena y mira hacia la izquierda). z = 0: en el plano del jugador, para poder dispararles.
    // La primera queda a 5,5 m: el modelo enroscado ocupa unos 4,5 m a cada lado de su centro.
    public static readonly Vector3[] AntorchasPorDefecto =
    {
        new Vector3(-5.5f, 1f, 0f), new Vector3(-9f, 3.5f, 0f), new Vector3(-12.5f, 3.5f, 0f), new Vector3(-16f, 1f, 0f)
    };

    public bool Oscuro { get; private set; }
    public bool AturdidoPorLuz { get; private set; }

    public int AntorchasEncendidas
    {
        get
        {
            int n = 0;
            if (antorchas != null)
                foreach (Antorcha a in antorchas)
                    if (a != null && a.Encendida) n++;
            return n;
        }
    }

    Transform contenedorAntorchas;          // el del prefab, soltado al empezar
    readonly List<Renderer> cuerpoVisible = new List<Renderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void LimpiarEventosApofis()
    {
        OnOscuridadCambiada = null;
    }

    protected override void Awake()
    {
        if (fases == null || fases.Length == 0) Configurar();
        base.Awake();

        // Las antorchas son parte de la arena: no deben moverse con las ondas de Apofis.
        contenedorAntorchas = transform.Find("Antorchas");
        if (contenedorAntorchas != null) contenedorAntorchas.SetParent(null, true);

        if (antorchas == null || antorchas.Length == 0)
            antorchas = FindObjectsByType<Antorcha>(FindObjectsSortMode.None);

        // Lo que se oculta a oscuras: todo menos los ojos.
        cuerpoVisible.Clear();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            if (!EsOjo(r)) cuerpoVisible.Add(r);
    }

    public bool EsOjo(Renderer r)
    {
        if (ojos != null && r.transform.IsChildOf(ojos.transform)) return true;
        return ojosModelo != null && System.Array.IndexOf(ojosModelo, r) >= 0;
    }

    void OnDestroy()
    {
        // Las antorchas del prefab se van con el jefe (al cambiar de escena o en las pruebas).
        if (contenedorAntorchas != null && contenedorAntorchas.parent != transform)
            Destroy(contenedorAntorchas.gameObject);
    }

    void Update()
    {
        bool debeOscurecer = FaseActual >= faseOscura
                             && Estado != EstadoJefe.Inactivo && Estado != EstadoJefe.Derrotado;
        if (debeOscurecer != Oscuro)
        {
            AturdidoPorLuz = false;
            PonerOscuridad(debeOscurecer);
        }
        if (!Oscuro) return;

        if (AturdidoPorLuz)
        {
            // Paso el aturdimiento: vuelve a apagarlas y a esconderse.
            if (Estado != EstadoJefe.Aturdido)
            {
                AturdidoPorLuz = false;
                ApagarAntorchas();
                MostrarCuerpo(false);
            }
            return;
        }

        int necesarias = antorchas != null ? Mathf.Min(antorchasParaAturdir, antorchas.Length) : 0;
        if (necesarias > 0 && AntorchasEncendidas >= necesarias)
        {
            // Stun no hace nada si esta cambiando de fase o recien aturdido: se reintenta en el
            // siguiente frame mientras las antorchas sigan encendidas.
            Stun(aturdimientoPorLuz);
            if (Estado == EstadoJefe.Aturdido)
            {
                AturdidoPorLuz = true;
                MostrarCuerpo(true);      // la luz lo deja a la vista
                Debug.Log("[Apofis] La luz de las antorchas lo aturde " + aturdimientoPorLuz + " s.");
            }
        }
    }

    void PonerOscuridad(bool oscuro)
    {
        Oscuro = oscuro;
        if (oscuro) ApagarAntorchas();
        else EncenderAntorchas();
        MostrarCuerpo(!oscuro);
        Debug.Log("[Apofis] " + (oscuro ? "Apaga las antorchas: solo se ven sus ojos." : "Las antorchas vuelven a arder."));
        OnOscuridadCambiada?.Invoke(this, oscuro);
    }

    void ApagarAntorchas()
    {
        if (antorchas == null) return;
        ReproducirSonido(SonidoPropio("antorchas_apagar"));
        foreach (Antorcha a in antorchas) if (a != null) a.Apagar();
    }

    void EncenderAntorchas()
    {
        if (antorchas == null) return;
        foreach (Antorcha a in antorchas) if (a != null) a.Encender();
    }

    void MostrarCuerpo(bool visible)
    {
        foreach (Renderer r in cuerpoVisible) if (r != null) r.enabled = visible;
    }

    public bool CuerpoVisible => cuerpoVisible.Count == 0 || cuerpoVisible[0] == null || cuerpoVisible[0].enabled;

    // ---------------------------------------------------------------- configuracion

    // Crea los ataques, las fases, las antorchas y los ojos. Reemplaza lo que hubiera.
    public void Configurar()
    {
        nombreJefe = "Apofis";
        vidaMaxima = 42f;
        pausaAlActivarse = 1.5f;
        tiempoCambioDeFase = 2f;
        inmunidadTrasAturdir = 1f;
        colorExpuesto = new Color(1f, 0.75f, 0.3f);
        colorAturdido = new Color(1f, 0.95f, 0.6f);     // deslumbrado

        foreach (AtaqueBase viejo in GetComponents<AtaqueBase>()) Borrar(viejo);
        CrearAntorchas();
        CrearOjos();

        // Ondas por el suelo: azota el enroscado contra el suelo y levanta una ola de arena que corre
        // a ras de suelo hacia el jugador (se salta). Dos azotes seguidos. Apofis no se mueve.
        var ondas = gameObject.AddComponent<AtaqueBarrido>();
        ondas.nombre = "Ondas por el suelo";
        ondas.tiempoAnuncio = 1f;                    // se echa atras y levanta el cuerpo
        ondas.colorAnuncio = new Color(1f, 0.3f, 0.2f);
        ondas.ventanaCastigo = 1.2f;
        ondas.alcance = 20f;
        ondas.velocidad = 12f;
        ondas.alto = 1.5f;                           // baja: se esquiva saltando
        ondas.grosor = 1.5f;
        ondas.prefabOla = olaArena;
        ondas.colorBarrido = new Color(0.95f, 0.75f, 0.4f, 0.5f);
        ondas.repeticiones = 1;                      // segundo azote
        ondas.retrasoRepeticion = 0.6f;
        ondas.colorRepeticion = ondas.colorAnuncio;

        // Mordida: se lanza desde el enroscado, se desliza un poco por el suelo y muerde; luego
        // vuelve reptando. Como una serpiente real: nunca se despega del suelo.
        var mordida = gameObject.AddComponent<AtaqueMordida>();
        mordida.nombre = "Mordida";
        mordida.tiempoAnuncio = 0.8f;                // se echa atras en S y cascabelea
        mordida.colorAnuncio = new Color(1f, 0.15f, 0.1f);
        mordida.ventanaCastigo = 1.5f;               // queda con la cabeza en el suelo
        mordida.alcance = 7.5f;                      // hasta donde llega la cabeza en el clip (medido en Blender)
        mordida.avance = 3f;
        mordida.tiempoLanzarse = 0.3f;
        mordida.tiempoMordida = 0.4f;
        mordida.velocidadRegreso = 2.5f;
        mordida.alto = 2.5f;

        var veneno = gameObject.AddComponent<AtaqueProyectil>();
        veneno.nombre = "Veneno en arco";
        veneno.tiempoAnuncio = 0.8f;
        veneno.colorAnuncio = new Color(0.5f, 1f, 0.3f);
        veneno.ventanaCastigo = 1.5f;
        veneno.gravedad = 15f;
        veneno.anguloLanzamiento = 50f;
        veneno.velocidad = 10f;
        veneno.tamano = 0.6f;
        veneno.colorPrueba = new Color(0.3f, 0.9f, 0.2f);
        veneno.proyectilesPorRafaga = 3;
        veneno.anguloAbanico = 20f;
        veneno.rafagas = 2;
        veneno.tiempoEntreRafagas = 0.5f;
        veneno.apuntarAlJugador = true;
        veneno.prefab = proyectilVeneno;

        var arena = gameObject.AddComponent<AtaqueArea>();
        arena.nombre = "Arena del techo";
        arena.tiempoAnuncio = 0.6f;
        arena.colorAnuncio = new Color(0.95f, 0.8f, 0.5f);
        arena.ventanaCastigo = 0.5f;
        arena.donde = AtaqueArea.Donde.SobreElJugador;
        arena.radio = 1.8f;
        arena.cantidad = 3;
        arena.separacion = 4.5f;
        arena.tiempoAviso = 1.2f;
        arena.duracionActiva = 0.5f;
        arena.colorAviso = new Color(0.95f, 0.8f, 0.45f, 0.35f);

        fases = new[]
        {
            new FaseJefe { nombre = "Fase 1: ondas, mordida y veneno", empiezaConVida = 1f,
                           ataques = new AtaqueBase[] { ondas, mordida, veneno }, pausaEntreAtaques = 1.7f },
            new FaseJefe { nombre = "Fase 2: oscuridad y arena", empiezaConVida = 0.5f,
                           ataques = new AtaqueBase[] { arena, mordida, veneno, ondas }, pausaEntreAtaques = 1.3f },
        };
    }

    void CrearAntorchas()
    {
        Transform viejo = transform.Find("Antorchas");
        if (viejo != null) Borrar(viejo.gameObject);

        var contenedor = new GameObject("Antorchas").transform;
        contenedor.position = transform.position;
        contenedor.SetParent(transform, true);        // conserva escala 1 en el mundo

        float suelo = BaseDelCollider();
        antorchas = new Antorcha[AntorchasPorDefecto.Length];
        for (int i = 0; i < antorchas.Length; i++)
        {
            Vector3 p = transform.position + AntorchasPorDefecto[i];
            antorchas[i] = CrearAntorcha("AntorchaApofis_" + (i + 1), p, contenedor, modeloAntorcha, p.y - suelo);
        }
    }

    // Altura del suelo bajo Apofis: la base de su collider (Apofis se apoya en el suelo de la arena).
    // Calculada a mano: Collider.bounds sale vacio en un objeto recien creado.
    float BaseDelCollider()
    {
        Vector3 ls = transform.lossyScale;
        Collider c = GetComponent<Collider>();
        if (c is CapsuleCollider cap) return transform.position.y + (cap.center.y - cap.height * 0.5f) * ls.y;
        if (c is BoxCollider caja) return transform.position.y + (caja.center.y - caja.size.y * 0.5f) * ls.y;
        return transform.position.y - 1.5f * ls.y;
    }

    static Antorcha CrearAntorcha(string nombre, Vector3 posicion, Transform padre, GameObject modelo, float alturaSobreElSuelo)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one;
        var caja = go.AddComponent<BoxCollider>();     // blanco de los disparos
        caja.isTrigger = true;
        caja.size = new Vector3(1.2f, 1.8f, 1.2f);

        GameObject llama;
        if (modelo != null)
        {
            // Brasero de bronce en un pie de papiro que llega al suelo. El modelo va un poco por detras
            // del plano del jugador (asi no lo atraviesa); el blanco sigue en z = 0.
            GameObject m = Instantiate(modelo, go.transform);
            m.name = "Brasero";
            m.transform.localPosition = Vector3.zero;
            PieAntorcha pie = m.GetComponent<PieAntorcha>();
            if (pie != null) pie.Ajustar(alturaSobreElSuelo);
            Transform t = m.transform.Find("Llama");
            llama = t != null ? t.gameObject : m;
        }
        else
        {
            GameObject palo = PiezaPrueba.Crear(PrimitiveType.Cylinder, "Palo", go.transform, new Vector3(0f, -0.4f, 0f),
                                    new Vector3(0.15f, 0.5f, 0.15f));
            PiezaPrueba.Colorear(palo, new Color(0.35f, 0.22f, 0.1f), false);
            llama = PiezaPrueba.Crear(PrimitiveType.Sphere, "Llama", go.transform, new Vector3(0f, 0.35f, 0f),
                                     Vector3.one * 0.45f);
            PiezaPrueba.Colorear(llama, new Color(1f, 0.55f, 0.1f), true);
        }

        var luzGo = new GameObject("Luz");
        luzGo.transform.SetParent(go.transform, false);
        luzGo.transform.localPosition = new Vector3(0f, 0.4f, -0.5f);
        Light luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 9f;
        luz.intensity = 3f;
        luz.color = new Color(1f, 0.6f, 0.25f);

        // Despues de crear los hijos: en Play, AddComponent llama a Awake al momento.
        Antorcha a = go.AddComponent<Antorcha>();
        a.luz = luz;
        a.llama = llama;
        return a;
    }

    void CrearOjos()
    {
        if (ojos != null) Borrar(ojos);
        Transform viejo = transform.Find("Ojos");
        if (viejo != null) Borrar(viejo.gameObject);

        // Arriba y al frente (hacia la camara, z negativo) de la capsula de prueba.
        // Medida a mano: Collider.bounds sale vacio en un objeto recien creado.
        Vector3 extremos = Vector3.one * 1.5f;
        Vector3 ls = transform.lossyScale;
        if (GetComponent<Collider>() is CapsuleCollider cap)
            extremos = new Vector3(cap.radius * ls.x, cap.height * 0.5f * ls.y, cap.radius * ls.z);
        else if (GetComponent<Collider>() is BoxCollider caja)
            extremos = Vector3.Scale(caja.size * 0.5f, ls);
        Vector3 centro = transform.position + new Vector3(-extremos.x * 0.35f, extremos.y * 0.65f, -extremos.z * 0.9f);

        var raiz = new GameObject("Ojos").transform;
        raiz.position = centro;
        raiz.SetParent(transform, true);
        for (int i = 0; i < 2; i++)
        {
            GameObject ojo = PiezaPrueba.Crear(PrimitiveType.Sphere, "Ojo_" + (i == 0 ? "I" : "D"), raiz,
                                   Vector3.zero, Vector3.one * 0.35f);
            ojo.transform.position = centro + new Vector3(i == 0 ? -0.35f : 0.35f, 0f, 0f);
            PiezaPrueba.Colorear(ojo, new Color(1f, 0.05f, 0.05f), true);
        }
        ojos = raiz.gameObject;
    }

    static void Borrar(UnityEngine.Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
