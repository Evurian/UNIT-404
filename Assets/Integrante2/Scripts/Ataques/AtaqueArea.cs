using System.Collections;
using UnityEngine;

// Area: marca una zona (aviso amarillo), espera y luego la zona hace dano (rojo).
// Ejemplos: arena que cae del techo (Apofis), zonas de tiempo de Cronos, lluvia de rocas.
public class AtaqueArea : AtaqueBase
{
    public enum Donde { SobreElJugador, AlrededorDelJefe }

    [Header("Area")]
    public Donde donde = Donde.SobreElJugador;
    public float radio = 2.5f;
    [Tooltip("Tiempo que se ve la zona antes de hacer dano.")]
    public float tiempoAviso = 1f;
    [Tooltip("Tiempo que la zona hace dano.")]
    public float duracionActiva = 0.4f;
    public Color colorAviso = new Color(1f, 0.85f, 0.2f, 0.35f);
    public Color colorActivo = new Color(1f, 0.15f, 0.1f, 0.6f);

    GameObject indicador;

    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        Vector3 centro = donde == Donde.SobreElJugador ? objetivo.position : jefe.Posicion;
        if (jefe.Es2_5D) centro.z = jefe.Posicion.z;

        indicador = CrearIndicador(centro);
        Renderer r = indicador.GetComponent<Renderer>();
        r.material = MaterialPrueba.Transparente(colorAviso);

        yield return jefe.Esperar(tiempoAviso);

        r.material.color = colorActivo;
        bool golpeo = false;
        float t = 0f;
        while (t < duracionActiva)
        {
            if (!golpeo && objetivo != null && Vector3.Distance(objetivo.position, centro) <= radio)
            {
                golpeo = true;
                DanoJugador.Golpear(objetivo.gameObject);
            }
            t += LocalTime.Delta(jefe.Posicion);
            yield return null;
        }

        Detener();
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
        if (indicador != null) Destroy(indicador);
        indicador = null;
    }
}
