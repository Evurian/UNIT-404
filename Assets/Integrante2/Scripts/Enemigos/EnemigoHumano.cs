using UnityEngine;

public enum TipoEnemigo { Lancero, Arquero, Sacerdote }

// Enemigo basico humano de los niveles 1 y 2 (GDD 5.6 "Enemigo: poblacion hostil"; 7.2: guardias con
// lanzas en Mesopotamia, arqueros en Egipto). Va en la capsula del Observador (la de LevelSceneBuilder),
// junto al personaje de Blender (hijo "Personaje", con ObservadorVisual) y su campo de vision (Observador).
//   - Patrulla de muro a muro: al empezar mira a cada lado hasta dar con un muro (algo solido a la altura de
//     las rodillas) o un borde (sin suelo delante) y recorre todo ese tramo, sin caerse. Persiguiendo al
//     jugador tampoco sale de el. (Con deMuroAMuro = false: rangoPatrulla a cada lado de su puesto.)
//   - Al ver a UNIT-404 se pone en alerta (sube la anomalia, como cualquier Observador) y ataca:
//       Lancero: se acerca y da una estocada (clip Ataque, golpe en el cuadro 10 = 0,33 s).
//       Arquero: le dispara flechas (ProyectilJefe: el Escudo espejo las devuelve) desde lejos.
//       Sacerdote: se acerca hasta media distancia y le lanza un hechizo con la mano (clip Ataque: empuja
//       con la mano): una esfera de luz lenta (ProyectilJefe, tambien se puede devolver).
//     Cada ataque se anuncia (GDD 5.5): pose de alerta + ojos encendidos y una pausa antes de golpear.
//   - Tiene vida (IDamageable: Pulso, Embestida...), se le puede aturdir (IStunnable, Onda de eco) y,
//     al morir, cae (clip Caida) y deja de vigilar y de chocar.
//   - En juego su tag pasa a Enemigo: chocar con el quita una vida (PlayerCollisions) y Q lo puede fijar.
//     En la escena guardada sigue siendo Observador (las pruebas de nivel del Integrante 4 lo cuentan asi).
// En los niveles 3D (LevelSettings Mode3D) se mueve en el plano: patrulla eligiendo puntos dentro de su tramo
// en X y de una franja a los lados (Z, hasta anchoPatrulla o el muro/borde), persigue al jugador en X y Z y
// se gira hacia donde va; el cono de vision mira hacia su frente (algo levantado: el robot vuela).
// El campo de vision se saca del cuerpo al empezar: es un trigger de 7 m y, si colgara del enemigo,
// el Pulso lo "golpearia" al tocar el cono (ChipDamage busca IDamageable en los padres).
[DisallowMultipleComponent]
public class EnemigoHumano : MonoBehaviour, IDamageable, IStunnable
{
    public enum Estado { Patrulla, Persigue, Anuncio, Ataca, Espera, Aturdido, Muerto }

    public TipoEnemigo tipo = TipoEnemigo.Lancero;
    public ObservadorVisual visual;
    public Observador observador;
    [Tooltip("Hijo con el modelo (mira a -X); se voltea para mirar al otro lado.")]
    public Transform personaje;

    [Header("Vida")]
    public float vidaMaxima = 3f;
    [Tooltip("Segundos que queda tendido antes de desaparecer.")]
    public float tiempoCuerpo = 4f;

    [Header("Movimiento")]
    [Tooltip("Recorre todo el tramo que puede pisar: de muro (o borde) a muro.")]
    public bool deMuroAMuro = true;
    [Tooltip("Metros que mira a cada lado buscando el muro o el borde.")]
    public float alcanceMuro = 60f;
    [Tooltip("Con deMuroAMuro y > 0: no patrulla a la izquierda de esta x (donde aparece el jugador), aunque no haya muro.")]
    public float limiteIzqMinimo = 0f;
    [Tooltip("Sin deMuroAMuro: metros a cada lado de su puesto que recorre patrullando (0 = no patrulla).")]
    public float rangoPatrulla = 3f;
    public float velocidadPatrulla = 1.1f;
    [Tooltip("3D: metros que se aparta a cada lado (Z) de su puesto, si no hay antes muro o borde.")]
    public float anchoPatrulla = 4f;
    [Tooltip("3D: grados por segundo que gira hacia donde va.")]
    public float velocidadGiro = 300f;
    [Tooltip("3D: grados que levanta el cono de vision sobre su frente.")]
    public float inclinacionVision = 12f;
    public float velocidadPersecucion = 2.2f;
    [Tooltip("Metros que se aleja de su puesto al perseguir.")]
    public float rangoPersecucion = 5f;
    [Tooltip("Segundos que sigue persiguiendo/atacando despues de perder de vista al jugador.")]
    public float memoria = 2.5f;

