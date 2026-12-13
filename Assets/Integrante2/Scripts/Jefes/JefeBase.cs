using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EstadoJefe
{
    Inactivo,       // esperando a que el jugador entre a la arena
    Esperando,      // pausa entre ataques
    Atacando,       // anunciando o ejecutando un ataque
    Castigo,        // ventana de castigo: el jefe queda expuesto
    CambioDeFase,   // transicion entre fases (no recibe dano)
    Aturdido,       // Onda de eco: el ataque se corta y el jefe queda expuesto
    Quebrado,       // postura rota (usaPostura): el ataque se corta, queda expuesto y recibe mas dano
    Derrotado
}

[Serializable]
public class FaseJefe
{
    public string nombre = "Fase 1";

    [Tooltip("La fase empieza cuando la vida baja a esta fraccion. 1 = desde el inicio, 0.5 = a mitad de vida.")]
    [Range(0f, 1f)] public float empiezaConVida = 1f;

    [Tooltip("Ataques (componentes AtaqueCarga, AtaqueProyectil, AtaqueArea...) que usa en esta fase.")]
    public AtaqueBase[] ataques;

    public float pausaEntreAtaques = 1f;
    public bool ordenAleatorio = false;
}

// Maquina de estados comun a todos los jefes (Tiamat, Apofis, Cronos, Chiyou
// y tambien los del Integrante 3). Cada jefe concreto solo cambia sus fases,
// sus ataques, su modelo y sus sonidos.
//
// Ciclo:  Inactivo -> [Esperando -> Atacando -> Castigo] -> ... -> Derrotado
// Si el jugador muere, el jefe recupera toda su vida y vuelve a la fase 1.
[RequireComponent(typeof(Rigidbody))]
public class JefeBase : MonoBehaviour, IDamageable, IStunnable
{
    // Eventos propios para el HUD (Integrante 4). Son estaticos:
    // quien se suscriba debe desuscribirse en OnDisable.
    public static event Action<JefeBase> OnJefeActivado;
    public static event Action<JefeBase, float> OnVidaJefeCambiada;   // vida de 0 a 1
    public static event Action<JefeBase, int> OnFaseCambiada;         // indice de fase (0 = fase 1)

    [Header("Datos")]
    public string nombreJefe = "Jefe";
    public float vidaMaxima = 100f;
    public FaseJefe[] fases;

    [Header("Combate")]
    [Tooltip("Para pruebas: empieza a pelear al dar Play, sin esperar la puerta de la arena.")]
    public bool empezarAlIniciar = false;
    [Tooltip("Si esta activo, solo recibe dano durante la ventana de castigo.")]
    public bool soloRecibeDanoEnCastigo = false;
    [Tooltip("Multiplicador del dano mientras esta expuesto (castigo o aturdido). 1 = igual que siempre.")]
    public float danoExpuesto = 1f;
    public float pausaAlActivarse = 1f;
    public float tiempoCambioDeFase = 1.5f;

    [Header("Aturdimiento (Onda de eco)")]
    public bool aturdible = true;
    [Tooltip("Segundos en que no se le puede volver a aturdir despues de un aturdimiento (evita dejarlo aturdido sin fin).")]
    public float inmunidadTrasAturdir = 3f;
    public Color colorAturdido = new Color(0.6f, 0.3f, 1f);

    [Header("Postura (opcional, Chiyou)")]
    [Tooltip("El dano recibido llena una barra de postura; llena, el jefe queda quebrado (de rodillas, expuesto y con mas dano).")]
    public bool usaPostura = false;
    [Tooltip("Dano que hace falta para quebrarlo.")]
    public float posturaMaxima = 20f;
    [Tooltip("Segundos que queda quebrado (lo que dura su animacion).")]
    public float tiempoQuebrado = 4.3f;
    [Tooltip("Multiplicador del dano que recibe mientras esta quebrado.")]
    public float danoQuebrado = 2f;
    [Tooltip("Segundos sin recibir dano antes de que la postura empiece a bajar.")]
    public float esperaRecuperarPostura = 3f;
    [Tooltip("Postura que recupera por segundo pasada la espera.")]
    public float recuperacionPostura = 3f;

