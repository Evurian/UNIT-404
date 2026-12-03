using System.Collections;
using UnityEngine;

// Jefes de los niveles 3D (Chiyou): en la pausa entre ataques camina por el suelo de la arena hacia
// el jugador en vez de esperar quieto. JefeBase la llama en su estado Esperando si el nivel no es
// 2.5D; en 2.5D, o con el componente desactivado, el jefe espera como siempre.
//  - Va al punto del suelo bajo el jugador (si el jugador vuela, no sube: mantiene su altura).
//  - Se para a "distanciaDeGolpe" (horizontal) y no sale de los limites de la arena.
//  - Solo avanza cuando el modelo ya mira al jugador (AnimacionJefe lo voltea, con el clip Giro
//    para las vueltas grandes): no camina de lado ni hacia atras.
//  - La pausa dura al menos "pausaEntreAtaques" de la fase y, si aun no llega, como mucho
//    "tiempoMaximo" mas: luego ataca desde donde este.
//  - Sigue el tiempo local (Ralenti Cronal) y se detiene si el jefe deja de esperar (aturdido, reinicio).
// AnimacionJefe reproduce "Caminar" mientras Caminando es true.
[DisallowMultipleComponent]
public class PersecucionJefe : MonoBehaviour
{
    [Tooltip("Metros por segundo al caminar (el clip Caminar avanza a esta velocidad).")]
    public float velocidad = 4f;
    [Tooltip("Metros por segundo cada segundo al arrancar y frenar.")]
    public float aceleracion = 8f;
    [Tooltip("Distancia horizontal al jugador a la que se detiene para atacar.")]
    public float distanciaDeGolpe = 8f;
    [Tooltip("Grados entre el frente del modelo y el jugador a partir de los que no avanza (primero se voltea).")]
    public float anguloParaCaminar = 40f;
    [Tooltip("Segundos de persecucion de mas sobre la pausa de la fase si no llega al jugador.")]
    public float tiempoMaximo = 4f;

    [Header("Arena (metros desde donde empieza el jefe)")]
    [Tooltip("Limites en X de la arena, relativos a la posicion inicial del jefe.")]
    public Vector2 limitesX = new Vector2(-24f, 6f);
    [Tooltip("Limites en Z de la arena, relativos a la posicion inicial del jefe.")]
    public Vector2 limitesZ = new Vector2(-2f, 2f);

    // Si la corrutina se corta (aturdido, reinicio) el finally puede no llegar: solo cuenta esperando.
    public bool Caminando => caminando && jefe != null && jefe.Estado == EstadoJefe.Esperando;
    public float VelocidadActual => rapidez;

    JefeBase jefe;
    AnimacionJefe anim;
    Vector3 origen;
    float rapidez;
    bool caminando;

    void Awake()
    {
        jefe = GetComponent<JefeBase>();
        anim = GetComponentInChildren<AnimacionJefe>();
        origen = transform.position;
    }

    // Se usa en vez de la pausa entre ataques.
    public IEnumerator Acercarse(JefeBase j, float pausa)
    {
        if (jefe == null) jefe = j;
        float t = 0f;
        rapidez = 0f;
        try
        {
            while (jefe.Estado == EstadoJefe.Esperando && jefe.Objetivo != null)
            {
                yield return new WaitForFixedUpdate();
                float dt = jefe.DeltaFijo;
                t += dt;

                Vector3 pos = jefe.Posicion;
                Vector3 destino = Limitar(jefe.Objetivo.position, pos.y);
                Vector3 alJugador = jefe.Objetivo.position - pos;
                alJugador.y = 0f;
                Vector3 hacia = destino - pos;
                hacia.y = 0f;

                bool cerca = alJugador.magnitude <= distanciaDeGolpe;
                // Sin sitio para acercarse mas: el jugador esta fuera de la arena o ya se llego al borde.
                bool tope = hacia.magnitude < 0.05f;
                bool mira = anim == null || (!anim.Girando && Mathf.Abs(anim.DiferenciaAlJugador()) <= anguloParaCaminar);

                float deseada = !cerca && !tope && mira ? velocidad : 0f;
                rapidez = Mathf.MoveTowards(rapidez, deseada, aceleracion * dt);
                // Frenar a tiempo: no pasarse de la distancia de golpe ni del borde.
                float queda = Mathf.Min(hacia.magnitude, Mathf.Max(0f, alJugador.magnitude - distanciaDeGolpe));
                float paso = Mathf.Min(rapidez * dt, queda);
                if (paso > 0f) jefe.MoverA(pos + hacia.normalized * paso);
                caminando = rapidez > 0.05f;

                bool parado = rapidez <= 0.05f;
                if (t >= pausa && parado && (cerca || tope)) break;
                if (t >= pausa + tiempoMaximo) break;
            }
        }
        finally
        {
            caminando = false;
            rapidez = 0f;
        }
    }

    // Punto de la arena mas cercano al jugador, a la altura del jefe.
    public Vector3 Limitar(Vector3 punto, float altura)
    {
        punto.x = Mathf.Clamp(punto.x, origen.x + limitesX.x, origen.x + limitesX.y);
        punto.z = Mathf.Clamp(punto.z, origen.z + limitesZ.x, origen.z + limitesZ.y);
        punto.y = altura;
        return punto;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 o = Application.isPlaying ? origen : transform.position;
        Vector3 centro = new Vector3(o.x + (limitesX.x + limitesX.y) / 2f, o.y, o.z + (limitesZ.x + limitesZ.y) / 2f);
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(centro, new Vector3(limitesX.y - limitesX.x, 0.2f, limitesZ.y - limitesZ.x));
        Gizmos.DrawWireSphere(o, distanciaDeGolpe);
    }
}
