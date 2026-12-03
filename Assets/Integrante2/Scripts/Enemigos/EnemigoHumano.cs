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

    public Estado EstadoActual { get; private set; } = Estado.Patrulla;
    public float Vida { get; private set; }
    public bool Muerto => EstadoActual == Estado.Muerto;
    public int Mirada { get; private set; } = -1;          // -1 = hacia -X (el lado del que llega el jugador)
    // Tramo que patrulla (X del pivote): se calcula la primera vez que patrulla, con la fisica ya lista.
    public float LimiteIzq { get; private set; }
    public float LimiteDer { get; private set; }
    public bool LimitesListos { get; private set; }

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
        if (Vida <= 0f) { Morir(); return; }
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
        if (visual != null) { visual.Patrullar(false); visual.Caer(); visual.enabled = false; }
        if (vision != null) vision.gameObject.SetActive(false);   // ya no vigila (ni sube la anomalia)
        if (cuerpo != null) cuerpo.enabled = false;
        gameObject.tag = "Untagged";                               // TargetLock deja de fijarlo
        Destroy(gameObject, tiempoCuerpo);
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
        reloj += dt;

        if (observador != null && observador.ViendoAlJugador) ultimaVezVisto = Time.time;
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
                if (tipo != TipoEnemigo.Arquero) Acercarse(dt);
                else Caminar(0, 0f);                                     // el arquero no deja su puesto: dispara
                break;

            default:                                                     // Patrulla
                if (hostil) { Cambiar(Estado.Persigue); break; }
                Patrullar(dt);
                break;
        }
    }

    void LateUpdate()
    {
        if (vision == null) return;
        vision.position = transform.position + new Vector3(offsetVision.x * -Mirada, offsetVision.y, offsetVision.z);
        vision.rotation = Quaternion.LookRotation(new Vector3(Mirada, 0f, 0f));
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
        if (tipo == TipoEnemigo.Lancero)
            return Mathf.Abs(d.x) <= alcance && Mathf.Abs(d.y) <= 1.6f;
        return d.magnitude <= alcance && Mathf.Abs(d.y) <= 8f && LineaLibre(Mano(), jugador.position);
    }

    // Busca el muro o el borde a cada lado (mismas comprobaciones que al caminar) y deja un margen.
    public void CalcularLimites()
    {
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
        LimitesListos = true;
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
        if (jugador != null) MirarHacia(jugador.position.x > transform.position.x ? 1 : -1);
    }

    void MirarHacia(int s) { if (s != Mirada) Mirar(s); }

    void Mirar(int s)
    {
        Mirada = s >= 0 ? 1 : -1;
        if (personaje != null) personaje.rotation = Mirada < 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
    }

    // Suelo delante (no cae de la plataforma) y nada solido a la altura de las rodillas.
    bool HaySuelo(int s) => HaySuelo(s, transform.position.x);

    // Igual, pero como si el pivote estuviera en x (para explorar el tramo sin moverse).
    bool HaySuelo(int s, float x)
    {
        Vector3 pies = new Vector3(x, transform.position.y + piesY, transform.position.z);
        Vector3 delante = pies + new Vector3(s * 0.6f, 0f, 0f);
        bool suelo = false;
        foreach (RaycastHit h in Physics.RaycastAll(delante + Vector3.up * 0.3f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            if (!EsMio(h.collider) && !DanoJugador.EsJugador(h.collider)) { suelo = true; break; }
        if (!suelo) return false;
        foreach (RaycastHit h in Physics.RaycastAll(pies + Vector3.up * 0.6f, new Vector3(s, 0f, 0f), 0.7f, ~0, QueryTriggerInteraction.Ignore))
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
    Vector3 Mano() => transform.position + new Vector3(Mirada * 0.55f, piesY + 1.45f, 0f);

    // ------------------------------------------------------------------ ataques
    // Lanza: caja delante del guardia, del pecho a la punta.
    void Estocada()
    {
        Vector3 centro = transform.position + new Vector3(Mirada * (0.3f + alcance) * 0.5f, piesY + 1.2f, 0f);
        Vector3 medio = new Vector3((alcance + 0.3f) * 0.5f, 0.9f, 1.2f);
        foreach (Collider c in Physics.OverlapBox(centro, medio, Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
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
        Vector3 hacia = jugador != null ? jugador.position : desde + new Vector3(Mirada, 0f, 0f);
        Vector3 dir = hacia - desde;
        dir.z = 0f;                                        // 2.5D
        if (dir.sqrMagnitude < 0.01f) dir = new Vector3(Mirada, 0f, 0f);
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