    [Header("Aspecto (sustituto hasta tener el modelo)")]
    public Renderer cuerpo;
    public Color colorExpuesto = new Color(0.3f, 0.6f, 1f);
    public Color colorDano = Color.white;
    [Header("Sonido (vacios = los de Resources/SonidosI2 por nombre, ver SonidosI2)")]
    public AudioClip sonidoGolpeRecibido;
    public AudioClip sonidoDerrota;
    public AudioClip sonidoActivacion;        // el rugido al empezar la pelea
    public AudioClip sonidoCambioFase;
    public AudioClip sonidoQuebrado;
    [Tooltip("Bucle de ambiente de la arena mientras dura la pelea.")]
    public AudioClip ambienteArena;
    [Range(0f, 1f)] public float volumenAmbiente = 0.55f;
    [Tooltip("Musica de la pelea (fase 1) y la que entra al pasar a la fase 2: mismo largo y tempo. Vacio = <clave>_musica y <clave>_musica_fase2.")]
    public AudioClip musicaFase1;
    public AudioClip musicaFase2;
    [Range(0f, 1f)] public float volumenMusica = 0.4f;
    [Tooltip("Prefijo de sus sonidos en la carpeta. Vacio = nombre de la clase (tiamat, apofis, cronos, chiyou).")]
    public string claveSonido = "";
    [Tooltip("Segundos entre la derrota y que el jefe desaparezca (lo que dura la animacion de muerte).")]
    public float tiempoOcultarAlMorir = 1f;

    public float Vida { get; private set; }
    public int FaseActual { get; private set; }
    public EstadoJefe Estado { get; private set; }
    public Transform Objetivo { get; private set; }
    public bool Expuesto => Estado == EstadoJefe.Castigo || Estado == EstadoJefe.Aturdido || Estado == EstadoJefe.Quebrado;
    // Postura acumulada (baja sola si pasa un rato sin recibir dano). Quebrado, la barra se vacia
    // mientras dura (PosturaNormalizada va de 1 a 0).
    public float Postura => Mathf.Max(0f, postura - Mathf.Max(0f, Time.time - ultimoGolpePostura - esperaRecuperarPostura) * recuperacionPostura);
    public float PosturaNormalizada => Estado == EstadoJefe.Quebrado ? 1f - quebradoProgreso
                                     : posturaMaxima > 0f ? Mathf.Clamp01(Postura / posturaMaxima) : 0f;
    public float VidaNormalizada => vidaMaxima > 0f ? Vida / vidaMaxima : 0f;
    // Ataque que se esta ejecutando (anuncio y golpe), o null. AnimacionJefe lo usa para animarlo.
    public AtaqueBase AtaqueEnCurso => ataqueEnCurso;
    public string NombreFase => fases != null && FaseActual < fases.Length ? fases[FaseActual].nombre : "";

    // En 2.5D todo se mueve en el plano Z del jefe.
    public bool Es2_5D => LevelSettings.Instance != null && LevelSettings.Instance.mode == FlightMode.Mode2_5D;
    public Vector3 Posicion => rb.position;

    // Chip Ralenti cronal (Assets/Shared/Scripts/LocalTime.cs): el tiempo del jefe va mas lento
    // si esta dentro del campo. Ataques y esperas del combate usan estas ayudas en vez de
    // Time.deltaTime / Time.fixedDeltaTime / WaitForSeconds.
    public float EscalaTiempo => LocalTime.Scale(Posicion);
    public float DeltaFijo => Time.fixedDeltaTime * EscalaTiempo;

    // Como WaitForSeconds, pero en tiempo local: dentro del campo de ralenti tarda mas.
    public IEnumerator Esperar(float segundos)
    {
        float t = 0f;
        while (t < segundos)
        {
            yield return null;
            t += LocalTime.Delta(Posicion);
        }
    }

