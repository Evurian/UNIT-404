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
        public float velocidadRayo = 14f;
        public float velocidadEmbestida = 13f;
        public float recarga = 2.5f;
        [Tooltip("Espejos por tanda en la fase 3 (al azar entre los dos).")]
        public int espejosMinimo = 3, espejosMaximo = 5;
        [Tooltip("Separación mínima entre espejos y con el jefe; con el robot, la mitad.")]
        public float separacionEspejos = 4f;

        static readonly Color Humo = new Color(0.35f, 0.15f, 0.5f);

        bool jaguar;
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
                yield return Esperar(0.5f);                          // anuncio: alza el espejo
                Vector3 desde = transform.position + Vector3.up * 1.6f + transform.forward * 0.8f;
                espejos.RemoveAll(e => e == null);
                Vector3 objetivo = aEspejos && espejos.Count > 0 ? espejos[i % espejos.Count].transform.position : PosJugador + Vector3.up * 0.5f;
                var rayo = Proyectil(desde, (objetivo - desde).normalized * velocidadRayo, 0.5f, Humo);
                if (humo != null) humo.Estela(rayo.transform);
                yield return Esperar(0.4f);
            }
        }

        IEnumerator Garras()
        {
            MirarJugador();
            Animar("Garras");
            yield return Esperar(0.3f);
            Vector3 destino = DentroDeArena(Vector3.MoveTowards(transform.position, new Vector3(PosJugador.x, suelo, PosJugador.z), 5f));
            yield return Carga(destino, 10f);
            yield return Esperar(0.5f);
        }

        IEnumerator TurnoJaguar()
        {
            if (!jaguar) yield return Transformar(true);
            for (int i = 0; i < 3; i++)
            {
                MirarJugador();
                Animar("Reposo");
                yield return Esperar(0.6f);                          // anuncio: se agazapa
                Animar("Embestida");
                Vector3 dir = new Vector3(PosJugador.x - transform.position.x, 0f, PosJugador.z - transform.position.z).normalized;
                Vector3 destino = DentroDeArena(transform.position + dir * 14f);
                yield return Carga(destino, velocidadEmbestida);
                Animar("Zarpazo");
                yield return Esperar(0.5f);
            }
            yield return Recarga("Reposo");                         // jadea tras las embestidas y su espejo humea
        }

        IEnumerator Transformar(bool aJaguar)
        {
            Animar("Transformacion");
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

        void Limpiar()
        {
            foreach (var e in espejos) if (e != null) Destroy(e.gameObject);
            espejos.Clear();
            if (humo != null) humo.Recargando(false);
            Forma(false);
        }

        protected override void AlReiniciar() => Limpiar();
        protected override void AlMorir() { Limpiar(); }
    }
}