    [Header("Ataque")]
    [Tooltip("Lancero: largo de la estocada. Arquero: distancia maxima de disparo.")]
    public float alcance = 2.6f;
    [Tooltip("Pausa quieto en alerta antes de atacar (aviso al jugador).")]
    public float anuncio = 0.3f;
    [Tooltip("Segundos desde que empieza el clip Ataque hasta el golpe o la flecha.")]
    public float momentoGolpe = 10f / 30f;
    public float duracionAtaque = 25f / 30f;
    [Tooltip("Descanso entre ataques.")]
    public float espera = 1.2f;
    public float velocidadFlecha = 12f;

    [Header("Sonido (vacios = los de SonidosI2 segun el tipo)")]
    public AudioClip sonidoAtaque;
    public AudioClip sonidoDano;
    public AudioClip sonidoMuerte;

    [Header("Criatura invocada")]
    [Tooltip("Siempre sabe donde esta el jugador (no necesita verlo): lo usan las criaturas del ritual.")]
    public bool cazador = false;

    // Avisos para el ritual (RitualSacerdote) y las criaturas invocadas (CriaturaInvocada).
    public event System.Action<float> AlRecibirDano;
    public event System.Action AlMorir;

    public Estado EstadoActual { get; private set; } = Estado.Patrulla;
    public float Vida { get; private set; }
    public bool Muerto => EstadoActual == Estado.Muerto;
    public int Mirada { get; private set; } = -1;          // -1 = hacia -X (el lado del que llega el jugador)
    // Tramo que patrulla (X del pivote): se calcula la primera vez que patrulla, con la fisica ya lista.
    public float LimiteIzq { get; private set; }
    public float LimiteDer { get; private set; }
    public bool LimitesListos { get; private set; }
    // 3D: franja en Z que patrulla y frente (horizontal) hacia el que mira.
    public float LimiteAtras { get; private set; }
    public float LimiteDelante { get; private set; }
    public Vector3 Frente { get; private set; } = Vector3.left;
    public bool Es3D => es3D ?? (es3D = LevelSettings.Instance != null && LevelSettings.Instance.mode == FlightMode.Mode3D).Value;

    Transform jugador;
    Transform vision;
    Vector3 offsetVision;
    Rigidbody rb;
    Collider cuerpo;
    float origenX;
    float piesY;                 // altura de los pies respecto al pivote
    float reloj;                 // tiempo dentro del estado actual
    float ultimaVezVisto = -100f;
    float aturdidoHasta;
    bool golpeHecho;
    int sentidoPatrulla = -1;
    bool? es3D;
    float dtActual;
    Vector3 destino;
    bool hayDestino;
    float pausaHasta;

    // Valores por tipo (Insertar los llama; tambien se pueden ajustar en el inspector).
    public void Configurar(TipoEnemigo t)
    {
        tipo = t;
        if (t == TipoEnemigo.Lancero)
        {
            vidaMaxima = 3f; rangoPatrulla = 3f; alcance = 2.6f; anuncio = 0.3f;
            momentoGolpe = 10f / 30f; espera = 1.2f; memoria = 2.5f;
        }
        else if (t == TipoEnemigo.Arquero)
        {
            vidaMaxima = 2f; rangoPatrulla = 1f; velocidadPatrulla = 0.6f; alcance = 12f; anuncio = 0.5f;
            momentoGolpe = 6f / 30f; espera = 1.8f; memoria = 4f;
        }
        else
        {
            // camina despacio (faldas largas), anuncia mas el ataque (es magia) y el hechizo es lento
            vidaMaxima = 2f; rangoPatrulla = 2f; velocidadPatrulla = 0.8f; velocidadPersecucion = 1.6f;
            alcance = 7f; anuncio = 0.6f; momentoGolpe = 10f / 30f; espera = 2f; memoria = 3f;
            velocidadFlecha = 6f;
        }
    }

