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
    [Tooltip("Arma que brilla durante el anuncio (Chiyou). Opcional.")]
    public Renderer arma;
    // Emision (HDR) del arma mientras anuncia: se ve incluso en la niebla de Chiyou.
    public const float IntensidadBrilloArma = 2.5f;

    [Header("Despues del ataque")]
    [Tooltip("Segundos que el jefe queda expuesto despues de este ataque.")]
    public float ventanaCastigo = 2f;

    [Header("Eco (repetir con retraso)")]
    [Tooltip("Veces que el golpe se repite despues del primero, sin anuncio (Cronos en la fase 2).")]
    public int repeticiones = 0;
    [Tooltip("Segundos entre un golpe y su repeticion.")]
    public float retrasoRepeticion = 1f;
    [Tooltip("Destello breve que avisa de cada repeticion.")]
    public Color colorRepeticion = new Color(0.7f, 0.5f, 1f);

    // true mientras se anuncia (el jefe puede mostrar el arma aunque este escondido).
    public bool Anunciando { get; private set; }

    // Multiplica el tiempo de anuncio solo en esta ejecucion (combinaciones mas rapidas en la fase 2).
    float escalaAnuncio = 1f;
    MaterialPropertyBlock bloque;

    public IEnumerator Ejecutar(JefeBase jefe, Transform objetivo)
    {
        return Ejecutar(jefe, objetivo, 1f);
    }

    public IEnumerator Ejecutar(JefeBase jefe, Transform objetivo, float escalaDelAnuncio)
    {
        escalaAnuncio = escalaDelAnuncio;
        Anunciando = true;
        PintarArma(true);
        yield return Anunciar(jefe, objetivo);
        PintarArma(false);
        Anunciando = false;
        if (objetivo == null) yield break;
        yield return Golpear(jefe, objetivo);

        for (int i = 0; i < repeticiones && objetivo != null; i++)
        {
            yield return jefe.Esperar(retrasoRepeticion);
            jefe.Destello(colorRepeticion, 0.2f);
            yield return Golpear(jefe, objetivo);
        }
    }

    protected float TiempoAnuncio => tiempoAnuncio * escalaAnuncio;

    protected virtual IEnumerator Anunciar(JefeBase jefe, Transform objetivo)
    {
        jefe.ReproducirSonido(sonidoAnuncio);
        jefe.Destello(colorAnuncio, TiempoAnuncio);
        yield return jefe.Esperar(TiempoAnuncio);
    }

    protected abstract IEnumerator Golpear(JefeBase jefe, Transform objetivo);

    // Lo llama el jefe si el combate se corta a mitad del ataque
    // (el jugador murio o el jefe fue derrotado). Limpiar aqui lo que haya creado.
    public virtual void Detener()
    {
        Anunciando = false;
        PintarArma(false);
    }

    // El arma brilla con el color del anuncio (MaterialPropertyBlock: no toca el material del asset).
    void PintarArma(bool brilla)
    {
        if (arma == null) return;
        if (bloque == null) bloque = new MaterialPropertyBlock();
        arma.GetPropertyBlock(bloque);
        if (brilla)
        {
            bloque.SetColor("_BaseColor", colorAnuncio);
            bloque.SetColor("_Color", colorAnuncio);
            // Con textura el tinte sale oscuro: el brillo de verdad es la emision (solo se nota en
            // materiales con emision activada, como Chiyou_Armas).
            bloque.SetColor("_EmissionColor", colorAnuncio * IntensidadBrilloArma);
            arma.SetPropertyBlock(bloque);
        }
        else
        {
            arma.SetPropertyBlock(null);                // vuelve al color de su material
        }
    }
}
