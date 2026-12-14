using System.Collections.Generic;
using UnityEngine;

// Zona de tiempo de Cronos (GDD 8.3, fase 2): dentro de ella UNIT-404 se mueve lento.
// Es una esfera Trigger que frena el Rigidbody del jugador en cada paso de fisica
// (no toca el PlayerController: solo reduce la velocidad que ya lleva). Desaparece sola.
[RequireComponent(typeof(SphereCollider))]
public class ZonaLenta : MonoBehaviour
{
    [Tooltip("Frenado extra por segundo dentro de la zona. 4 = la velocidad cae a la mitad en ~0.25 s.")]
    public float frenado = 4f;
    public float duracion = 6f;

    // Quien la creo (para borrarlas si el jefe se reinicia o muere).
    public Transform Dueno { get; private set; }

    static readonly List<ZonaLenta> activas = new List<ZonaLenta>();
    public static IReadOnlyList<ZonaLenta> Activas => activas;

    public static ZonaLenta Crear(Vector3 centro, float radio, float frenado, float duracion, Color color, Transform dueno)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Zona lenta";
        go.transform.position = centro;
        go.transform.localScale = Vector3.one * radio * 2f;
        go.GetComponent<Renderer>().material = MaterialPrueba.Transparente(color);
        go.GetComponent<SphereCollider>().isTrigger = true;
        int capa = LayerMask.NameToLayer("Ignore Raycast");     // que no la vean los rayos del Pulso ni las cargas
        if (capa >= 0) go.layer = capa;

        // Sin Rigidbody propio, el trigger solo avisa si el otro lo tiene (el jugador si).
        var z = go.AddComponent<ZonaLenta>();
        z.frenado = frenado;
        z.duracion = duracion;
        z.Dueno = dueno;
        Disenos.ZonaTiempo(go, radio);
        Destroy(go, duracion);
        return z;
    }

    void OnEnable()  { activas.Add(this); }
    void OnDisable() { activas.Remove(this); }

    public static void BorrarDe(Transform dueno)
    {
        for (int i = activas.Count - 1; i >= 0; i--)
            if (activas[i] != null && activas[i].Dueno == dueno) Destroy(activas[i].gameObject);
    }

    void OnTriggerStay(Collider otro)
    {
        if (!DanoJugador.EsJugador(otro)) return;
        Rigidbody rb = otro.attachedRigidbody;
        if (rb == null || rb.isKinematic) return;
        rb.linearVelocity = Frenar(rb.linearVelocity, Time.fixedDeltaTime);
    }

    public Vector3 Frenar(Vector3 velocidad, float dt)
    {
        return velocidad / (1f + frenado * dt);
    }
}
