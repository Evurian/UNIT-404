using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Area: marca una o varias zonas (aviso amarillo), espera y luego las zonas hacen dano (rojo).
// Ejemplos: arena que cae del techo (Apofis), zonas de tiempo de Cronos, lluvia de rocas.
public class AtaqueArea : AtaqueBase
{
    public enum Donde { SobreElJugador, AlrededorDelJefe }

    [Header("Area")]
    public Donde donde = Donde.SobreElJugador;
    public float radio = 2.5f;
    [Tooltip("Numero de zonas. Con mas de una se reparten en fila (en horizontal) centradas en el sitio elegido.")]
    public int cantidad = 1;
    [Tooltip("Metros entre los centros de dos zonas seguidas.")]
    public float separacion = 5f;
    [Tooltip("Tiempo que se ve la zona antes de hacer dano.")]
    public float tiempoAviso = 1f;
    [Tooltip("Tiempo que la zona hace dano.")]
    public float duracionActiva = 0.4f;
    public Color colorAviso = new Color(1f, 0.85f, 0.2f, 0.35f);
    public Color colorActivo = new Color(1f, 0.15f, 0.1f, 0.6f);

    readonly List<GameObject> indicadores = new List<GameObject>();

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 centro = donde == Donde.SobreElJugador ? objetivo.position : jefe.Posicion;
        if (jefe.Es2_5D) centro.z = jefe.Posicion.z;

        var centros = new List<Vector3>();
        int n = Mathf.Max(1, cantidad);
        for (int i = 0; i < n; i++)
            centros.Add(centro + Vector3.right * (i - (n - 1) * 0.5f) * separacion);

        foreach (Vector3 c in centros)
        {
            GameObject go = CrearIndicador(c);
            go.GetComponent<Renderer>().material = MaterialPrueba.Transparente(colorAviso);
            // Aspecto de cada jefe: arena que cae (Apofis) o hachazo (Chiyou); la esfera queda oculta.
            if (jefe is Chiyou) Disenos.Hachazo(go, radio);
            else if (jefe is Apofis) Disenos.ArenaDelTecho(go, radio);
            indicadores.Add(go);
        }

        yield return jefe.Esperar(tiempoAviso);

        foreach (GameObject go in indicadores)
        {
            if (go == null) continue;
            go.GetComponent<Renderer>().material.color = colorActivo;
            if (go.TryGetComponent(out Disenos.Area diseno)) diseno.Golpear();
        }

        bool golpeo = false;
        float t = 0f;
        while (t < duracionActiva)
        {
            if (!golpeo && objetivo != null && DentroDeAlguna(objetivo.position, centros))
            {
                golpeo = true;
                DanoJugador.Golpear(objetivo.gameObject);
            }
            t += LocalTime.Delta(jefe.Posicion);
            yield return null;
        }

        Detener();
    }

    bool DentroDeAlguna(Vector3 p, List<Vector3> centros)
    {
        foreach (Vector3 c in centros)
            if (Vector3.Distance(p, c) <= radio) return true;
        return false;
    }

    GameObject CrearIndicador(Vector3 centro)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Area (aviso)";
        DestroyImmediate(go.GetComponent<Collider>());   // solo se ve, no choca
        go.transform.position = centro;
        go.transform.localScale = Vector3.one * radio * 2f;
        return go;
    }

    public override void Detener()
    {
        base.Detener();
        foreach (GameObject go in indicadores)
            if (go != null) Destroy(go);
        indicadores.Clear();
    }
}
