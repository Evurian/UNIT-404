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

    [Header("Ondas (opcional: la carga sube y baja en arcos)")]
    [Tooltip("Altura de las ondas en metros (0 = carga recta). El jefe sube y baja en arcos desde el suelo: " +
             "se esquiva pasando por debajo de un arco o por encima.")]
    public float amplitudOnda = 0f;
    [Tooltip("Metros recorridos entre dos puntos bajos de la onda.")]
    public float longitudOnda = 6f;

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
        Vector3 sobreElSuelo = inicio;     // posicion sin la onda
        while (recorrido < distanciaMaxima)
        {
            float paso = velocidad * jefe.DeltaFijo;
            if (ChocaConEntorno(jefe, direccion, paso)) break;

            sobreElSuelo += direccion * paso;
            recorrido += paso;
            jefe.MoverA(sobreElSuelo + Vector3.up * AlturaOnda(recorrido));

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
            Vector3 siguiente = Vector3.MoveTowards(jefe.Posicion, inicio, velocidadRegreso * jefe.DeltaFijo);
            jefe.MoverA(siguiente);
            yield return new WaitForFixedUpdate();
        }
    }

    // 0 en el suelo y "amplitudOnda" en lo alto de cada arco.
    public float AlturaOnda(float recorrido)
    {
        if (amplitudOnda <= 0f || longitudOnda <= 0f) return 0f;
        return amplitudOnda * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * recorrido / longitudOnda));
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
