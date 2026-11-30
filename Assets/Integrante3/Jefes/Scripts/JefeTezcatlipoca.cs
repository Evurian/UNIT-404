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

        static readonly Color Humo = new Color(0.35f, 0.15f, 0.5f);

        bool jaguar;
        readonly List<EspejoRebote> espejos = new List<EspejoRebote>();

        protected override string Prefijo => jaguar ? "JAG_" : "TZC_";

        protected override void Awake()
        {
            base.Awake();
            Forma(false);
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 2) { yield return TurnoJaguar(); yield break; }
            if (jaguar) yield return Transformar(false);
            if (fase == 3 && espejos.Count == 0) yield return ColocarEspejos();

            yield return RayosDeHumo(fase == 3 ? 4 : 3, fase == 3);
            yield return Esperar(0.6f);
            yield return Garras();
            yield return VentanaDeCastigo(recarga, "Recarga");     // el espejo humea: inmóvil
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
                Proyectil(desde, (objetivo - desde).normalized * velocidadRayo, 0.5f, Humo);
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
            yield return VentanaDeCastigo(recarga, "Reposo");      // jadea tras las embestidas
        }

        IEnumerator Transformar(bool aJaguar)
        {
            Animar("Transformacion");
            yield return Esperar(0.6f);
            Forma(aJaguar);
            Animar("Reposo");
            yield return Esperar(0.4f);
        }

        IEnumerator ColocarEspejos()
        {
            Animar("ColocarEspejo");
            yield return Esperar(0.8f);
            float[] xs = { arenaInicioX + 6f, (arenaInicioX + arenaFinX) / 2f, arenaFinX - 6f };
            for (int i = 0; i < xs.Length; i++)
                espejos.Add(EspejoRebote.Crear(new Vector3(xs[i], suelo + 1.6f, i % 2 == 0 ? arenaMedioZ - 0.8f : -arenaMedioZ + 0.8f), this));
            foreach (var e in espejos) e.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            yield return Esperar(0.5f);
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
            Forma(false);
        }

        protected override void AlReiniciar() => Limpiar();
        protected override void AlMorir() { Limpiar(); }
    }
}
