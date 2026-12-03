using System;
using UnityEngine;

// Anima el modelo del jefe segun lo que hace en la pelea. Va en el mismo objeto que el Animator
// (el modelo, hijo del jefe).
//  - Ritmo: la animacion sigue el tiempo local del jefe (Ralenti Cronal) y se congela aturdido.
//  - Ataques: al empezar un ataque se pasa a su estado (lista "ataques": nombre del ataque ->
//    estado del Animator). El clip dura lo mismo que anuncio + golpe + castigo y vuelve solo al Idle.
//    En una combinacion (Chiyou) cuenta cada golpe: se anima el golpe en curso, no la combinacion.
//  - Caminar: en los niveles 3D, mientras PersecucionJefe acerca el jefe al jugador.
//  - Golpe: cuando el jefe pierde vida se reproduce "Golpe" en la capa aditiva "Golpe".
//  - Muerte: al ser derrotado se pasa a "Muerte" (JefeBase.tiempoOcultarAlMorir deja verla).
//  - Quebrado: con la postura rota (JefeBase.usaPostura) se pasa a "Quebrado" (cae de rodillas y se
//    levanta; dura lo mismo que JefeBase.tiempoQuebrado). Mientras tanto no se voltea ni camina.
//  - Al reiniciarse la pelea (el jugador murio) vuelve al Idle.
//  - Volteo: mientras espera o anuncia un ataque, el modelo se gira hacia el jugador (en 2.5D solo
//    mira a la izquierda o a la derecha). Para vueltas grandes reproduce "Giro" (el cuerpo adelanta
//    el giro y la cola se arrastra) y gira el modelo con la misma curva; las pequenas son suaves.
//    Se gira solo el modelo (con los colliders de su cuerpo) alrededor del centro del jefe: la
//    capsula, los puntos de la arena y la logica de los ataques no cambian.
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
    public const string EstadoGiro = "Giro";
    public const string EstadoCaminar = "Caminar";
    public const string EstadoQuebrado = "Quebrado";

    public JefeBase jefe;
    [Tooltip("Velocidad de la animacion mientras el jefe esta aturdido (0 = congelada).")]
    public float velocidadAturdido = 0f;
    [Tooltip("Que estado del Animator corresponde a cada ataque.")]
    public AnimacionAtaque[] ataques = new AnimacionAtaque[0];
    [Tooltip("Segundos de mezcla al pasar de una animacion a otra.")]
    public float mezcla = 0.15f;

    [Header("Volteo hacia el jugador")]
    public bool voltearHaciaElJugador = true;
    [Tooltip("Hacia donde mira el modelo sin girar, en el espacio del jefe (PonerModelo lo deja mirando a -X).")]
    public Vector3 frenteLocal = Vector3.left;
    [Tooltip("Grados por segundo de los ajustes pequenos (sin el clip Giro).")]
    public float velocidadGiro = 90f;
    [Tooltip("A partir de cuantos grados de diferencia se reproduce el clip Giro.")]
    public float anguloParaGiroAnimado = 100f;
    [Tooltip("Duracion del clip Giro (la vuelta del modelo dura lo mismo).")]
    public float duracionGiro = 1.5f;
    [Tooltip("Sentido en que el clip Giro adelanta el cuerpo (+1 / -1, se mide al crear el prefab): la vuelta va por ese lado.")]
    public float sentidoGiro = 1f;
    [Tooltip("En 2.5D, metros de margen a cada lado antes de voltearse (evita que tiemble si el jugador pasa por encima).")]
    public float margen2_5D = 1.5f;

    Animator animator;
    Vector3 posicionInicial;
    Quaternion rotacionInicial;
    float giro;                 // grados actuales alrededor del eje vertical del jefe
    bool girando;
    float giroDesde, giroHasta, giroT;
    float objetivo2_5D;         // 0 o 180

    public float Giro => giro;
    public bool Girando => girando;
    AtaqueBase ataqueAnterior;
    PersecucionJefe persecucion;
    bool caminando;
    bool muerto;
    bool quebrado;
    float vidaAnterior = -1f;

    // Ultimo estado pedido (para las pruebas y la depuracion).
    public string UltimoEstado { get; private set; } = "";

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (jefe == null) jefe = GetComponentInParent<JefeBase>();
        if (jefe != null) persecucion = jefe.GetComponent<PersecucionJefe>();
        posicionInicial = transform.localPosition;
        rotacionInicial = transform.localRotation;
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
            // Pelea reiniciada (o aun no empezo): volver al Idle y a la orientacion inicial.
            if (muerto || quebrado || ataqueAnterior != null || girando || caminando) { muerto = false; quebrado = false; ataqueAnterior = null; Pasar(EstadoIdle); }
            girando = false;
            caminando = false;
            objetivo2_5D = 0f;
            PonerGiro(0f);
            return;
        }
        if (jefe.Estado == EstadoJefe.Quebrado)
        {
            // El ataque se corto: el clip vuelve solo al Idle al terminar.
            if (!quebrado) { quebrado = true; girando = false; caminando = false; ataqueAnterior = null; Pasar(EstadoQuebrado); }
            return;
        }
        quebrado = false;

        Voltear();

        AtaqueBase ataque = jefe.AtaqueEnCurso;
        if (ataque is AtaqueCombinacion combo) ataque = combo.GolpeEnCurso;
        if (ataque != null && ataque != ataqueAnterior)
        {
            string estado = EstadoDe(ataque.nombre);
            if (estado != null) Pasar(estado);
            caminando = false;          // el clip del ataque sustituye al de caminar
        }
        ataqueAnterior = ataque;
        if (ataque == null) Caminar();
    }

    // Niveles 3D: "Caminar" mientras PersecucionJefe acerca al jefe, "Idle" al pararse.
    // Durante el clip Giro no se cambia (al terminar vuelve solo al Idle y, si sigue andando, aqui
    // se pasa a Caminar).
    void Caminar()
    {
        bool anda = persecucion != null && persecucion.Caminando;
        if (girando) { caminando = false; return; }
        if (anda == caminando) return;
        caminando = anda;
        Pasar(anda ? EstadoCaminar : EstadoIdle);
    }

    public float Velocidad(JefeBase j)
    {
        float escala = j.EscalaTiempo;
        return j.Estado == EstadoJefe.Aturdido ? escala * velocidadAturdido : escala;
    }

    // ---------------------------------------------------------------- volteo

    void Voltear()
    {
        float dt = Time.deltaTime * animator.speed;    // sigue el tiempo local y se para aturdido
        if (girando)
        {
            giroT += dt / Mathf.Max(duracionGiro, 0.01f);
            PonerGiro(Mathf.LerpUnclamped(giroDesde, giroHasta, Mathf.SmoothStep(0f, 1f, giroT)));
            if (giroT >= 1f) { girando = false; PonerGiro(Mathf.Repeat(giroHasta + 180f, 360f) - 180f); }
            return;
        }
        if (!voltearHaciaElJugador || !PuedeVoltear() || jefe.Objetivo == null) return;

        float deseado = GiroDeseado();
        float diferencia = Mathf.DeltaAngle(giro, deseado);
        if (Mathf.Abs(diferencia) < 0.5f) return;

        bool hayClip = animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash(EstadoGiro));
        if (Mathf.Abs(diferencia) >= anguloParaGiroAnimado && hayClip)
        {
            // Media vuelta: por el lado al que el clip adelanta el cuerpo.
            if (Mathf.Abs(diferencia) > 150f && Mathf.Sign(diferencia) != Mathf.Sign(sentidoGiro))
                diferencia += 360f * Mathf.Sign(sentidoGiro);
            girando = true;
            giroT = 0f;
            giroDesde = giro;
            giroHasta = giro + diferencia;
            Pasar(EstadoGiro);
            return;
        }
        PonerGiro(Mathf.MoveTowardsAngle(giro, deseado, velocidadGiro * dt));
    }

    // Solo cuando no rompe un ataque: esperando, o anunciando (mira a donde va a atacar).
    bool PuedeVoltear()
    {
        if (jefe.Estado == EstadoJefe.Esperando) return true;
        return jefe.Estado == EstadoJefe.Atacando && jefe.AtaqueEnCurso != null && jefe.AtaqueEnCurso.Anunciando;
    }

    // Giro (grados) que deja el frente del modelo mirando al jugador.
    public float GiroDeseado()
    {
        Transform padre = transform.parent != null ? transform.parent : transform;
        Vector3 d = padre.InverseTransformDirection(jefe.Objetivo.position - padre.position);
        d.y = 0f;
        Vector3 frente = frenteLocal;
        frente.y = 0f;
        if (jefe.Es2_5D)
        {
            // Solo izquierda o derecha, con margen para no temblar.
            float lado = Vector3.Dot(d, frente.normalized);
            if (lado > margen2_5D) objetivo2_5D = 0f;
            else if (lado < -margen2_5D) objetivo2_5D = 180f;
            return objetivo2_5D;
        }
        if (d.sqrMagnitude < 0.01f) return giro;
        return Vector3.SignedAngle(frente, d, Vector3.up);
    }

    // Grados que le faltan al modelo para mirar al jugador (0 sin jugador). Lo usa PersecucionJefe.
    public float DiferenciaAlJugador()
    {
        if (jefe == null || jefe.Objetivo == null) return 0f;
        return Mathf.DeltaAngle(giro, GiroDeseado());
    }

    void PonerGiro(float grados)
    {
        giro = grados;
        Quaternion r = Quaternion.AngleAxis(grados, Vector3.up);
        transform.localPosition = r * posicionInicial;   // alrededor del centro del jefe
        transform.localRotation = r * rotacionInicial;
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
