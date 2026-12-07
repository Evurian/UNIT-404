using UnityEngine;

// Zona de la arena: cuando el jugador entra, el jefe empieza a pelear.
// Si el jugador muere o se queda sin combustible, el jefe se reinicia (vida llena, fase 1) y vuelve
// a activarse en cuanto el jugador este otra vez dentro. No basta con OnTriggerEnter: el jugador
// puede reaparecer ya dentro de la zona (en los niveles, el Checkpoint_2 esta en x=124, pasada la
// puerta) y entonces nunca la "cruza"; por eso tambien se mira cada cuadro si esta dentro.
// Al entrar, el punto de control de la arena queda como punto de reaparicion: el Checkpoint_2 es un
// trigger de 1 x 4 m y, si el jugador entra volando por encima, no lo toca y al morir volvia al
// inicio del nivel (GDD 5.6 / RespawnLogic: mientras el jefe viva se reaparece en la arena).
[RequireComponent(typeof(Collider))]
public class PuertaArena : MonoBehaviour
{
    public JefeBase jefe;
    [Tooltip("Muestra una franja amarilla donde esta la puerta (para pruebas).")]
    public bool mostrarFranja = true;
    public Color colorFranja = new Color(1f, 0.85f, 0.2f, 0.25f);
    [Tooltip("Punto de control donde se reaparece al morir en la arena. Vacio = el Checkpoint que este dentro de la zona.")]
    public Collider checkpointArena;

    Collider zona;
    Transform jugador;
    bool reaparicionMarcada;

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
        if (!JugadorDentro(jugador.position)) return;
        MarcarReaparicion();
        if (jefe != null && jefe.Estado == EstadoJefe.Inactivo) jefe.Activar();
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
