using UnityEngine;

// Proyectil de un jefe o enemigo. Avanza en linea recta, golpea al jugador
// (le quita una vida) y desaparece al chocar con el escenario.
// Usa un collider en modo Trigger y un Rigidbody cinematico.
//
// Contrato comun (IReflectable): el Escudo espejo del jugador lo devuelve.
// Una vez reflejado ya no dana al jugador y dana a enemigos y jefes (IDamageable),
// incluido el jefe que lo disparo.
[RequireComponent(typeof(Rigidbody))]
public class ProyectilJefe : MonoBehaviour, IReflectable
{
    public float velocidad = 10f;
    public float tiempoDeVida = 6f;
    [Tooltip("Dano que hace a enemigos y jefes despues de ser reflejado por el Escudo espejo.")]
    public float danoReflejado = 3f;
    [Tooltip("Caida en m/s2 (0 = recto). Con gravedad hace una parabola (veneno de Apofis). Reflejado vuelve recto.")]
    public float gravedad = 0f;
    [Tooltip("Efecto al chocar (rotura de la columna de Cronos), con la escala del proyectil. Vacio = nada.")]
    public GameObject efectoImpacto;
    [Tooltip("Suena al chocar con el escenario (lo pone el ataque que lo lanza). Vacio = nada.")]
    public AudioClip sonidoImpacto;

    public bool Reflejado { get; private set; }
    public Transform Dueno => dueno;      // quien lo disparo (el jefe)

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

        // Los proyectiles enemigos van en la capa Proyectil (ACUERDOS 5.1).
        int capa = LayerMask.NameToLayer("Proyectil");
        if (capa >= 0) gameObject.layer = capa;
    }

    public void Lanzar(Vector3 dir, float vel, Transform quienDispara)
    {
        direccion = dir.normalized;
        velocidad = vel;
        dueno = quienDispara;
        transform.rotation = Quaternion.LookRotation(direccion);
        Destroy(gameObject, tiempoDeVida);
    }

    public void Reflect(Vector3 nuevaDireccion)
    {
        direccion = nuevaDireccion.sqrMagnitude > 0.0001f ? nuevaDireccion.normalized : -direccion;
        transform.rotation = Quaternion.LookRotation(direccion);
        Reflejado = true;
        // PlayerCollisions golpea al jugador con cualquier trigger de tag Enemigo o Jefe:
        // reflejado ya no debe contar como golpe.
        gameObject.tag = "Untagged";
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime * LocalTime.Scale(rb.position);
        if (gravedad > 0f && !Reflejado && dt > 0f)
        {
            Vector3 v = direccion * velocidad + Vector3.down * gravedad * dt;
            velocidad = v.magnitude;
            if (velocidad > 0.0001f)
            {
                direccion = v / velocidad;
                // MoveRotation y no transform.rotation: tocar el transform anula el MovePosition.
                rb.MoveRotation(Quaternion.LookRotation(direccion));
            }
        }
        rb.MovePosition(rb.position + direccion * velocidad * dt);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (DanoJugador.EsJugador(otro))
        {
            if (Reflejado) return;                       // ya es del jugador
            if (JugadorConEscudo(otro)) return;          // el escudo lo refleja en su FixedUpdate
            DanoJugador.Golpear(otro);
            Impactar();
            return;
        }

        if (otro.GetComponentInParent<ProyectilJefe>() != null) return;

        if (Reflejado)
        {
            IDamageable objetivo = otro.GetComponentInParent<IDamageable>();
            if (objetivo != null)
            {
                objetivo.TakeDamage(danoReflejado);
                Impactar();
                return;
            }
        }

        if (otro.isTrigger) return;                                                    // zonas
        if (!Reflejado && dueno != null && otro.transform.IsChildOf(dueno)) return;    // el propio jefe

        Impactar();   // choco con el escenario
    }

    void Impactar()
    {
        SonidosI2.Reproducir(sonidoImpacto, transform.position);
        if (efectoImpacto != null)
        {
            GameObject e = Instantiate(efectoImpacto, transform.position, Quaternion.identity);
            e.transform.localScale = transform.localScale;
            Destroy(e, 3f);
        }
        Destroy(gameObject);
    }

    static bool JugadorConEscudo(Collider otro)
    {
        ChipAbilities chips = otro.GetComponentInParent<ChipAbilities>();
        return chips != null && chips.IsShielded;
    }
}
