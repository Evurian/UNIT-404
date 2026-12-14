using UnityEngine;

// Zona de la arena: cuando el jugador entra, el jefe empieza a pelear.
// Si el jugador muere o se queda sin combustible, el jefe se reinicia (vida llena, fase 1) y vuelve
// a activarse en cuanto el jugador este otra vez dentro. No basta con OnTriggerEnter: el jugador
// puede reaparecer ya dentro de la zona (en los niveles, el Checkpoint_2 esta en x=124, pasada la
// puerta) y entonces nunca la "cruza"; por eso tambien se mira cada cuadro si esta dentro.
// Al entrar, el punto de control de la arena queda como punto de reaparicion: el Checkpoint_2 es un
// trigger de 1 x 4 m y, si el jugador entra volando por encima, no lo toca y al morir volvia al
// inicio del nivel (GDD 5.6 / RespawnLogic: mientras el jefe viva se reaparece en la arena).
// Encierro: mientras el jefe pelea, dos paredes (entrada y salida de la arena) impiden salir hasta
// derrotarlo. Se cierran solo cuando el jugador ya esta bien dentro, para no empujarlo, y se abren
// si el jefe se reinicia (el jugador murio) o cae derrotado.
[RequireComponent(typeof(Collider))]
public class PuertaArena : MonoBehaviour
{
    public JefeBase jefe;
    [Tooltip("Muestra una franja amarilla donde esta la puerta (para pruebas).")]
    public bool mostrarFranja = true;
    public Color colorFranja = new Color(1f, 0.85f, 0.2f, 0.25f);
    [Tooltip("Punto de control donde se reaparece al morir en la arena. Vacio = el Checkpoint que este dentro de la zona.")]
    public Collider checkpointArena;

    [Header("Encierro")]
    [Tooltip("Mientras el jefe pelea, paredes invisibles impiden salir de la arena hasta derrotarlo.")]
    public bool encerrar = true;
    [Tooltip("Largo de la arena desde el inicio de esta zona (en los niveles: puerta en x 122, final en x 160).")]
    public float largoArena = 38f;
    [Tooltip("Muestra una cortina translucida donde estan las paredes mientras estan cerradas.")]
    public bool mostrarBarrera = true;
    public Color colorBarrera = new Color(1f, 0.8f, 0.35f, 0.18f);

    // Grosor de cada pared; el jugador debe pasar este margen de la entrada para que se cierren.
    public const float GrosorPared = 2f, MargenCierre = 1.5f;
    // Las paredes cubren de sobra el alto y el fondo del nivel (los limites del nivel quedan dentro).
    const float AltoPared = 200f, FondoPared = 200f;

    Collider zona;
    Transform jugador;
    bool reaparicionMarcada;
    GameObject paredes;
    float inicioArena, finArena;

    public bool Cerrada => paredes != null && paredes.activeSelf;
    public float InicioArena => inicioArena;
    public float FinArena => finArena;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Awake()
    {
        zona = GetComponent<Collider>();
        if (!mostrarFranja) return;
        var caja = GetComponent<BoxCollider>();
        if (caja == null) return;

        GameObject franja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        franja.name = "Franja (puerta de la arena)";
        DestroyImmediate(franja.GetComponent<Collider>());   // solo se ve, no choca
        franja.transform.SetParent(transform, false);
        franja.transform.localPosition = caja.center;
        franja.transform.localScale = caja.size;
        franja.GetComponent<Renderer>().material = MaterialPrueba.Transparente(colorFranja);
    }

    void Start()
    {
        if (checkpointArena == null) checkpointArena = BuscarCheckpointArena();
        if (encerrar) CrearParedes();
    }

    void CrearParedes()
    {
        Bounds b = zona.bounds;
        inicioArena = b.min.x;
        finArena = inicioArena + Mathf.Max(largoArena, b.size.x);

        paredes = new GameObject("ParedesArena");
        paredes.transform.SetParent(transform, true);
        Pared("ParedArena_Entrada", inicioArena - GrosorPared * 0.5f, b);
        Pared("ParedArena_Salida", finArena + GrosorPared * 0.5f, b);
        paredes.SetActive(false);
    }

