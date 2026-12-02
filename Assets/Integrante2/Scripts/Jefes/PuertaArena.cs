using UnityEngine;

// Zona de la arena: cuando el jugador entra, el jefe empieza a pelear.
// Si el jugador muere o se queda sin combustible, el jefe se reinicia (vida llena, fase 1) y vuelve
// a activarse en cuanto el jugador este otra vez dentro. No basta con OnTriggerEnter: el jugador
// puede reaparecer ya dentro de la zona (en los niveles, el Checkpoint_2 esta en x=124, pasada la
// puerta) y entonces nunca la "cruza"; por eso tambien se mira cada cuadro si esta dentro.
[RequireComponent(typeof(Collider))]
public class PuertaArena : MonoBehaviour
{
    public JefeBase jefe;
    [Tooltip("Muestra una franja amarilla donde esta la puerta (para pruebas).")]
    public bool mostrarFranja = true;
    public Color colorFranja = new Color(1f, 0.85f, 0.2f, 0.25f);

    Collider zona;
    Transform jugador;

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

    void OnTriggerEnter(Collider otro)
    {
        if (jefe != null && DanoJugador.EsJugador(otro)) jefe.Activar();
    }

    // El jugador ya esta dentro y el jefe espera (recien reiniciado): que vuelva a pelear.
    void Update()
    {
        if (jefe == null || jefe.Estado != EstadoJefe.Inactivo) return;
        if (jugador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag(Tags.Player);
            if (go == null) return;
            jugador = go.transform;
        }
        if (JugadorDentro(jugador.position)) jefe.Activar();
    }

    public bool JugadorDentro(Vector3 posicion)
    {
        if (zona == null) zona = GetComponent<Collider>();
        return zona.enabled && zona.bounds.Contains(posicion);
    }
}
