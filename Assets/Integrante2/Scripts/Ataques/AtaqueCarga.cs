using System.Collections;
using UnityEngine;

// Carga: el jefe se lanza en linea recta hacia donde estaba el jugador al terminar el anuncio.
// Ejemplos: Tiamat barriendo con la cola, el jaguar de Tezcatlipoca, criaturas que embisten.
public class AtaqueCarga : AtaqueBase
{
    [Header("Carga")]
    public float velocidad = 14f;
    public float distanciaMaxima = 14f;
    [Tooltip("Distancia al centro del jefe a la que golpea al jugador.")]
    public float radioGolpe = 2.2f;
    [Tooltip("Solo se mueve en horizontal (no se clava en el suelo).")]
    public bool soloHorizontal = true;
    [Tooltip("Capas contra las que se detiene la carga (paredes, suelo...).")]
    public LayerMask capasQueDetienen = ~0;

    [Header("Regreso")]
    public bool volverAlOrigen = true;
    public float velocidadRegreso = 6f;

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 inicio = jefe.Posicion;
        Vector3 direccion = jefe.Plano(objetivo.position - inicio);
        if (soloHorizontal) direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.0001f) yield break;
        direccion.Normalize();

        bool golpeo = false;
        float recorrido = 0f;
        while (recorrido < distanciaMaxima)
        {
            float paso = velocidad * Time.fixedDeltaTime;
            if (ChocaConEntorno(jefe, direccion, paso)) break;

            jefe.MoverA(jefe.Posicion + direccion * paso);
            recorrido += paso;

            if (!golpeo && jefe.JugadorDentroDe(radioGolpe))
            {
                golpeo = true;
                DanoJugador.Golpear(objetivo.gameObject);
            }
            yield return new WaitForFixedUpdate();
        }

        if (!volverAlOrigen) yield break;

        while (Vector3.Distance(jefe.Posicion, inicio) > 0.05f)
        {
            Vector3 siguiente = Vector3.MoveTowards(jefe.Posicion, inicio, velocidadRegreso * Time.fixedDeltaTime);
            jefe.MoverA(siguiente);
            yield return new WaitForFixedUpdate();
        }
    }

    bool ChocaConEntorno(JefeBase jefe, Vector3 direccion, float paso)
    {
        Collider propio = jefe.GetComponent<Collider>();
        float margen = propio != null ? propio.bounds.extents.x : 0.5f;

        RaycastHit[] golpes = Physics.RaycastAll(jefe.Posicion, direccion, margen + paso, capasQueDetienen, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in golpes)
        {
            if (h.transform.IsChildOf(jefe.transform)) continue;   // su propio cuerpo
            if (DanoJugador.EsJugador(h.collider)) continue;      // al jugador lo atraviesa golpeandolo
            return true;
        }
        return false;
    }
}
