using UnityEngine;

// Trigger en la entrada de la arena: cuando el jugador lo cruza, el jefe empieza a pelear.
// Si el jugador muere, el jefe se reinicia y se vuelve a activar al cruzar otra vez.
[RequireComponent(typeof(Collider))]
public class PuertaArena : MonoBehaviour
{
    public JefeBase jefe;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (jefe != null && DanoJugador.EsJugador(otro)) jefe.Activar();
    }
}
