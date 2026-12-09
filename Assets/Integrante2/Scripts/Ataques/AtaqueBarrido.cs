using System.Collections;
using UnityEngine;

// Barrido: una franja baja que recorre el suelo desde el jefe hacia el jugador.
// Hay que esquivarla por arriba. El anuncio (tiempoAnuncio) es el momento en que el jefe
// levanta la cola o el arma.
// Ejemplos: coletazo de Tiamat, coz de arena de Cronos.
// Con "apuntarAlJugador" (tajo de Chiyou) no va por el suelo: sale del jefe hacia donde esta el
// jugador al soltar el golpe, tambien en altura, y sigue recto sin perseguirlo. Si el jugador se
// queda quieto (aunque sea en el aire) le llega; si se mueve a tiempo, lo esquiva.
// Con "obstaculos" la onda se rompe contra los objetos cuyo nombre empieza asi (mastiles de la arena
// del nivel 4 para el tajo de Chiyou): detras de ellos el jugador esta a cubierto.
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
    [Tooltip("Sale hacia la posicion del jugador al soltar el golpe (tambien en altura) y sigue recto, " +
             "sin perseguirlo. Desactivado = a ras de suelo, solo en horizontal.")]
    public bool apuntarAlJugador = false;
    [Tooltip("Inclinacion maxima (grados sobre la horizontal) al apuntar a un jugador en el aire.")]
    public float anguloMaximo = 60f;
    [Tooltip("Principio del nombre de los objetos (con collider) contra los que la onda se rompe. Vacio = nada la para.")]
    public string[] obstaculos = new string[0];

    // La ultima onda se rompio contra un obstaculo (para las pruebas).
    public bool Rota { get; private set; }

    GameObject indicador;

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 alJugador = jefe.Plano(objetivo.position - jefe.Posicion);
        Vector3 direccion = new Vector3(alJugador.x, 0f, alJugador.z);
        if (direccion.sqrMagnitude < 0.0001f) direccion = Vector3.left;
        direccion.Normalize();
        if (apuntarAlJugador)
        {
            // Hacia donde esta ahora (no se corrige despues), con la inclinacion limitada.
            float inclinacion = Mathf.Atan2(alJugador.y, new Vector2(alJugador.x, alJugador.z).magnitude) * Mathf.Rad2Deg;
            inclinacion = Mathf.Clamp(inclinacion, -anguloMaximo, anguloMaximo) * Mathf.Deg2Rad;
            direccion = direccion * Mathf.Cos(inclinacion) + Vector3.up * Mathf.Sin(inclinacion);
        }
        // Apuntada, la onda se inclina hacia el jugador (el corte va hacia el).
        Quaternion giro = Quaternion.LookRotation(direccion, Vector3.up);

        Collider propio = jefe.GetComponent<Collider>();
        float baseY = propio != null ? propio.bounds.min.y : jefe.Posicion.y;
        Vector3 inicio = jefe.Posicion;                     // apuntada: sale del centro del jefe
        if (!apuntarAlJugador) inicio.y = baseY + alturaSobreLaBase + alto * 0.5f;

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
        Rota = false;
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
            float avance = velocidad * LocalTime.Delta(centro);
            if (Bloqueada(centro, direccion, avance))
            {
                Rota = true;
                SonidosI2.Reproducir(sonidoChoque, centro);
                break;
            }
            recorrido += avance;
        }

        Detener();
    }

    // Hay un obstaculo entre el centro de la onda y donde estara tras avanzar (contando su grosor)?
    public bool Bloqueada(Vector3 desde, Vector3 direccion, float distancia)
    {
        if (obstaculos == null || obstaculos.Length == 0) return false;
        float largo = Mathf.Max(distancia, 0f) + grosor * 0.5f;
        foreach (RaycastHit h in Physics.RaycastAll(desde, direccion, largo, ~0, QueryTriggerInteraction.Ignore))
            if (EsObstaculo(h.collider.transform)) return true;
        return false;
    }

    bool EsObstaculo(Transform t)
    {
        for (; t != null; t = t.parent)
            foreach (string o in obstaculos)
                if (!string.IsNullOrEmpty(o) && t.name.StartsWith(o)) return true;
        return false;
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
