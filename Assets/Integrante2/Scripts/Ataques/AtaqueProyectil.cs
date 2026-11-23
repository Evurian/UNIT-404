using System.Collections;
using UnityEngine;

// Proyectil: dispara uno o varios proyectiles, recto o en abanico, en una o varias rafagas.
// Ejemplos: chorros y esferas de agua de Tiamat, veneno de Apofis, columnas de Cronos.
public class AtaqueProyectil : AtaqueBase
{
    [Header("Proyectil")]
    [Tooltip("Prefab con ProyectilJefe. Si esta vacio se crea una esfera de prueba.")]
    public ProyectilJefe prefab;
    [Tooltip("Desde donde se dispara. Si esta vacio, desde el centro del jefe.")]
    public Transform[] puntosDeDisparo;

    public float velocidad = 10f;
    public float tamano = 0.5f;
    public Color colorPrueba = new Color(0.2f, 0.8f, 1f);

    [Header("Patron")]
    public int proyectilesPorRafaga = 1;
    [Tooltip("Apertura total del abanico en grados (0 = todos rectos).")]
    public float anguloAbanico = 0f;
    public int rafagas = 1;
    public float tiempoEntreRafagas = 0.3f;

    [Header("Direccion")]
    public bool apuntarAlJugador = true;
    [Tooltip("Direccion usada si no apunta al jugador.")]
    public Vector3 direccionFija = Vector3.left;

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        for (int r = 0; r < rafagas; r++)
        {
            if (puntosDeDisparo != null && puntosDeDisparo.Length > 0)
            {
                foreach (Transform p in puntosDeDisparo)
                    if (p != null) DispararDesde(jefe, objetivo, p.position, false);
            }
            else
            {
                DispararDesde(jefe, objetivo, jefe.Posicion, true);
            }

            if (r < rafagas - 1) yield return new WaitForSeconds(tiempoEntreRafagas);
        }
    }

    void DispararDesde(JefeBase jefe, Transform objetivo, Vector3 origen, bool desdeElCentro)
    {
        Vector3 baseDir = apuntarAlJugador ? jefe.Plano(objetivo.position - origen) : jefe.Plano(direccionFija);
        if (baseDir.sqrMagnitude < 0.0001f) baseDir = Vector3.left;
        baseDir.Normalize();

        // En 2.5D el abanico se abre en el plano XY; en 3D, en horizontal.
        Vector3 eje = jefe.Es2_5D ? Vector3.forward : Vector3.up;

        if (desdeElCentro)
        {
            Collider propio = jefe.GetComponent<Collider>();
            float radio = propio != null ? propio.bounds.extents.magnitude * 0.6f : 1f;
            origen += baseDir * radio;
        }

        int n = Mathf.Max(1, proyectilesPorRafaga);
        for (int i = 0; i < n; i++)
        {
            float angulo = n > 1 ? Mathf.Lerp(-anguloAbanico * 0.5f, anguloAbanico * 0.5f, i / (float)(n - 1)) : 0f;
            Vector3 dir = Quaternion.AngleAxis(angulo, eje) * baseDir;
            Crear(origen).Lanzar(dir, velocidad, jefe.transform);
        }
    }

    ProyectilJefe Crear(Vector3 posicion)
    {
        if (prefab != null)
            return Instantiate(prefab, posicion, Quaternion.identity);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Proyectil (prueba)";
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one * tamano;
        go.tag = Tags.Enemigo;
        int capa = LayerMask.NameToLayer("Proyectil");
        if (capa >= 0) go.layer = capa;
        go.GetComponent<Renderer>().material.color = colorPrueba;
        go.AddComponent<Rigidbody>();
        return go.AddComponent<ProyectilJefe>();
    }
}