    void Awake()
    {
        Vida = vidaMaxima;
        cuerpo = GetComponent<Collider>();
        if (visual == null) visual = GetComponentInChildren<ObservadorVisual>();
        if (observador == null) observador = GetComponentInChildren<Observador>();
        if (personaje == null && visual != null) personaje = visual.transform;

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        origenX = transform.position.x;
        piesY = cuerpo != null ? cuerpo.bounds.min.y - transform.position.y : -1f;
        if (Application.isPlaying) gameObject.tag = Tags.Enemigo;

        // La vision sale del cuerpo (ver la nota de arriba) y lo sigue en LateUpdate.
        if (observador != null)
        {
            vision = observador.transform;
            offsetVision = vision.position - transform.position;
            observador.cuerpo = transform;
            vision.SetParent(transform.parent, true);
        }
        Mirar(-1);
    }

    void OnDestroy()
    {
        if (vision != null) Destroy(vision.gameObject);
    }

    // ------------------------------------------------------------------ dano
    public void TakeDamage(float cantidad)
    {
        if (Muerto || cantidad <= 0f) return;
        Vida -= cantidad;
        ultimaVezVisto = Time.time;                      // quien le pega lo encuentra
        AlRecibirDano?.Invoke(cantidad);                 // el ritual: un golpe interrumpe la ceremonia
        if (Vida <= 0f) { Morir(); return; }
        SonidosI2.Reproducir(SonidoDano, transform.position);
        if (visual != null) visual.Golpe();
        if (EstadoActual == Estado.Anuncio || EstadoActual == Estado.Ataca) Cambiar(Estado.Espera);   // el golpe interrumpe
    }

    public void Stun(float segundos)
    {
        if (Muerto) return;
        aturdidoHasta = Mathf.Max(aturdidoHasta, Time.time + segundos);
        if (visual != null) visual.Golpe();
        Cambiar(Estado.Aturdido);
    }

    void Morir()
    {
        Vida = 0f;
        Cambiar(Estado.Muerto);
        SonidosI2.Reproducir(SonidoMuerte, transform.position);
        if (visual != null) { visual.Patrullar(false); visual.Caer(); visual.enabled = false; }
        if (vision != null) vision.gameObject.SetActive(false);   // ya no vigila (ni sube la anomalia)
        if (cuerpo != null) cuerpo.enabled = false;
        gameObject.tag = "Untagged";                               // TargetLock deja de fijarlo
        Destroy(gameObject, tiempoCuerpo);
        AlMorir?.Invoke();                                         // ritual cancelado, criatura suelta fragmentos
    }

