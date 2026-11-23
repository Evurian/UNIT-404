using UnityEngine;

// Proyectil de un jefe o enemigo. Avanza en linea recta, golpea al jugador
// (le quita una vida) y desaparece al chocar con el escenario.
// Usa un collider en modo Trigger y un Rigidbody cinematico.
[RequireComponent(typeof(Rigidbody))]
public class ProyectilJefe : MonoBehaviour
{
    public float velocidad = 10f;
    public float tiempoDeVida = 6f;

    Rigidbody rb;
    Vector3 direccion = Vector3.forward;
    Transform dueno;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        Collider c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    public void Lanzar(Vector3 dir, float vel, Transform quienDispara)
    {
        direccion = dir.normalized;
        velocidad = vel;
        dueno = quienDispara;
        transform.rotation = Quaternion.LookRotation(direccion);
        Destroy(gameObject, tiempoDeVida);
    }

    void FixedUpdate()
    {
        rb.MovePosition(rb.position + direccion * velocidad * Time.fixedDeltaTime);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (DanoJugador.EsJugador(otro))
        {
            DanoJugador.Golpear(otro);
            Destroy(gameObject);
            return;
        }

        if (otro.isTrigger) return;                                          // zonas, otros proyectiles
        if (dueno != null && otro.transform.IsChildOf(dueno)) return;        // el propio jefe
        if (otro.GetComponentInParent<ProyectilJefe>() != null) return;

        Destroy(gameObject);   // choco con el escenario
    }
}
