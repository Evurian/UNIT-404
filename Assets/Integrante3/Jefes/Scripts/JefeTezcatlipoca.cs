using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Tezcatlipoca (jefe 6, GDD §8.6), en la cima del Templo Mayor.
    /// Fase 1: rayos de humo desde su espejo y garras de jaguar. Fase 2: se transforma en jaguar y embiste por la
    /// arena. Fase 3: vuelve a guerrero y coloca espejos de obsidiana que hacen rebotar sus rayos hacia el jugador;
    /// romper los espejos le quita vida y acorta la fase. Ventana de castigo: mientras su espejo humea para
    /// recargar queda inmóvil.
    /// </summary>
    public class JefeTezcatlipoca : JefeBase
    {
        [Header("Tezcatlipoca")]
        public GameObject modeloGuerrero;
        public GameObject modeloJaguar;
        public Animator animadorGuerrero;
        public Animator animadorJaguar;
        public float velocidadRayo = 11f;
        public float velocidadEmbestida = 13f;
        [Tooltip("El jaguar rodea al robot a esta velocidad antes de cada embestida.")]
        public float velocidadAcecho = 6f;
        public float acechoMinimo = 0.9f, acechoMaximo = 1.6f;
        public float recarga = 2.5f;
        [Tooltip("Espejos por tanda en la fase 3 (al azar entre los dos).")]
        public int espejosMinimo = 3, espejosMaximo = 5;
        [Tooltip("Separación mínima entre espejos y con el jefe; con el robot, la mitad.")]
        public float separacionEspejos = 4f;

        static readonly Color Humo = new Color(0.35f, 0.15f, 0.5f);

        bool jaguar;
        public int EmbestidasHechas { get; private set; }
        public Vector3 UltimoObjetivo { get; private set; }
        public bool Acechando { get; private set; }
        public Vector3 UltimoRayoDesde { get; private set; }
        public int ZarpazosHechos { get; private set; }
        readonly List<EspejoRebote> espejos = new List<EspejoRebote>();
        HumoTezcatlipoca humo;

        protected override string Prefijo => jaguar ? "JAG_" : "TZC_";

        protected override void Awake()
        {
            base.Awake();
            humo = GetComponent<HumoTezcatlipoca>();
            Forma(false);
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 2) { yield return TurnoJaguar(); yield break; }
            if (jaguar) yield return Transformar(false);
            espejos.RemoveAll(e => e == null);
            if (fase == 3 && espejos.Count == 0) yield return ColocarEspejos();   // también si el robot los rompió todos

            yield return RayosDeHumo(fase == 3 ? 4 : 3, fase == 3);
            yield return Esperar(0.6f);
            yield return Garras();
            yield return Recarga("Recarga");                        // el espejo humea: inmóvil
        }

        IEnumerator RayosDeHumo(int n, bool aEspejos)
        {
            for (int i = 0; i < n; i++)
            {
                MirarJugador();
                Animar("RayoHumo");
                if (humo != null) humo.Cargar(0.5f);
                yield return Esperar(0.5f);                          // anuncio: alza el espejo, que brilla y junta humo
                // sale de su espejo (el de la espinilla), no del pecho
                Vector3 desde = humo != null ? humo.PuntoEspejo + transform.forward * 0.3f * Escala : transform.position + (Vector3.up * 1.6f + transform.forward * 0.8f) * Escala;
                espejos.RemoveAll(e => e == null);
                Vector3 objetivo = aEspejos && espejos.Count > 0 ? espejos[i % espejos.Count].transform.position : PosJugador + Vector3.up * 0.5f;
                var rayo = Proyectil(desde, (objetivo - desde).normalized * velocidadRayo, 0.5f, Humo);
                Sonar("tezca_rayo_humo");
                if (humo != null) humo.Rayo(rayo.transform);
                UltimoRayoDesde = desde;
                yield return Esperar(0.4f);
            }
        }

        IEnumerator Garras()
        {
            MirarJugador();
            Animar("Garras");
            yield return Esperar(0.3f);
            // acomete hasta quedar a un brazo del robot (5 m como mucho a escala 1) y lanza el zarpazo
            Vector3 robot = new Vector3(PosJugador.x, transform.position.y, PosJugador.z);
            float brazo = 1.6f * Escala;
            float hasta = Mathf.Min(5f * Mathf.Sqrt(Escala), Mathf.Max(0f, Vector3.Distance(transform.position, robot) - brazo));
            Vector3 destino = DentroDeArena(Vector3.MoveTowards(transform.position, robot, hasta));
            yield return Carga(destino, 10f);
            MirarJugador();
            ZarpazosHechos++;
            Sonar("tezca_garras");
            if (humo != null) humo.Garras(transform.position + (Vector3.up * 1.3f + transform.forward * 1.2f) * Escala, transform.rotation);
            Vector3 d = PosJugador - transform.position; d.y = 0f;
            if (d.magnitude < brazo + 1.2f && Vector3.Dot(transform.forward, d.normalized) > 0.2f) EmpujarAlTocar();   // arco al frente
            yield return Esperar(0.5f);
        }

        IEnumerator TurnoJaguar()
        {
            if (!jaguar) yield return Transformar(true);
            for (int i = 0; i < 3; i++)
            {
                yield return Acechar(Random.Range(acechoMinimo, acechoMaximo));
                MirarJugador();
                Animar("Reposo");
                yield return Esperar(0.5f);                          // anuncio: se agazapa
                Animar("Embestida");
                Sonar("tezca_rugido");
                // hacia donde va a estar el robot, no hacia donde estaba
                Vector3 objetivo = PosJugador;
                var rb = jugador != null ? jugador.GetComponent<Rigidbody>() : null;
                if (rb != null && !rb.isKinematic)
                {
                    Vector3 v = rb.linearVelocity; v.y = 0f;
                    float llegada = Vector3.Distance(transform.position, objetivo) / velocidadEmbestida;
                    objetivo += v * Mathf.Min(llegada, 0.8f);
                }
                UltimoObjetivo = objetivo;
                EmbestidasHechas++;
                Vector3 dir = new Vector3(objetivo.x - transform.position.x, 0f, objetivo.z - transform.position.z).normalized;
                if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
                Vector3 llano = new Vector3(objetivo.x, transform.position.y, objetivo.z);
                Vector3 destino = DentroDeArena(llano + dir * 4f);         // lo atraviesa y frena un poco más allá
                yield return Carga(destino, velocidadEmbestida);
                Animar("Zarpazo");
                Sonar("tezca_garras", 0.8f);
                yield return Esperar(0.5f);
            }
            yield return Recarga("Reposo");                         // jadea tras las embestidas y su espejo humea
        }

        /// <summary>El jaguar corre en círculo alrededor del robot, mirando hacia donde va; en un borde da la vuelta.</summary>
        IEnumerator Acechar(float segundos)
        {
            Animar("Correr");
            float sentido = Random.value < 0.5f ? -1f : 1f, radio = Alcance(Random.Range(5.5f, 7f));
            // lejos (al empezar la fase o tras una embestida larga): primero se acerca corriendo
            for (float t = 0f; t < 3f; t += LocalTime.Delta(transform.position))
            {
                Vector3 p = transform.position, robot = new Vector3(PosJugador.x, p.y, PosJugador.z);
                if ((robot - p).magnitude <= radio + 1f) break;
                Vector3 paso = Vector3.MoveTowards(p, robot, velocidadAcecho * 1.7f * LocalTime.Delta(p));
                float y = SueloEn(paso);
                if (float.IsNaN(y) || Mathf.Abs(y - p.y) > pasoMaximo) break;
                paso.y = y;
                transform.position = paso;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(robot - p), 10f * LocalTime.Delta(p));
                yield return null;
            }
            Acechando = true;
            Vector3 d = transform.position - PosJugador;
            float angulo = Mathf.Atan2(d.z, d.x);
            int bloqueado = 0;
            for (float t = 0f; t < segundos;)
            {
                float dt = LocalTime.Delta(transform.position);
                t += dt;
                angulo += sentido * velocidadAcecho / radio * dt;
                Vector3 p = transform.position;
                Vector3 meta = DentroDeArena(PosJugador + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * radio);
                meta.y = p.y;
                Vector3 paso = Vector3.MoveTowards(p, meta, velocidadAcecho * dt);
                float y = SueloEn(paso);
                if (float.IsNaN(y) || Mathf.Abs(y - p.y) > pasoMaximo)
                {
                    // el círculo cae fuera (borde, escalón): la primera vez da la vuelta; si sigue sin sitio, se acerca al robot
                    if (bloqueado++ == 0) sentido = -sentido;
                    Vector3 robot = new Vector3(PosJugador.x, p.y, PosJugador.z);
                    paso = Vector3.MoveTowards(p, robot, velocidadAcecho * dt);
                    y = SueloEn(paso);
                    if (float.IsNaN(y) || Mathf.Abs(y - p.y) > pasoMaximo || (robot - p).magnitude < radio * 0.7f) { yield return null; continue; }
                }
                else bloqueado = 0;
                if (TocaAlJugador(paso)) { EmpujarAlTocar(); break; }
                paso.y = y;
                transform.position = paso;
                Vector3 mov = paso - p; mov.y = 0f;
                if (mov.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mov), 10f * dt);
                yield return null;
            }
            Acechando = false;
        }

        IEnumerator Transformar(bool aJaguar)
        {
            Animar("Transformacion");
            if (aJaguar) Sonar("tezca_transformacion"); else Sonar("tezca_rayo_humo", 0.8f);
            if (humo != null) humo.Nube();
            yield return Esperar(0.6f);
            if (humo != null) humo.Nube();                          // la nube tapa el cambio de forma
            Forma(aJaguar);
            Animar("Reposo");
            yield return Esperar(0.4f);
        }

        IEnumerator ColocarEspejos()
        {
            Animar("ColocarEspejo");
            yield return Esperar(0.8f);
            // cada tanda distinta: cuántos, dónde (separados entre sí, del jefe y del robot) y hacia dónde miran
            int n = Random.Range(espejosMinimo, espejosMaximo + 1);
            var puestos = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.zero;
                bool hueco = false;
                for (int intento = 0; intento < 40 && !hueco; intento++)
                {
                    p = new Vector3(Random.Range(arenaInicioX + 3f, arenaFinX - 3f), 0f, Random.Range(-arenaMedioZ + 1.5f, arenaMedioZ - 1.5f));
                    hueco = Lejos(p, transform.position, separacionEspejos) && Lejos(p, PosJugador, separacionEspejos * 0.5f);
                    foreach (var q in puestos) hueco &= Lejos(p, q, separacionEspejos);
                }
                if (!hueco) continue;                                // arena llena: menos espejos esta vez
                float y = SueloEn(p + Vector3.up * suelo, 3f);
                p.y = (float.IsNaN(y) ? suelo : y) + 1.6f;
                puestos.Add(p);
                var e = EspejoRebote.Crear(p, this);
                e.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
                e.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                espejos.Add(e);
                Sonar("tezca_espejo", 0.7f, puestos.Count * 0.12f);
            }
            yield return Esperar(0.5f);
        }

        // Ventana de castigo: inmóvil mientras el espejo echa mucho humo.
        IEnumerator Recarga(string estado)
        {
            if (humo != null) humo.Recargando(true);
            yield return VentanaDeCastigo(recarga, estado);
            if (humo != null) humo.Recargando(false);
        }

        static bool Lejos(Vector3 a, Vector3 b, float distancia)
        {
            a.y = b.y = 0f;
            return (a - b).sqrMagnitude >= distancia * distancia;
        }

        void Forma(bool aJaguar)
        {
            jaguar = aJaguar;
            if (modeloGuerrero != null) modeloGuerrero.SetActive(!aJaguar);
            if (modeloJaguar != null) modeloJaguar.SetActive(aJaguar);
            animator = aJaguar ? animadorJaguar : animadorGuerrero;
        }

        void Limpiar(bool volverAGuerrero = true)
        {
            foreach (var e in espejos) if (e != null) Destroy(e.gameObject);
            espejos.Clear();
            if (humo != null) humo.Recargando(false);
            Acechando = false;
            if (volverAGuerrero) Forma(false);
        }

        protected override void AlReiniciar() => Limpiar();
        // muere en la forma que tenga: el guerrero cae de rodillas (TZC_Muerte) y el jaguar de costado (JAG_Muerte)
        protected override void AlMorir() { Limpiar(false); }
    }
}