    // ------------------------------------------------------------------ comportamiento
    void Update()
    {
        if (Muerto) return;
        if (jugador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag(Tags.Player);
            if (go != null) jugador = go.transform;
        }
        float dt = LocalTime.Delta(transform.position);           // respeta el Ralenti cronal
        dtActual = dt;
        reloj += dt;

        if (cazador || (observador != null && observador.ViendoAlJugador)) ultimaVezVisto = Time.time;
        bool hostil = jugador != null && jugador.gameObject.activeInHierarchy && Time.time - ultimaVezVisto < memoria;
        if (hostil && visual != null) visual.MantenerAlerta();

        switch (EstadoActual)
        {
            case Estado.Aturdido:
                Caminar(0, 0f);
                if (Time.time >= aturdidoHasta) Cambiar(Estado.Espera);
                break;

            case Estado.Anuncio:
                Caminar(0, 0f);
                MirarAlJugador();
                if (reloj >= anuncio)
                {
                    golpeHecho = false;
                    if (visual != null) visual.Atacar();
                    Cambiar(Estado.Ataca);
                }
                break;

            case Estado.Ataca:
                if (!golpeHecho && reloj >= momentoGolpe)
                {
                    golpeHecho = true;
                    SonidosI2.Reproducir(SonidoAtaque, transform.position);
                    if (tipo == TipoEnemigo.Lancero) Estocada(); else Disparar();
                }
                if (reloj >= duracionAtaque) Cambiar(Estado.Espera);
                break;

            case Estado.Espera:
                Caminar(0, 0f);
                if (hostil) MirarAlJugador();
                if (reloj >= espera) Cambiar(hostil ? Estado.Persigue : Estado.Patrulla);
                break;

            case Estado.Persigue:
                if (!hostil) { Cambiar(Estado.Patrulla); break; }
                MirarAlJugador();
                if (PuedeAtacar()) { Caminar(0, 0f); Cambiar(Estado.Anuncio); break; }
                if (tipo != TipoEnemigo.Arquero) { if (Es3D) Acercarse3D(dt); else Acercarse(dt); }
                else Caminar(0, 0f);                                     // el arquero no deja su puesto: dispara
                break;

            default:                                                     // Patrulla
                if (hostil) { Cambiar(Estado.Persigue); break; }
                if (Es3D) Patrullar3D(dt); else Patrullar(dt);
                break;
        }
    }

    void LateUpdate()
    {
        if (vision == null) return;
        if (!Es3D)
        {
            vision.position = transform.position + new Vector3(offsetVision.x * -Mirada, offsetVision.y, offsetVision.z);
            vision.rotation = Quaternion.LookRotation(new Vector3(Mirada, 0f, 0f));
            return;
        }
        vision.position = transform.position + Giro() * offsetVision;
        vision.rotation = Quaternion.LookRotation(Frente) * Quaternion.Euler(-inclinacionVision, 0f, 0f);
    }

    void Cambiar(Estado e)
    {
        EstadoActual = e;
        reloj = 0f;
    }

    // ¿Esta el jugador a tiro?
    public bool PuedeAtacar()
    {
        if (jugador == null) return false;
        Vector3 d = jugador.position - Centro();
        if (tipo == TipoEnemigo.Lancero && Es3D)
        {
            var plano = new Vector3(d.x, 0f, d.z);
            return plano.magnitude <= alcance && Mathf.Abs(d.y) <= 1.6f && Vector3.Angle(Frente, plano) < 40f;
        }
        if (tipo == TipoEnemigo.Lancero)
            return Mathf.Abs(d.x) <= alcance && Mathf.Abs(d.y) <= 1.6f;
        return d.magnitude <= alcance && Mathf.Abs(d.y) <= 8f && LineaLibre(Mano(), jugador.position);
    }

    // Busca el muro o el borde a cada lado (mismas comprobaciones que al caminar) y deja un margen.
    public void CalcularLimites()
    {
        Physics.SyncTransforms();                        // muros o suelos recien puestos o movidos
        if (deMuroAMuro)
        {
            LimiteIzq = Explorar(-1);
            if (limiteIzqMinimo > 0f) LimiteIzq = Mathf.Max(LimiteIzq, Mathf.Min(transform.position.x, limiteIzqMinimo));
            LimiteDer = Explorar(1);
        }
        else
        {
            LimiteIzq = origenX - rangoPatrulla;
            LimiteDer = origenX + rangoPatrulla;
        }
        float z = transform.position.z;
        LimiteAtras = z - Explorar(Vector3.back, anchoPatrulla);
        LimiteDelante = z + Explorar(Vector3.forward, anchoPatrulla);
        LimitesListos = true;
    }

    // Metros que puede andar en la direccion dir (hasta max) sin muro ni borde.
    float Explorar(Vector3 dir, float max)
    {
        const float paso = 0.2f;
        for (float d = 0f; d < max; d += paso)
            if (!HaySuelo(dir, transform.position + dir * d)) return d;
        return max;
    }

    float Explorar(int s)
    {
        const float paso = 0.2f;
        float x = transform.position.x;
        for (float d = 0f; d < alcanceMuro; d += paso)
            if (!HaySuelo(s, x + s * d)) return x + s * d;   // aqui se daria la vuelta al caminar
        return x + s * alcanceMuro;
    }

