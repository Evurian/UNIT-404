using System.Collections;
using UnityEngine;

// Barrido: una franja baja que recorre el suelo desde el jefe hacia el jugador.
// Hay que esquivarla por arriba. El anuncio (tiempoAnuncio) es el momento en que el jefe
// levanta la cola o el arma.
// Ejemplos: coletazo de Tiamat, hoz de Cronos.
public class AtaqueBarrido : AtaqueBase
{
    [Header("Franja")]
    [Tooltip("Metros que recorre desde el jefe.")]
    public float alcance = 30f;
    public float velocidad = 16f;
    [Tooltip("Alto de la franja, medido desde la base del collider del jefe.")]
    public float alto = 2f;
    [Tooltip("Altura de la franja sobre la base del jefe (0 = a ras de suelo).")]
    public float alturaSobreLaBase = 0f;
    [Tooltip("Largo de la franja en la direccion del barrido.")]
    public float grosor = 2f;
    [Tooltip("Ancho de la franja en profundidad (Z en 2.5D).")]
    public float fondo = 6f;
    [Tooltip("Holgura para el tamano del jugador.")]
    public float margen = 0.5f;
    public Color colorBarrido = new Color(0.2f, 0.6f, 1f, 0.45f);
    [Tooltip("Aspecto de la franja (ola de agua, ola de arena; prefab de 1 m con OlaVisual). " +
             "Se escala a fondo x alto x grosor. Vacio = caja transparente de prueba.")]
    public GameObject prefabOla;

    GameObject indicador;

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 direccion = jefe.Plano(objetivo.position - jefe.Posicion);
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.0001f) direccion = Vector3.left;
        direccion.Normalize();
        Quaternion giro = Quaternion.LookRotation(direccion);

        Collider propio = jefe.GetComponent<Collider>();
        float baseY = propio != null ? propio.bounds.min.y : jefe.Posicion.y;
        Vector3 inicio = jefe.Posicion;
        inicio.y = baseY + alturaSobreLaBase + alto * 0.5f;

        if (prefabOla != null)
        {
            indicador = Instantiate(prefabOla, inicio, giro);
        }
        else
        {
            indicador = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(indicador.GetComponent<Collider>());   // solo se ve, no choca
            indicador.GetComponent<Renderer>().material = MaterialPrueba.Transparente(colorBarrido);
        }
        indicador.name = "Barrido (" + (string.IsNullOrEmpty(nombre) ? "aviso" : nombre) + ")";
        indicador.transform.rotation = giro;
        indicador.transform.localScale = new Vector3(fondo, alto, grosor);

        bool golpeo = false;
        float recorrido = 0f;
        while (recorrido <= alcance)
        {
            Vector3 centro = inicio + direccion * recorrido;
            indicador.transform.position = centro;

            if (!golpeo && objetivo != null && Dentro(objetivo.position, centro, giro))
            {
                golpeo = true;
                DanoJugador.Golpear(objetivo.gameObject);
            }

            yield return null;
            recorrido += velocidad * LocalTime.Delta(centro);
        }

        Detener();
    }

    // El jugador esta dentro de la franja (caja girada hacia la direccion del barrido)?
    public bool Dentro(Vector3 punto, Vector3 centro, Quaternion giro)
    {
        Vector3 local = Quaternion.Inverse(giro) * (punto - centro);
        return Mathf.Abs(local.x) <= fondo * 0.5f + margen
            && Mathf.Abs(local.y) <= alto * 0.5f + margen
            && Mathf.Abs(local.z) <= grosor * 0.5f + margen;
    }

    public override void Detener()
    {
        base.Detener();
        if (indicador != null)
        {
            // La ola se hunde y se borra sola; la caja de prueba se borra ya.
            OlaVisual ola = indicador.GetComponentInChildren<OlaVisual>();
            if (ola != null) ola.Deshacer(indicador);
            else Destroy(indicador);
        }
        indicador = null;
    }
}
