using UnityEngine;

// Trigger en la entrada de la arena: cuando el jugador lo cruza, el jefe empieza a pelear.
// Si el jugador muere, el jefe se reinicia y se vuelve a activar al cruzar otra vez.
[RequireComponent(typeof(Collider))]
public class PuertaArena : MonoBehaviour
{
    public JefeBase jefe;
    [Tooltip("Muestra una franja amarilla donde esta la puerta (para pruebas).")]
    public bool mostrarFranja = true;
    public Color colorFranja = new Color(1f, 0.85f, 0.2f, 0.25f);

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Awake()
    {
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
}