    void Patrullar(float dt)
    {
        if (!LimitesListos) CalcularLimites();
        if (LimiteDer - LimiteIzq <= 0.02f) { Caminar(0, 0f); MirarHacia(-1); return; }
        float x = transform.position.x;
        if (x <= LimiteIzq) sentidoPatrulla = 1;
        else if (x >= LimiteDer) sentidoPatrulla = -1;
        if (!HaySuelo(sentidoPatrulla)) sentidoPatrulla = -sentidoPatrulla;   // algo nuevo en medio: da la vuelta
        Mirar(sentidoPatrulla);
        Caminar(sentidoPatrulla, velocidadPatrulla * dt);
    }

    // 3D: va a un punto al azar de su tramo (X) y su franja (Z), se para un momento y elige otro.
    void Patrullar3D(float dt)
    {
        if (!LimitesListos) CalcularLimites();
        // Sin velocidad de patrulla es un centinela: se queda mirando adonde mira (no gira hacia puntos
        // de patrulla que no va a alcanzar y que podian dejarle de espaldas al jugador).
        if (velocidadPatrulla <= 0f) { Caminar(0, 0f); return; }
        if (Time.time < pausaHasta) { Caminar(0, 0f); return; }
        if (!hayDestino)
        {
            destino = new Vector3(Random.Range(LimiteIzq, LimiteDer), transform.position.y, Random.Range(LimiteAtras, LimiteDelante));
            hayDestino = true;
        }
        Vector3 d = destino - transform.position;
        d.y = 0f;
        if (d.magnitude < 0.3f)
        {
            hayDestino = false;
            pausaHasta = Time.time + Random.Range(0.6f, 1.6f);
            Caminar(0, 0f);
            return;
        }
        if (!HaySuelo(d.normalized, transform.position)) { hayDestino = false; Caminar(0, 0f); return; }   // otro punto
        AvanzarHacia(d.normalized, velocidadPatrulla * dt, dt);
    }