    void Pared(string nombre, float x, Bounds b)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(paredes.transform, true);
        go.transform.SetPositionAndRotation(new Vector3(x, b.center.y, b.center.z), Quaternion.identity);
        go.transform.localScale = Vector3.one;
        int capa = LayerMask.NameToLayer("Entorno");   // como los limites del nivel: choca, no hace dano
        if (capa >= 0) go.layer = capa;
        go.AddComponent<BoxCollider>().size = new Vector3(GrosorPared, AltoPared, FondoPared);

        if (!mostrarBarrera) return;
        // Caja delgada en la cara interior, del tamano de la franja de juego: en 2.5D se ve como una
        // columna translucida y en 3D como un muro.
        GameObject cortina = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cortina.name = "Barrera";
        DestroyImmediate(cortina.GetComponent<Collider>());
        cortina.transform.SetParent(go.transform, false);
        const float grosorCortina = 0.6f;
        float cara = (GrosorPared - grosorCortina) * 0.5f * (x < b.center.x ? 1f : -1f);
        cortina.transform.localPosition = new Vector3(cara, 0f, 0f);
        cortina.transform.localScale = new Vector3(grosorCortina, b.size.y, Mathf.Max(b.size.z, 2f));
        var r = cortina.GetComponent<Renderer>();
        r.material = MaterialPrueba.Transparente(new Color(colorBarrera.r, colorBarrera.g, colorBarrera.b, colorBarrera.a * 0.6f));
        Disenos.Sellos(go.transform, cortina.transform.localPosition, cortina.transform.localScale, colorBarrera);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!DanoJugador.EsJugador(otro)) return;
        MarcarReaparicion();
        if (jefe != null) jefe.Activar();
    }

    // El jugador ya esta dentro y el jefe espera (recien reiniciado): que vuelva a pelear.
    void Update()
    {
        if (jugador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag(Tags.Player);
            if (go == null) return;
            jugador = go.transform;
        }
        if (JugadorDentro(jugador.position))
        {
            MarcarReaparicion();
            if (jefe != null && jefe.Estado == EstadoJefe.Inactivo) jefe.Activar();
        }
        ActualizarParedes();
    }

    // Cerradas mientras el jefe pelea y el jugador esta dentro; abiertas si el jefe espera o cae.
    void ActualizarParedes()
    {
        if (paredes == null) return;
        bool pelea = jefe != null && jefe.Estado != EstadoJefe.Inactivo && jefe.Estado != EstadoJefe.Derrotado;
        bool cerrar = pelea && (paredes.activeSelf || DentroDeLaArena(jugador.position));
        if (paredes.activeSelf != cerrar) paredes.SetActive(cerrar);
    }

    // Bien dentro, lejos de las dos paredes (al cerrarse no lo empujan).
    public bool DentroDeLaArena(Vector3 posicion)
    {
        return posicion.x > inicioArena + MargenCierre && posicion.x < finArena - MargenCierre;
    }

    // Deja el punto de control de la arena como punto de reaparicion (una vez basta: PlayerRespawn
    // nunca retrocede a un punto de control anterior).
    void MarcarReaparicion()
    {
        if (reaparicionMarcada) return;
        if (checkpointArena == null) checkpointArena = BuscarCheckpointArena();
        if (checkpointArena == null) return;
        if (jugador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag(Tags.Player);
            if (go == null) return;
            jugador = go.transform;
        }
        var respawn = jugador.GetComponent<PlayerRespawn>();
        reaparicionMarcada = true;
        if (respawn == null) return;
        respawn.EnterCheckpoint(checkpointArena);
        respawn.ExitCheckpoint(checkpointArena);   // sin quedar "cerca": E no debe abrir la terminal desde lejos
    }

    // El Checkpoint (tag) mas cercano a la puerta cuyo centro cae dentro de la zona de la arena.
    public Collider BuscarCheckpointArena()
    {
        if (zona == null) zona = GetComponent<Collider>();
        Bounds b = zona.bounds;
        Collider mejor = null;
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Tags.Checkpoint))
        {
            var c = go.GetComponent<Collider>();
            if (c == null) continue;
            float x = c.bounds.center.x;
            if (x < b.min.x || x > b.max.x) continue;
            if (mejor == null || x < mejor.bounds.center.x) mejor = c;
        }
        return mejor;
    }

    public bool JugadorDentro(Vector3 posicion)
    {
        if (zona == null) zona = GetComponent<Collider>();
        return zona.enabled && zona.bounds.Contains(posicion);
    }
}
