using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Comportamiento del ojo de tinta del nivel 8 (va en la cápsula Observador; OjoTinta mueve la gota y el globo):
    /// patrulla deslizándose junto a la estantería, gira al llegar a cada extremo y barre el pasillo con la mirada.
    /// Si su Observador ve al robot se detiene, se vuelve hacia él, se hincha y le escupe un chorro de tinta
    /// como los de El Olvido (Jefes.ProyectilJefe vestido con TintaAtaques: estela, salpicadura y mancha; golpea al
    /// jugador y el Escudo espejo los devuelve). Recibe daño (IDamageable) y la Onda de eco
    /// lo aturde (IStunnable); al morir se encoge y deja de vigilar.
    /// Su visión (un trigger grande) se saca del cuerpo al empezar y lo sigue en LateUpdate: si colgara de él, el Pulso
    /// lo "golpearía" al tocar la visión (ChipDamage busca IDamageable en los padres), como en EnemigoHumano.
    /// </summary>
    public class OjoTintaEnemigo : MonoBehaviour, IDamageable, IStunnable
    {
        public enum Estado { Patrulla, Gira, Carga, Espera, Aturdido, Muerto }

        public Observador observador;
        public OjoTinta ojo;
        [Tooltip("Modelo (hijo Personaje): se hincha al cargar y se encoge al morir.")]
        public Transform personaje;

        [Header("Patrulla")]
        public float rangoPatrulla = 3f;
        public float velocidadPatrulla = 0.9f;
        public float velocidadGiro = 200f;
        [Tooltip("Grados que la mirada barre a cada lado mientras patrulla.")]
        public float barrido = 28f;
        public float periodoBarrido = 5f;
        [Tooltip("Cada ojo varía al empezar su ritmo, giros, alturas y mirada en este tanto por uno (0 = todos iguales).")]
        [Range(0f, 0.5f)] public float variacion = 0.3f;
        [Tooltip("Metros por delante a los que mira el suelo del pasillo mientras patrulla.")]
        public float miraAdelante = 3.5f;
        [Tooltip("Sube y baja mientras patrulla (metros).")]
        public float vaiven = 0.5f;

        [Header("Ataque")]
        public float carga = 0.7f;
        public float espera = 2.2f;
        [Tooltip("Segundos que sigue alerta después de perder al robot.")]
        public float memoria = 1.5f;
        public float velocidadGota = 8f;
        public float tamanoGota = 0.45f;
        public float danoReflejado = 2f;
        public Color colorTinta = new Color(0.05f, 0.03f, 0.08f);
        public Color brilloTinta = new Color(0.45f, 0.15f, 0.8f);
        [Tooltip("Chorros por ráfaga y segundos entre ellos.")]
        public int rafaga = 1;
        public float entreChorros = 0.18f;
        [Tooltip("Efectos de tinta de El Olvido (si está vacío, busca el de la escena).")]
        public Jefes.TintaAtaques efectos;

        [Header("Vida")]
        public float vidaMaxima = 2f;

        public Estado EstadoActual { get; private set; } = Estado.Patrulla;
        public float Vida { get; private set; }
        public int Sentido => sentido;
        public Jefes.ProyectilJefe UltimaGota { get; private set; }

        Vector3 origen, escalaPersonaje;
        Quaternion visionBase;
        Vector3 offsetVision;              // posición de la visión en el espacio local del cuerpo
        Transform vision, jugador;
        int sentido = -1;                  // -1: patrulla hacia -X (mirando hacia donde llega el robot)
        float reloj, fase, ultimaVezVisto = -99f, buscarJugador, aturdidoHasta, pausaGiro, faseVaiven, ritmoVaiven, alturaBase, ritmoMirarArriba;
        int restantes;

        void Awake()
        {
            Vida = vidaMaxima;
            origen = transform.position;
            fase = Random.value * 10f;
            // que no vayan al compás: cada ojo con su rango, velocidad, giro, barrido y punto de partida
            float v = variacion;
            rangoPatrulla *= Random.Range(1f - v, 1f + v);
            velocidadPatrulla *= Random.Range(1f - v, 1f + v);
            velocidadGiro *= Random.Range(1f - v, 1f + v);
            periodoBarrido *= Random.Range(1f - v, 1f + v);
            barrido *= Random.Range(1f - v, 1f + v);
            miraAdelante *= Random.Range(1f - v, 1f + v);
            if (Random.value < 0.5f) sentido = 1;
            origen.x -= sentido * Random.Range(-0.6f, 0.6f) * rangoPatrulla;          // no empieza en el centro de su tramo
            alturaBase = origen.y;
            faseVaiven = Random.value * Mathf.PI * 2f;
            ritmoVaiven = Random.Range(0.25f, 0.45f);
            ritmoMirarArriba = Random.Range(0.22f, 0.38f);
            vaiven *= Random.Range(0.6f, 1.4f);
            if (observador != null)
            {
                vision = observador.transform;
                visionBase = Quaternion.Inverse(transform.rotation) * vision.rotation;
                offsetVision = transform.InverseTransformPoint(vision.position);
                observador.cuerpo = transform;                      // su propio cuerpo no le tapa la vista
                if (Application.isPlaying) vision.SetParent(transform.parent, true);
            }
            if (personaje != null) escalaPersonaje = personaje.localScale;
            if (efectos == null) efectos = FindFirstObjectByType<Jefes.TintaAtaques>();
        }

        void Update()
        {
            if (EstadoActual == Estado.Muerto) { Morir(Time.deltaTime); return; }
            float dt = LocalTime.Delta(transform.position);
            reloj += dt;
            bool viendo = observador != null && observador.ViendoAlJugador && BuscarJugador();
            if (viendo) ultimaVezVisto = Time.time;
            bool alerta = Time.time - ultimaVezVisto < memoria && jugador != null;

            switch (EstadoActual)
            {
                case Estado.Patrulla:
                    if (viendo) { Atacar(jugador); break; }
                    Patrullar(dt);
                    break;
                case Estado.Gira:
                    if (viendo) { Atacar(jugador); break; }
                    MirarPasillo(Vector3.right * sentido);
                    if (GirarHacia(RotacionMirando(Vector3.right * sentido), dt) && reloj >= pausaGiro) Cambiar(Estado.Patrulla);
                    break;
                case Estado.Carga:
                    MirarA(jugador, dt);
                    Hinchar(Mathf.Clamp01(reloj / carga));
                    if (reloj >= carga) { Disparar(); restantes = rafaga - 1; Cambiar(Estado.Espera); }
                    break;
                case Estado.Espera:
                    MirarA(jugador, dt);
                    Hinchar(1f - Mathf.Clamp01(reloj / (0.25f + entreChorros * (rafaga - 1))));
                    if (restantes > 0 && reloj >= entreChorros * (rafaga - restantes)) { Disparar(); restantes--; }
                    if (reloj >= espera) Cambiar(alerta ? Estado.Carga : Estado.Gira);
                    break;
                case Estado.Aturdido:
                    Hinchar(0f);
                    if (Time.time >= aturdidoHasta) Cambiar(Estado.Gira);
                    break;
            }
            if (vision != null && (EstadoActual == Estado.Carga || EstadoActual == Estado.Espera) && jugador != null)
                vision.rotation = Quaternion.Slerp(vision.rotation, Quaternion.LookRotation(jugador.position - vision.position), 1f - Mathf.Exp(-8f * dt));   // no lo pierde de vista
            else if (vision != null && EstadoActual == Estado.Aturdido)
                vision.rotation = Quaternion.Slerp(vision.rotation, transform.rotation * visionBase, 1f - Mathf.Exp(-6f * dt));
        }

        // La visión va suelta (ver la nota de arriba): sigue al cuerpo después de que este se mueva.
        void LateUpdate()
        {
            if (vision != null && vision.parent != transform) vision.position = transform.TransformPoint(offsetVision);
        }

        void OnDestroy()
        {
            if (vision != null && vision.parent != transform) Destroy(vision.gameObject);
        }

        void Cambiar(Estado e) { EstadoActual = e; reloj = 0f; }

        // Se desliza a lo largo de X entre origen ± rango; al llegar al extremo o a un obstáculo da media vuelta.
        void Patrullar(float dt)
        {
            Vector3 dir = Vector3.right * sentido;
            float meta = origen.x + sentido * rangoPatrulla;
            bool llego = sentido < 0 ? transform.position.x <= meta : transform.position.x >= meta;
            if (llego || !Libre(dir)) { sentido = -sentido; pausaGiro = Random.Range(0.2f, 1.4f); Cambiar(Estado.Gira); return; }
            GirarHacia(RotacionMirando(dir), dt);
            Vector3 p = transform.position + dir * velocidadPatrulla * dt;
            p.y = alturaBase + Mathf.Sin((Time.time * ritmoVaiven) * Mathf.PI * 2f + faseVaiven) * vaiven;   // sube y baja a su ritmo
            transform.position = p;
            MirarPasillo(dir);
        }

        // La mirada baja hacia el suelo del pasillo, un poco por delante, y barre a los lados: lo ve aunque pase por debajo.
        // De vez en cuando levanta la vista (a las páginas que vuelan y a lo alto de las estanterías), cada ojo a su ritmo.
        void MirarPasillo(Vector3 dir)
        {
            if (vision == null) return;
            float t = (Time.time + fase) * Mathf.PI * 2f / periodoBarrido;
            float arriba = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(Time.time * ritmoMirarArriba + fase * 1.7f) * 2.2f - 1.2f));
            Vector3 suelo = new Vector3(transform.position.x + dir.x * miraAdelante, Mathf.Min(origen.y - 4.5f, 0.8f), 0f);
            suelo.y = Mathf.Lerp(suelo.y, transform.position.y + 3.5f, arriba);
            Vector3 mirar = suelo - vision.position;
            if (mirar.sqrMagnitude < 0.01f) return;
            vision.rotation = Quaternion.AngleAxis(Mathf.Sin(t) * barrido, Vector3.up) * Quaternion.LookRotation(mirar)
                              * Quaternion.Euler(Mathf.Sin(t * 0.5f + fase) * 8f, 0f, 0f);
        }

        // El modelo y la visión miran hacia -X local: esta rotación pone ese frente en 'dir'.
        static Quaternion RotacionMirando(Vector3 dir) => Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 0f);

        bool GirarHacia(Quaternion meta, float dt)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, meta, velocidadGiro * dt);
            return Quaternion.Angle(transform.rotation, meta) < 1f;
        }

        void MirarA(Transform objetivo, float dt)
        {
            if (objetivo == null) return;
            Vector3 d = objetivo.position - transform.position;
            d.y = 0f;                                          // el cuerpo solo gira en horizontal (las gotas siguen colgando); el iris baja la mirada
            if (d.sqrMagnitude > 0.01f) GirarHacia(RotacionMirando(d.normalized), dt);
        }

        bool Libre(Vector3 dir)
        {
            foreach (RaycastHit h in Physics.RaycastAll(transform.position, dir, 0.9f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(transform)) return false;
            return true;
        }

        void Hinchar(float s)
        {
            if (personaje != null) personaje.localScale = escalaPersonaje * (1f + 0.18f * s * s);
        }

        /// <summary>Empieza a cargar una gota contra el objetivo (lo usa la visión; público para las pruebas).</summary>
        public void Atacar(Transform objetivo)
        {
            if (EstadoActual == Estado.Muerto || EstadoActual == Estado.Aturdido) return;
            jugador = objetivo;
            ultimaVezVisto = Time.time;
            Cambiar(Estado.Carga);
        }

        /// <summary>Escupe una gota de tinta hacia el robot (o hacia su frente si no lo tiene).</summary>
        public Jefes.ProyectilJefe Disparar()
        {
            Vector3 centro = ojo != null && ojo.globo != null ? ojo.globo.position : transform.position;
            Vector3 dir = jugador != null ? (jugador.position + Vector3.up * 0.3f - centro).normalized : transform.rotation * Vector3.left;
            if (restantes > 0) dir = Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(-4f, 4f), 0f) * dir;   // la ráfaga se abre un poco
            Vector3 desde = centro + dir * 0.85f;               // fuera de su propia cápsula
            var gota = Jefes.ProyectilJefe.Crear(desde, dir * velocidadGota, tamanoGota, colorTinta, false, danoReflejado);
            gota.name = "GotaTinta";
            if (efectos != null) efectos.Vestir(gota, Jefes.TintaAtaques.Tipo.Chorro, brilloTinta);   // chorro de El Olvido
            else
            {
                var r = gota.GetComponent<Renderer>();
                if (r != null) r.material.SetColor("_EmissionColor", brilloTinta);
            }
            UltimaGota = gota;
            return gota;
        }

        public void TakeDamage(float amount)
        {
            if (EstadoActual == Estado.Muerto) return;
            Vida -= amount;
            if (Vida > 0f) return;
            Cambiar(Estado.Muerto);
            if (observador != null) observador.gameObject.SetActive(false);   // deja de vigilar y de subir la anomalía
            if (ojo != null) ojo.enabled = false;
            foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
        }

        public void Stun(float seconds)
        {
            if (EstadoActual == Estado.Muerto) return;
            aturdidoHasta = Time.time + seconds;
            Cambiar(Estado.Aturdido);
        }

        void Morir(float dt)
        {
            reloj += dt;
            if (personaje != null) personaje.localScale = escalaPersonaje * Mathf.Max(0f, 1f - reloj / 0.8f);
            transform.position += Vector3.down * dt * 0.6f;
            if (reloj > 0.8f) gameObject.SetActive(false);
        }

        bool BuscarJugador()
        {
            if (jugador != null) return true;
            if (Time.time < buscarJugador) return false;
            buscarJugador = Time.time + 1f;
            var g = GameObject.FindWithTag("Player");
            jugador = g != null ? g.transform : null;
            return jugador != null;
        }
    }
}