    // 3D: hacia el jugador en X y Z, sin salir de su tramo ni de su franja.
    void Acercarse3D(float dt)
    {
        if (!LimitesListos) CalcularLimites();
        Vector3 d = jugador.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) { Caminar(0, 0f); return; }
        Vector3 dir = d.normalized;
        Vector3 nuevo = transform.position + dir * velocidadPersecucion * dt;
        bool dentro = nuevo.x >= LimiteIzq && nuevo.x <= LimiteDer && nuevo.z >= LimiteAtras && nuevo.z <= LimiteDelante;
        if (dentro && HaySuelo(dir, transform.position)) AvanzarHacia(dir, velocidadPersecucion * dt, dt);
        else { Caminar(0, 0f); Girar(dir, dt); }
    }

    // Gira hacia dir y avanza cuando ya casi mira hacia alli (no camina de lado ni de espaldas).
    void AvanzarHacia(Vector3 dir, float paso, float dt)
    {
        Girar(dir, dt);
        if (Vector3.Angle(Frente, dir) > 50f) { Caminar(0, 0f); return; }
        if (visual != null) visual.Patrullar(true);
        transform.position += dir * paso;
    }

    void Girar(Vector3 dir, float dt)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-4f) return;
        PonerFrente(Vector3.RotateTowards(Frente, dir.normalized, velocidadGiro * Mathf.Deg2Rad * dt, 0f));
    }

    void Acercarse(float dt)
    {
        int s = jugador.position.x > transform.position.x ? 1 : -1;
        float destino = transform.position.x + s * velocidadPersecucion * dt;
        if (!LimitesListos) CalcularLimites();
        bool dentro = deMuroAMuro ? destino >= LimiteIzq && destino <= LimiteDer
                                  : Mathf.Abs(destino - origenX) <= rangoPersecucion;
        if (dentro && HaySuelo(s)) Caminar(s, velocidadPersecucion * dt);
        else Caminar(0, 0f);
    }

    void Caminar(int sentido, float paso)
    {
        if (visual != null) visual.Patrullar(sentido != 0 && paso > 0f);
        if (sentido == 0 || paso <= 0f) return;
        transform.position += new Vector3(sentido * paso, 0f, 0f);   // cinematico: la fisica sigue al transform
    }

    void MirarAlJugador()
    {
        if (jugador == null) return;
        if (Es3D) Girar(jugador.position - transform.position, dtActual);
        else MirarHacia(jugador.position.x > transform.position.x ? 1 : -1);
    }

    void MirarHacia(int s) { if (s != Mirada) Mirar(s); }

    void Mirar(int s) => PonerFrente(new Vector3(s >= 0 ? 1f : -1f, 0f, 0f));

    // El modelo mira a -X con rotacion identidad.
    Quaternion Giro() => Quaternion.LookRotation(Frente) * Quaternion.Euler(0f, 90f, 0f);

    void PonerFrente(Vector3 f)
    {
        f.y = 0f;
        if (f.sqrMagnitude < 1e-6f) return;
        Frente = f.normalized;
        if (Mathf.Abs(Frente.x) > 0.01f) Mirada = Frente.x > 0f ? 1 : -1;
        if (personaje != null) personaje.rotation = Giro();
    }

    // Suelo delante (no cae de la plataforma) y nada solido a la altura de las rodillas.
    bool HaySuelo(int s) => HaySuelo(s, transform.position.x);

    // Igual, pero como si el pivote estuviera en x (para explorar el tramo sin moverse).
    bool HaySuelo(int s, float x) => HaySuelo(new Vector3(s, 0f, 0f), new Vector3(x, transform.position.y, transform.position.z));

    // Igual en cualquier direccion horizontal, con el pivote en pos.
    bool HaySuelo(Vector3 dir, Vector3 pos)
    {
        Vector3 pies = pos + Vector3.up * piesY;
        Vector3 delante = pies + dir * 0.6f;
        bool suelo = false;
        foreach (RaycastHit h in Physics.RaycastAll(delante + Vector3.up * 0.3f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            if (!EsMio(h.collider) && !DanoJugador.EsJugador(h.collider)) { suelo = true; break; }
        if (!suelo) return false;
        foreach (RaycastHit h in Physics.RaycastAll(pies + Vector3.up * 0.6f, dir, 0.7f, ~0, QueryTriggerInteraction.Ignore))
            if (!EsMio(h.collider) && !DanoJugador.EsJugador(h.collider)) return false;
        return true;
    }

    bool EsMio(Collider c) => c.transform.IsChildOf(transform);

    bool LineaLibre(Vector3 desde, Vector3 hasta)
    {
        Vector3 d = hasta - desde;
        foreach (RaycastHit h in Physics.RaycastAll(desde, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
            if (!EsMio(h.collider) && !DanoJugador.EsJugador(h.collider) && h.collider.GetComponentInParent<ProyectilJefe>() == null) return false;
        return true;
    }

    Vector3 Centro() => transform.position + Vector3.up * (piesY + 1.0f);
    Vector3 Mano() => transform.position + Frente * 0.55f + Vector3.up * (piesY + 1.45f);

    // ------------------------------------------------------------------ sonido
    public AudioClip SonidoAtaque => SonidosI2.O(sonidoAtaque,
        tipo == TipoEnemigo.Lancero ? "lancero_ataque" : tipo == TipoEnemigo.Arquero ? "arquero_disparo" : "sacerdote_hechizo");
    public AudioClip SonidoDano => SonidosI2.O(sonidoDano, "enemigo_dano");
    public AudioClip SonidoMuerte => SonidosI2.O(sonidoMuerte, "enemigo_muerte");

    // ------------------------------------------------------------------ ataques
    // Lanza: caja delante del guardia, del pecho a la punta.
    void Estocada()
    {
        Vector3 centro = transform.position + Frente * (0.3f + alcance) * 0.5f + Vector3.up * (piesY + 1.2f);
        Vector3 medio = new Vector3(1.2f, 0.9f, (alcance + 0.3f) * 0.5f);         // z = a lo largo del frente
        foreach (Collider c in Physics.OverlapBox(centro, medio, Quaternion.LookRotation(Frente), ~0, QueryTriggerInteraction.Collide))
        {
            if (!DanoJugador.EsJugador(c)) continue;
            DanoJugador.Golpear(c);
            return;
        }
    }

    // Flecha recta a donde esta el jugador al soltarla.
    public ProyectilJefe Disparar()
    {
        Vector3 desde = Mano();
        Vector3 hacia = jugador != null ? jugador.position : desde + Frente;
        Vector3 dir = hacia - desde;
        if (!Es3D) dir.z = 0f;                             // 2.5D
        if (dir.sqrMagnitude < 0.01f) dir = Frente;
        ProyectilJefe f = tipo == TipoEnemigo.Sacerdote ? CrearHechizo(desde) : CrearFlecha(desde);
        f.Lanzar(dir, velocidadFlecha, transform);
        return f;
    }

    // Hechizo del sacerdote: esfera de luz turquesa con halo y luz propia (se ve venir y se puede devolver).
    public static ProyectilJefe CrearHechizo(Vector3 posicion)
    {
        var raiz = new GameObject("Hechizo");
        raiz.tag = Tags.Enemigo;                           // PlayerCollisions: trigger Enemigo = golpe
        raiz.transform.position = posicion;
        var col = raiz.AddComponent<SphereCollider>();
        col.radius = 0.25f; col.isTrigger = true;
        Color nucleo = new Color(0.75f, 1f, 0.95f), halo = new Color(0.2f, 0.95f, 0.8f, 0.35f);
        foreach (var (tam, c) in new[] { (0.28f, nucleo), (0.55f, halo) })
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(raiz.transform, false);
            g.transform.localScale = Vector3.one * tam;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = MaterialPrueba.Transparente(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var luz = raiz.AddComponent<Light>();
        luz.type = LightType.Point; luz.color = new Color(0.3f, 1f, 0.85f); luz.range = 3f; luz.intensity = 2f;

        var p = raiz.AddComponent<ProyectilJefe>();
        p.danoReflejado = 2f;
        p.tiempoDeVida = 3f;
        return p;
    }

    public static ProyectilJefe CrearFlecha(Vector3 posicion)
    {
        var raiz = new GameObject("Flecha");
        raiz.tag = Tags.Enemigo;                           // PlayerCollisions: trigger Enemigo = golpe
        raiz.transform.position = posicion;
        var col = raiz.AddComponent<CapsuleCollider>();
        col.direction = 2; col.radius = 0.1f; col.height = 0.8f; col.isTrigger = true;

        Color madera = new Color(0.45f, 0.3f, 0.16f), punta = new Color(0.55f, 0.55f, 0.6f), pluma = new Color(0.9f, 0.85f, 0.75f);
        Pieza(raiz.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.035f, 0.38f, 0.035f), Quaternion.Euler(90f, 0f, 0f), madera);
        Pieza(raiz.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.42f), new Vector3(0.07f, 0.07f, 0.12f), Quaternion.Euler(0f, 0f, 45f), punta);
        Pieza(raiz.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.33f), new Vector3(0.012f, 0.1f, 0.14f), Quaternion.identity, pluma);
        Pieza(raiz.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.33f), new Vector3(0.1f, 0.012f, 0.14f), Quaternion.identity, pluma);

        var p = raiz.AddComponent<ProyectilJefe>();          // RequireComponent pone el Rigidbody cinematico
        p.danoReflejado = 2f;
        p.tiempoDeVida = 3f;
        return p;
    }

    static void Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Quaternion rot, Color color)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale = escala;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = MaterialPrueba.Opaco(color);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        float x0 = Application.isPlaying ? origenX : transform.position.x;
        float a = LimitesListos ? LimiteIzq : x0 - rangoPatrulla, b = LimitesListos ? LimiteDer : x0 + rangoPatrulla;
        Gizmos.DrawLine(new Vector3(a, transform.position.y, 0f), new Vector3(b, transform.position.y, 0f));
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, tipo == TipoEnemigo.Lancero ? 0.3f : alcance);
    }
}
