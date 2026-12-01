using System.Collections;
using UnityEngine;

// Base de la biblioteca comun de ataques (carga, proyectil, area...).
// Se pone como componente en el jefe y se agrega a una de sus fases.
//
// Todo ataque tiene dos partes:
//   1) Anunciar: el jefe brilla y suena, para que el jugador pueda esquivar (GDD 5.5).
//   2) Golpear: el ataque en si (lo implementa cada subclase).
// Al terminar, JefeBase deja al jefe expuesto durante "ventanaCastigo".
public abstract class AtaqueBase : MonoBehaviour
{
    [Tooltip("Nombre del ataque (para distinguir varios del mismo tipo en el Inspector y en la consola).")]
    public string nombre = "";

    [Header("Anuncio")]
    public float tiempoAnuncio = 0.8f;
    public Color colorAnuncio = new Color(1f, 0.85f, 0.2f);
    public AudioClip sonidoAnuncio;

    [Header("Despues del ataque")]
    [Tooltip("Segundos que el jefe queda expuesto despues de este ataque.")]
    public float ventanaCastigo = 2f;

    public IEnumerator Ejecutar(JefeBase jefe, Transform objetivo)
    {
        yield return Anunciar(jefe, objetivo);
        if (objetivo != null) yield return Golpear(jefe, objetivo);
    }

    protected virtual IEnumerator Anunciar(JefeBase jefe, Transform objetivo)
    {
        jefe.ReproducirSonido(sonidoAnuncio);
        jefe.Destello(colorAnuncio, tiempoAnuncio);
        yield return jefe.Esperar(tiempoAnuncio);
    }

    protected abstract IEnumerator Golpear(JefeBase jefe, Transform objetivo);

    // Lo llama el jefe si el combate se corta a mitad del ataque
    // (el jugador murio o el jefe fue derrotado). Limpiar aqui lo que haya creado.
    public virtual void Detener() { }
}
