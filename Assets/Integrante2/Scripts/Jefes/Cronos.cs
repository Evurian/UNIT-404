using UnityEngine;

// Jefe 3: Cronos, el titan del tiempo (GDD 8.3). Nivel 3, Grecia, 3D.
//   Fase 1: coz de arena y columnas. Cronos es un caballo titanico (modelo de Blender, sin hoz): el
//           barrido de hoz del GDD es una "coz de arena": se encabrita (anuncio) y al caer con los
//           cascos delanteros suelta una media luna de arena por el suelo que hay que saltar. Las
//           columnas las lanza con tres pisotones.
//   Fase 2 (desde la mitad de la vida): altera el tiempo. Crea zonas donde UNIT-404 se mueve
//           lento y repite sus ataques con retraso (eco: el mismo golpe otra vez, sin anuncio).
//   Castigo: tras cada coz se queda jadeando 2 s, cabizbajo, con el reloj de arena del pecho
//            expuesto. Dano (2026-12-03): recibe dano en todo momento (salvo en el cambio de fase) y el
//            doble con el reloj expuesto. Antes solo con el reloj expuesto: en el nivel 3D camina hacia el
//            jugador entre ataques y casi ningun disparo contaba.
//   Nivel 3 (Grecia) es 3D: entre ataques camina hacia el jugador por la arena (PersecucionJefe).
//   Recompensa: chip Ralenti cronal (la entrega el Integrante 1 al escuchar OnBossDefeated).
//
// Si "fases" esta vacio al empezar, se configura sola con los valores del GDD.
public class Cronos : JefeBase
{
    [Header("Cronos")]
    [Tooltip("Reloj de arena del pecho: brilla cuando se le puede danar.")]
    public Renderer reloj;
    public Color relojCubierto = new Color(0.35f, 0.28f, 0.12f);
    public Color relojExpuesto = new Color(1f, 0.85f, 0.3f);
    [Tooltip("Ola de la coz (Prefabs/Ola_Arena, la misma de Apofis). Vacio = caja de prueba.")]
    public GameObject olaArena;
    [Tooltip("Columna de marmol rota (Prefabs/Proyectil_Columna). Vacio = cilindro de prueba.")]
    public ProyectilJefe columna;

    public bool RelojExpuesto { get; private set; }

    MaterialPropertyBlock bloque;
    EstadoJefe estadoAnterior;
    SonidoBucle tictac;

    protected override void Awake()
    {
        if (fases == null || fases.Length == 0) Configurar();
        base.Awake();
        estadoAnterior = Estado;
        // Tic-tac del reloj de arena mientras esta expuesto (con dano doble).
        AudioClip tic = SonidoPropio("reloj");
        if (tic != null) tictac = SonidoBucle.Crear(transform, tic, 0.7f, 0.15f);
        PintarReloj(false);
    }

    void Update()
    {
        if (Expuesto != RelojExpuesto) PintarReloj(Expuesto);

        // Al reiniciarse o morir, las zonas de tiempo que siguen en el aire desaparecen.
        if (Estado != estadoAnterior)
        {
            if (Estado == EstadoJefe.Inactivo || Estado == EstadoJefe.Derrotado)
                ZonaLenta.BorrarDe(transform);
            estadoAnterior = Estado;
        }
    }

    void OnDestroy()
    {
        ZonaLenta.BorrarDe(transform);
    }

    public SonidoBucle TicTac => tictac;

    void PintarReloj(bool expuesto)
    {
        RelojExpuesto = expuesto;
        if (tictac != null) tictac.Sonar(expuesto);
        if (reloj == null) return;
        if (bloque == null) bloque = new MaterialPropertyBlock();
        Color c = expuesto ? relojExpuesto : relojCubierto;
        reloj.GetPropertyBlock(bloque);
        bloque.SetColor("_BaseColor", c);      // URP
        bloque.SetColor("_Color", c);          // Built-in / Sprites
        reloj.SetPropertyBlock(bloque);
    }

    // ---------------------------------------------------------------- configuracion