    Rigidbody rb;
    AudioSource fuenteAudio;
    Vector3 posicionInicial;
    Quaternion rotacionInicial;
    Color colorBase = Color.gray;
    Coroutine combate;
    Coroutine destello;
    Coroutine aturdimiento;
    Coroutine quebranto;
    float postura, ultimoGolpePostura, quebradoProgreso;
    float aturdibleDesde;           // Time.time a partir del cual se le puede aturdir otra vez
    AtaqueBase ataqueEnCurso;
    AtaqueBase ultimoAtaque;
    SonidoBucle ambiente;
    MusicaJefe musica;
    float siguienteSonidoGolpe;
    int indiceAtaque;
    int faseSiguiente = -1;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;      // el jefe se mueve por script, no lo empuja la fisica
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        fuenteAudio = GetComponent<AudioSource>();
        CargarSonidos();
        if (cuerpo == null) cuerpo = GetComponentInChildren<Renderer>();
        if (cuerpo != null) colorBase = cuerpo.material.color;

        posicionInicial = transform.position;
        rotacionInicial = transform.rotation;
        Vida = vidaMaxima;
        Estado = EstadoJefe.Inactivo;
    }

    // Limpia los eventos estaticos al dar Play (por si el proyecto desactiva el "Domain Reload").
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void LimpiarEventos()
    {
        OnJefeActivado = null;
        OnVidaJefeCambiada = null;
        OnFaseCambiada = null;
    }

    // Contrato comun (ACUERDOS 5): el jefe vuelve a la fase 1 cuando el jugador reaparece.
    // OnPlayerRespawned llega en todos los casos (sin vidas, sin combustible, caida al vacio);
    // OnPlayerDied solo en el primero.
    void OnEnable()  { GameEvents.OnPlayerRespawned += Reiniciar; }
    void OnDisable() { GameEvents.OnPlayerRespawned -= Reiniciar; }

    void Start()
    {
        if (empezarAlIniciar) Activar();
    }

    // ---------------------------------------------------------------- control

    public void Activar()
    {
        if (Estado != EstadoJefe.Inactivo) return;
        if (fases == null || fases.Length == 0)
        {
            Debug.LogWarning("[JefeBase] " + nombreJefe + " no tiene fases configuradas.");
            return;
        }

        GameObject jugador = GameObject.FindGameObjectWithTag(Tags.Player);
        if (jugador == null)
        {
            Debug.LogWarning("[JefeBase] No hay ningun objeto con tag Player en la escena.");
            return;
        }

        Objetivo = jugador.transform;
        FaseActual = 0;
        indiceAtaque = 0;
        ultimoAtaque = null;
        faseSiguiente = -1;
        Estado = EstadoJefe.Esperando;
        Debug.Log("[JefeBase] " + nombreJefe + " activado: empieza la pelea.");

        OnJefeActivado?.Invoke(this);
        OnVidaJefeCambiada?.Invoke(this, VidaNormalizada);
        OnFaseCambiada?.Invoke(this, FaseActual);
        ReproducirSonido(sonidoActivacion);
        if (ambiente != null) ambiente.Sonar(true);
        if (musica != null) { musica.Fase2(FaseActual > 0); musica.Sonar(true); }
        combate = StartCoroutine(Combate(pausaAlActivarse));
    }

    // Contrato comun (IStunnable): la Onda de eco del jugador corta el ataque en curso
    // y deja al jefe expuesto (recibe dano aunque "soloRecibeDanoEnCastigo" este activo).
    // Al terminar sigue el ciclo normal; si la vida cruzo un umbral, cambia de fase.
    public void Stun(float segundos)
    {
        if (!aturdible || segundos <= 0f) return;
        if (Estado == EstadoJefe.Inactivo || Estado == EstadoJefe.Derrotado || Estado == EstadoJefe.CambioDeFase) return;
        if (Estado == EstadoJefe.Aturdido || Estado == EstadoJefe.Quebrado || Time.time < aturdibleDesde) return;

        DetenerCombate();
        Estado = EstadoJefe.Aturdido;
        PonerColor(colorAturdido);
        Debug.Log("[JefeBase] " + nombreJefe + " aturdido " + segundos + " s.");
        aturdimiento = StartCoroutine(Aturdimiento(segundos));
    }

    IEnumerator Aturdimiento(float segundos)
    {
        yield return Esperar(segundos);
        aturdimiento = null;
        aturdibleDesde = Time.time + inmunidadTrasAturdir;
        Estado = EstadoJefe.Esperando;
        PonerColor(ColorDeEstado());
        combate = StartCoroutine(Combate(0f));
    }

    // Proyectiles de este jefe que siguen en el aire (tambien los reflejados):
    // al reiniciar no deben golpear al jugador recien aparecido ni al jefe con la vida llena,
    // y al derrotarlo no deben seguir golpeando al jugador.
    void BorrarProyectiles()
    {
        foreach (ProyectilJefe p in FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            if (p.Dueno == transform) Destroy(p.gameObject);
    }

    // El jefe recupera toda su vida y vuelve a la fase 1 (GDD 5.6).
    public void Reiniciar()
    {
        if (Estado == EstadoJefe.Derrotado) return;

        Debug.Log("[JefeBase] " + nombreJefe + " reiniciado: vida llena y fase 1.");
        DetenerCombate();
        BorrarProyectiles();
        aturdibleDesde = 0f;
        postura = 0f;
        quebradoProgreso = 0f;
        Vida = vidaMaxima;
        FaseActual = 0;
        faseSiguiente = -1;
        Estado = EstadoJefe.Inactivo;
        if (ambiente != null) ambiente.Sonar(false);
        if (musica != null) { musica.Sonar(false); musica.Fase2(false); }
        rb.position = posicionInicial;
        rb.rotation = rotacionInicial;
        transform.SetPositionAndRotation(posicionInicial, rotacionInicial);
        PonerColor(colorBase);
        OnVidaJefeCambiada?.Invoke(this, VidaNormalizada);
    }

    // Contrato comun (Assets/Shared/Scripts/CombatInterfaces.cs): los chips del jugador
    // buscan IDamageable en el collider o en un padre y llaman a TakeDamage.
    public void TakeDamage(float cantidad)
    {
        if (cantidad <= 0f) return;
        if (Estado == EstadoJefe.Inactivo || Estado == EstadoJefe.Derrotado || Estado == EstadoJefe.CambioDeFase) return;
        if (soloRecibeDanoEnCastigo && !Expuesto) return;

        bool quebrado = Estado == EstadoJefe.Quebrado;
        if (quebrado) cantidad *= danoQuebrado;
        else if (Expuesto) cantidad *= danoExpuesto;
        Vida = Mathf.Max(0f, Vida - cantidad);
        OnVidaJefeCambiada?.Invoke(this, VidaNormalizada);
        // Golpes seguidos (Pulso cada 0,3 s) no se amontonan.
        if (Time.time >= siguienteSonidoGolpe)
        {
            ReproducirSonido(sonidoGolpeRecibido);
            siguienteSonidoGolpe = Time.time + 0.15f;
        }
        Destello(colorDano, 0.1f);

        if (Vida <= 0f)
        {
            Derrotar();
            return;
        }

        // El cambio de fase se aplica al terminar el ataque en curso.
        for (int i = fases.Length - 1; i > FaseActual; i--)
        {
            if (VidaNormalizada <= fases[i].empiezaConVida)
            {
                faseSiguiente = i;
                break;
            }
        }

        if (usaPostura && !quebrado)
        {
            postura = Postura + cantidad;
            ultimoGolpePostura = Time.time;
            if (postura >= posturaMaxima) Quebrar();
        }
    }

    // Postura llena: corta el ataque en curso y queda quebrado tiempoQuebrado segundos (expuesto,
    // recibe danoQuebrado veces el dano). Despues vuelve al ciclo con la postura vacia; si la vida
    // cruzo un umbral, cambia de fase.
    public void Quebrar()
    {
        if (Estado == EstadoJefe.Inactivo || Estado == EstadoJefe.Derrotado || Estado == EstadoJefe.CambioDeFase || Estado == EstadoJefe.Quebrado) return;

        DetenerCombate();
        Estado = EstadoJefe.Quebrado;
        quebradoProgreso = 0f;
        PonerColor(ColorDeEstado());
        ReproducirSonido(sonidoQuebrado);
        Debug.Log("[JefeBase] " + nombreJefe + " quebrado " + tiempoQuebrado + " s.");
        quebranto = StartCoroutine(Quebranto());
    }

    IEnumerator Quebranto()
    {
        float t = 0f;
        while (t < tiempoQuebrado)
        {
            quebradoProgreso = Mathf.Clamp01(t / Mathf.Max(tiempoQuebrado, 0.01f));
            yield return null;
            t += LocalTime.Delta(Posicion);
        }
        quebranto = null;
        postura = 0f;
        quebradoProgreso = 0f;
        Estado = EstadoJefe.Esperando;
        PonerColor(ColorDeEstado());
        combate = StartCoroutine(Combate(0f));
    }

    // ---------------------------------------------------------------- ciclo

    IEnumerator Combate(float pausaInicial)
    {
        if (pausaInicial > 0f) yield return PausaEntreAtaques(pausaInicial);   // en 3D ya va hacia el jugador

        while (Estado != EstadoJefe.Derrotado)
        {
            if (faseSiguiente > FaseActual)
                yield return CambiarDeFase();

            FaseJefe fase = fases[FaseActual];
            AtaqueBase ataque = ElegirAtaque(fase);
            if (ataque == null)
            {
                yield return null;
                continue;
            }

            Estado = EstadoJefe.Atacando;
            ataqueEnCurso = ataque;
            yield return ataque.Ejecutar(this, Objetivo);
            ataqueEnCurso = null;

            Estado = EstadoJefe.Castigo;
            PonerColor(ColorDeEstado());
            yield return Esperar(ataque.ventanaCastigo);

            Estado = EstadoJefe.Esperando;
            PonerColor(ColorDeEstado());
            yield return PausaEntreAtaques(fase.pausaEntreAtaques);
        }
    }

    // En los niveles 3D, un jefe con PersecucionJefe camina hacia el jugador durante la pausa.
    IEnumerator PausaEntreAtaques(float segundos)
    {
        var persecucion = GetComponent<PersecucionJefe>();
        if (persecucion != null && persecucion.enabled && !Es2_5D)
            yield return persecucion.Acercarse(this, segundos);
        else
            yield return Esperar(segundos);
    }

    IEnumerator CambiarDeFase()
    {
        Estado = EstadoJefe.CambioDeFase;
        FaseActual = faseSiguiente;
        faseSiguiente = -1;
        indiceAtaque = 0;
        OnFaseCambiada?.Invoke(this, FaseActual);
        Debug.Log("[JefeBase] " + nombreJefe + " pasa a " + fases[FaseActual].nombre);
        ReproducirSonido(sonidoCambioFase);
        if (musica != null) musica.Fase2(FaseActual > 0);

        Destello(colorDano, tiempoCambioDeFase);
        yield return Esperar(tiempoCambioDeFase);
        Estado = EstadoJefe.Esperando;
    }

    AtaqueBase ElegirAtaque(FaseJefe fase)
    {
        if (fase.ataques == null) return null;

        var validos = new List<AtaqueBase>();
        foreach (AtaqueBase a in fase.ataques)
            if (a != null && a.enabled) validos.Add(a);
        if (validos.Count == 0) return null;

        AtaqueBase elegido;
        if (fase.ordenAleatorio)
        {
            // Aleatorio, pero sin repetir el mismo ataque dos veces seguidas.
            elegido = validos[UnityEngine.Random.Range(0, validos.Count)];
            if (validos.Count > 1 && elegido == ultimoAtaque)
                elegido = validos[(validos.IndexOf(elegido) + UnityEngine.Random.Range(1, validos.Count)) % validos.Count];
        }
        else
        {
            elegido = validos[indiceAtaque % validos.Count];
            indiceAtaque++;
        }

        ultimoAtaque = elegido;
        return elegido;
    }

    void Derrotar()
    {
        DetenerCombate();
        BorrarProyectiles();        // los que siguen en el aire no deben golpear al jugador tras la victoria
        Estado = EstadoJefe.Derrotado;
        PonerColor(colorBase);
        ReproducirSonido(sonidoDerrota);
        if (ambiente != null) ambiente.Sonar(false);
        if (musica != null) musica.Sonar(false);
        Debug.Log("[JefeBase] " + nombreJefe + " derrotado (OnBossDefeated).");
        GameEvents.RaiseBossDefeated();
        Invoke(nameof(Ocultar), tiempoOcultarAlMorir);
    }

    void Ocultar()
    {
        gameObject.SetActive(false);
    }

    void DetenerCombate()
    {
        // Parar la corrutina principal tambien para el ataque que esta dentro de ella.
        if (combate != null) StopCoroutine(combate);
        combate = null;
        if (ataqueEnCurso != null) ataqueEnCurso.Detener();
        ataqueEnCurso = null;
        if (destello != null) StopCoroutine(destello);
        destello = null;
        if (aturdimiento != null) StopCoroutine(aturdimiento);
        aturdimiento = null;
        if (quebranto != null) StopCoroutine(quebranto);
        quebranto = null;
    }

    // ---------------------------------------------------------------- ayudas para los ataques

    // Quita la componente Z en 2.5D.
    public Vector3 Plano(Vector3 v)
    {
        if (Es2_5D) v.z = 0f;
        return v;
    }

    // Mueve el jefe (Rigidbody cinematico). Llamar desde FixedUpdate o tras WaitForFixedUpdate.
    public void MoverA(Vector3 posicion)
    {
        if (Es2_5D) posicion.z = posicionInicial.z;
        rb.MovePosition(posicion);
    }

    public bool JugadorDentroDe(float radio)
    {
        return Objetivo != null && Vector3.Distance(Objetivo.position, rb.position) <= radio;
    }

    public void ReproducirSonido(AudioClip clip)
    {
        if (clip == null) return;
        if (fuenteAudio != null) fuenteAudio.PlayOneShot(clip, SonidosI2.Volumen);
        else SonidosI2.Reproducir(clip, Posicion, 1f, 0f);
    }

    // ---------------------------------------------------------------- sonido

    public string ClaveSonido => string.IsNullOrEmpty(claveSonido) ? SonidosI2.Clave(GetType().Name) : claveSonido;

    /// <summary>Clip "clave_que" de la carpeta (p. ej. SonidoPropio("niebla") -> chiyou_niebla).</summary>
    public AudioClip SonidoPropio(string que) => SonidosI2.Clip(ClaveSonido + "_" + que);

    public SonidoBucle Ambiente => ambiente;
    public MusicaJefe Musica => musica;

    // Los campos vacios toman el sonido de la carpeta; el ambiente queda listo (en silencio) en un hijo.
    void CargarSonidos()
    {
        if (sonidoGolpeRecibido == null) sonidoGolpeRecibido = SonidoPropio("golpe_recibido");
        if (sonidoDerrota == null) sonidoDerrota = SonidoPropio("derrota");
        if (sonidoActivacion == null) sonidoActivacion = SonidoPropio("rugido");
        if (sonidoCambioFase == null) sonidoCambioFase = SonidoPropio("cambio_fase");
        if (sonidoQuebrado == null) sonidoQuebrado = SonidoPropio("quebrado");
        if (ambienteArena == null) ambienteArena = SonidoPropio("ambiente");
        if (ambienteArena != null && ambiente == null) ambiente = SonidoBucle.Crear(transform, ambienteArena, volumenAmbiente, 2f);
        if (musicaFase1 == null) musicaFase1 = SonidoPropio("musica");
        if (musicaFase2 == null) musicaFase2 = SonidoPropio("musica_fase2");
        if (musicaFase1 != null && musica == null) musica = MusicaJefe.Crear(this, ClaveSonido, musicaFase1, musicaFase2, volumenMusica);
    }

    // Cambia el color del cuerpo un momento (anuncio de ataque, golpe recibido...).
    public void Destello(Color color, float segundos)
    {
        if (cuerpo == null) return;
        if (destello != null) StopCoroutine(destello);
        destello = StartCoroutine(DestelloRutina(color, segundos));
    }

    IEnumerator DestelloRutina(Color color, float segundos)
    {
        PonerColor(color);
        yield return Esperar(segundos);
        PonerColor(ColorDeEstado());
        destello = null;
    }

    Color ColorDeEstado()
    {
        return Expuesto ? colorExpuesto : colorBase;
    }

    void PonerColor(Color c)
    {
        if (cuerpo != null) cuerpo.material.color = c;
    }
}
