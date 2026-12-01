using UnityEngine;

// Jefe 3: Cronos, el titan del tiempo (GDD 8.3). Nivel 3, Grecia, 3D.
//   Fase 1: barre con la hoz (un destello lo anuncia) y arroja columnas.
//   Fase 2 (desde la mitad de la vida): altera el tiempo. Crea zonas donde UNIT-404 se mueve
//           lento y repite sus ataques con retraso (eco: el mismo golpe otra vez, sin anuncio).
//   Castigo: tras cada barrido la hoz queda clavada 2 s y el reloj de arena del pecho queda
//            expuesto. Solo recibe dano con el reloj expuesto (ventana de castigo).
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

    public bool RelojExpuesto { get; private set; }

    MaterialPropertyBlock bloque;
    EstadoJefe estadoAnterior;

    protected override void Awake()
    {
        if (fases == null || fases.Length == 0) Configurar();
        base.Awake();
        estadoAnterior = Estado;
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

    void PintarReloj(bool expuesto)
    {
        RelojExpuesto = expuesto;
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
        vidaMaxima = 80f;
        pausaAlActivarse = 1.5f;
        tiempoCambioDeFase = 2f;
        soloRecibeDanoEnCastigo = true;              // solo con el reloj expuesto
        colorExpuesto = new Color(1f, 0.85f, 0.4f);

        foreach (AtaqueBase viejo in GetComponents<AtaqueBase>()) Borrar(viejo);
        CrearReloj();

        AtaqueBarrido barrido = Barrido("Barrido de hoz", 0);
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

        AtaqueBarrido barridoEco = Barrido("Barrido de hoz con eco", 1);
        AtaqueProyectil columnasEco = Columnas("Columnas con eco", 1);

        fases = new[]
        {
            new FaseJefe { nombre = "Fase 1: hoz y columnas", empiezaConVida = 1f,
                           ataques = new AtaqueBase[] { barrido, columnas }, pausaEntreAtaques = 1.2f },
            new FaseJefe { nombre = "Fase 2: el tiempo alterado", empiezaConVida = 0.5f,
                           ataques = new AtaqueBase[] { zonas, barridoEco, columnasEco }, pausaEntreAtaques = 1f },
        };
    }

    AtaqueBarrido Barrido(string nombre, int repeticiones)
    {
        var b = gameObject.AddComponent<AtaqueBarrido>();
        b.nombre = nombre;
        b.tiempoAnuncio = 1f;                         // destello de la hoz
        b.colorAnuncio = new Color(1f, 1f, 0.85f);
        b.ventanaCastigo = 2f;                        // la hoz queda clavada 2 s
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
        c.formaPrueba = PrimitiveType.Cylinder;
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