    // Crea los ataques, las fases y el reloj. Reemplaza lo que hubiera.
    public void Configurar()
    {
        nombreJefe = "Cronos";
        vidaMaxima = 64f;
        pausaAlActivarse = 1.5f;
        tiempoCambioDeFase = 2f;
        soloRecibeDanoEnCastigo = false;             // dano siempre...
        danoExpuesto = 2f;                           // ...y el doble con el reloj expuesto
        colorExpuesto = new Color(1f, 0.85f, 0.4f);

        foreach (AtaqueBase viejo in GetComponents<AtaqueBase>()) Borrar(viejo);
        CrearReloj();

        // Nivel 3 (Grecia) es 3D: entre ataques camina hacia el jugador por la arena de las ruinas
        // (suelo x 120-160, 8 m de ancho, con el jefe en x 150 y braseros en x 127 y 156 a los lados).
        var persecucion = GetComponent<PersecucionJefe>();
        if (persecucion == null) persecucion = gameObject.AddComponent<PersecucionJefe>();
        persecucion.velocidad = VelocidadCaminar;     // la del ciclo Caminar: los cascos no patinan
        persecucion.distanciaDeGolpe = 10f;
        persecucion.limitesX = new Vector2(-21f, 4f);      // x 129-154: sin pisar los braseros
        persecucion.limitesZ = new Vector2(-1.5f, 1.5f);

        AtaqueBarrido barrido = Barrido("Coz de arena", 0);
        AtaqueProyectil columnas = Columnas("Columnas", 0);

        var zonas = gameObject.AddComponent<AtaqueZonaLenta>();
        zonas.nombre = "Zonas de tiempo";
        zonas.tiempoAnuncio = 0.8f;
        zonas.colorAnuncio = new Color(0.6f, 0.4f, 1f);
        zonas.ventanaCastigo = 0.5f;
        zonas.cantidad = 3;
        zonas.radio = 3.5f;
        zonas.separacion = 7f;
        zonas.duracion = 6f;
        zonas.frenado = 4f;

        AtaqueBarrido barridoEco = Barrido("Coz de arena con eco", 1);
        AtaqueProyectil columnasEco = Columnas("Columnas con eco", 1);

        fases = new[]
        {
            new FaseJefe { nombre = "Fase 1: coz y columnas", empiezaConVida = 1f,
                           ataques = new AtaqueBase[] { barrido, columnas }, pausaEntreAtaques = 1.7f },
            new FaseJefe { nombre = "Fase 2: el tiempo alterado", empiezaConVida = 0.5f,
                           ataques = new AtaqueBase[] { zonas, barridoEco, columnasEco }, pausaEntreAtaques = 1.4f },
        };
    }

    // Velocidad del ciclo Caminar del modelo (Cronus/unity/scripts/cronus_unity_acciones.py: 2 x 0,9 m por
    // 0,6 x 32 cuadros = 2,25 m/s en Blender) por su escala en el prefab (7 m / 6,35 m = 1,10).
    public const float VelocidadCaminar = 2.48f;

    // Coz de arena: se encabrita 1 s (anuncio), cae y la media luna de arena recorre el suelo.
    AtaqueBarrido Barrido(string nombre, int repeticiones)
    {
        var b = gameObject.AddComponent<AtaqueBarrido>();
        b.nombre = nombre;
        b.tiempoAnuncio = 1f;                         // se encabrita
        b.colorAnuncio = new Color(1f, 1f, 0.85f);
        b.ventanaCastigo = 2f;                        // jadea 2 s con el reloj a la vista
        b.prefabOla = olaArena;
        b.alcance = 30f;
        b.velocidad = 18f;
        b.alto = 2.5f;
        b.fondo = 12f;                                // en 3D la hoz barre ancho
        b.colorBarrido = new Color(0.85f, 0.85f, 0.95f, 0.45f);
        b.repeticiones = repeticiones;
        b.retrasoRepeticion = 1.2f;
        return b;
    }

    AtaqueProyectil Columnas(string nombre, int repeticiones)
    {
        var c = gameObject.AddComponent<AtaqueProyectil>();
        c.nombre = nombre;
        c.tiempoAnuncio = 0.9f;
        c.colorAnuncio = new Color(1f, 0.6f, 0.3f);
        c.ventanaCastigo = 0.6f;
        c.prefab = columna;                                  // tambor de columna roto (CrearColumnas)
        c.formaPrueba = PrimitiveType.Cylinder;              // sin prefab: cilindro de prueba
        c.tamano = 1.4f;
        c.colorPrueba = new Color(0.85f, 0.82f, 0.75f);   // marmol
        c.gravedad = 12f;
        c.anguloLanzamiento = 40f;
        c.velocidad = 12f;
        c.proyectilesPorRafaga = 1;
        c.rafagas = 3;
        c.tiempoEntreRafagas = 0.6f;
        c.apuntarAlJugador = true;
        c.repeticiones = repeticiones;
        c.retrasoRepeticion = 1.2f;
        return c;
    }

    void CrearReloj()
    {
        Transform viejo = transform.Find("Reloj");
        if (viejo != null) Borrar(viejo.gameObject);

        // En el pecho: delante (z negativo) y a dos tercios de la altura de la capsula de prueba.
        Vector3 extremos = Vector3.one * 1.5f;
        Vector3 ls = transform.lossyScale;
        if (GetComponent<Collider>() is CapsuleCollider cap)
            extremos = new Vector3(cap.radius * ls.x, cap.height * 0.5f * ls.y, cap.radius * ls.z);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Reloj";
        Collider col = go.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
        go.transform.position = transform.position + new Vector3(0f, extremos.y * 0.3f, -extremos.z * 0.95f);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);     // metros del mundo
        go.transform.SetParent(transform, true);

        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");
        reloj = go.GetComponent<Renderer>();
        reloj.sharedMaterial = new Material(s) { color = Color.white };   // el color va por MaterialPropertyBlock
    }

    static void Borrar(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
