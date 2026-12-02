using System;
using UnityEngine;

// Anima el modelo del jefe segun lo que hace en la pelea. Va en el mismo objeto que el Animator
// (el modelo, hijo del jefe).
//  - Ritmo: la animacion sigue el tiempo local del jefe (Ralenti Cronal) y se congela aturdido.
//  - Ataques: al empezar un ataque se pasa a su estado (lista "ataques": nombre del ataque ->
//    estado del Animator). El clip dura lo mismo que anuncio + golpe + castigo y vuelve solo al Idle.
//  - Golpe: cuando el jefe pierde vida se reproduce "Golpe" en la capa aditiva "Golpe".
//  - Muerte: al ser derrotado se pasa a "Muerte" (JefeBase.tiempoOcultarAlMorir deja verla).
//  - Al reiniciarse la pelea (el jugador murio) vuelve al Idle.
// Los estados que el controller no tenga se ignoran, asi que sirve para jefes sin animaciones.
[RequireComponent(typeof(Animator))]
public class AnimacionJefe : MonoBehaviour
{
    [Serializable]
    public class AnimacionAtaque
    {
        public string ataque;   // AtaqueBase.nombre
        public string estado;   // estado del Animator
    }

    public const string EstadoIdle = "Idle";
    public const string EstadoGolpe = "Golpe";
    public const string EstadoMuerte = "Muerte";
    public const string CapaGolpe = "Golpe";

    public JefeBase jefe;
    [Tooltip("Velocidad de la animacion mientras el jefe esta aturdido (0 = congelada).")]
    public float velocidadAturdido = 0f;
    [Tooltip("Que estado del Animator corresponde a cada ataque.")]
    public AnimacionAtaque[] ataques = new AnimacionAtaque[0];
    [Tooltip("Segundos de mezcla al pasar de una animacion a otra.")]
    public float mezcla = 0.15f;

    Animator animator;
    AtaqueBase ataqueAnterior;
    bool muerto;
    float vidaAnterior = -1f;

    // Ultimo estado pedido (para las pruebas y la depuracion).
    public string UltimoEstado { get; private set; } = "";

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (jefe == null) jefe = GetComponentInParent<JefeBase>();
    }

    void OnEnable()  { JefeBase.OnVidaJefeCambiada += VidaCambiada; }
    void OnDisable() { JefeBase.OnVidaJefeCambiada -= VidaCambiada; }

    void Update()
    {
        if (jefe == null) return;
        animator.speed = Velocidad(jefe);

        if (jefe.Estado == EstadoJefe.Derrotado)
        {
            if (!muerto) { muerto = true; Pasar(EstadoMuerte); }
            return;
        }
        if (jefe.Estado == EstadoJefe.Inactivo)
        {
            // Pelea reiniciada (o aun no empezo): volver al Idle si estaba en otra cosa.
            if (muerto || ataqueAnterior != null) { muerto = false; ataqueAnterior = null; Pasar(EstadoIdle); }
            return;
        }

        AtaqueBase ataque = jefe.AtaqueEnCurso;
        if (ataque != null && ataque != ataqueAnterior)
        {
            string estado = EstadoDe(ataque.nombre);
            if (estado != null) Pasar(estado);
        }
        ataqueAnterior = ataque;
    }

    public float Velocidad(JefeBase j)
    {
        float escala = j.EscalaTiempo;
        return j.Estado == EstadoJefe.Aturdido ? escala * velocidadAturdido : escala;
    }

    public string EstadoDe(string nombreAtaque)
    {
        foreach (AnimacionAtaque a in ataques)
            if (a != null && a.ataque == nombreAtaque) return a.estado;
        return null;
    }

    void VidaCambiada(JefeBase j, float vida)
    {
        if (j != jefe) return;
        bool bajo = vidaAnterior >= 0f && vida < vidaAnterior && vida > 0f;
        vidaAnterior = vida;
        if (!bajo || animator == null || animator.runtimeAnimatorController == null) return;
        int capa = animator.GetLayerIndex(CapaGolpe);
        if (capa < 0 || !animator.HasState(capa, Animator.StringToHash(EstadoGolpe))) return;
        animator.Play(EstadoGolpe, capa, 0f);
        UltimoEstado = EstadoGolpe;
    }

    void Pasar(string estado)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (!animator.HasState(0, Animator.StringToHash(estado))) return;
        animator.CrossFadeInFixedTime(estado, mezcla, 0);
        UltimoEstado = estado;
    }
}
