using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Supay (jefe 7, GDD §8.7), en la plaza del Intihuatana al borde del abismo.
    /// Fase 1: bolas de fuego en arco y ráfagas que empujan hacia el vacío. Fase 2: parte de la plaza se hunde
    /// hacia el Uku Pacha (zona que quema) y emergen amarus. Fase 3: crece y hace caer una lluvia de rocas ardientes.
    /// Ventana de castigo: cuando invoca, su tocado brilla y queda expuesto.
    /// </summary>
    public class JefeSupay : JefeBase
    {
        [Header("Supay")]
        public float tiempoVueloBola = 1.2f;
        public float escalaFase3 = 1.5f;
        [Tooltip("Segundos que tarda en crecer al entrar en la fase 3.")]
        public float duracionCrecer = 1.6f;
        public float exposicion = 3f;
        [Tooltip("Renderer de la cabeza (el tocado brilla durante la ventana de castigo).")]
        public Renderer cabeza;
        [Tooltip("Prefab del amaru (Amaru.fbx con AmaruSupay); lo pone el constructor de niveles. Sin él, esferas.")]
        public GameObject prefabAmaru;

        static readonly Color Fuego = new Color(1f, 0.35f, 0.05f);
        static readonly Color Amaru = new Color(0.25f, 0.45f, 0.2f);

        MaterialPropertyBlock bloque;
        FuegoSupay fuego;
        Vector3 escalaInicial;
        Coroutine creciendo;

        protected override string Prefijo => "SPY_";

        protected override void Awake()
        {
            base.Awake();
            escalaInicial = transform.localScale;
            bloque = new MaterialPropertyBlock();
            fuego = GetComponent<FuegoSupay>();
            if (cabeza == null)
                foreach (var r in GetComponentsInChildren<Renderer>()) if (r.name.Contains("Cabeza")) cabeza = r;
        }

        protected override IEnumerator Turno(int fase)
        {
            yield return Acercarse();
            if (fase >= 2) yield return Embestida();
            yield return BolasDeFuego(fase == 1 ? 3 : 4);
            yield return Esperar(0.6f);
            yield return Rafaga();
            yield return Esperar(0.6f);
            if (fase == 2) yield return Hundimiento();
            if (fase == 3) yield return LluviaDeRocas();
            yield return InvocarAmarus(fase);
        }

        IEnumerator Acercarse()
        {
            MirarJugador();
            Animar("Caminar");
            Vector3 hacia = new Vector3(PosJugador.x, suelo, PosJugador.z);
            Vector3 destino = DentroDeArena(Vector3.MoveTowards(transform.position, hacia, Mathf.Max(0f, Vector3.Distance(transform.position, hacia) - Alcance(5f))));
            yield return Carga(destino, 3f);
            Animar("Reposo");
        }

        IEnumerator Embestida()
        {
            MirarJugador();
            Animar("Embestida");
            yield return Esperar(0.5f);                              // anuncio: baja la cabeza
            Sonar("supay_embestida");
            Vector3 dir = new Vector3(PosJugador.x - transform.position.x, 0f, PosJugador.z - transform.position.z).normalized;
            yield return Carga(DentroDeArena(transform.position + dir * 10f), 11f);
            Animar("Reposo");
        }

        IEnumerator BolasDeFuego(int n)
        {
            MirarJugador();
            Animar("Llamarada");
            if (fuego != null) fuego.Cargar(0.6f + n * 0.35f);       // las puntas del tridente se cargan de fuego
            yield return Esperar(0.6f);                              // anuncio: alza el tridente
            for (int i = 0; i < n; i++)
            {
                Vector3 desde = fuego != null ? fuego.PuntoTridente : transform.position + Vector3.up * 2.5f * transform.localScale.y;
                Vector3 objetivo = PosJugador + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
                float t = tiempoVueloBola;
                Vector3 v = (objetivo - desde) / t - 0.5f * Physics.gravity * t;   // tiro parabólico que llega en t segundos
                var bola = Proyectil(desde, v, 0.7f, Fuego, true);
                if (fuego != null) fuego.BolaDeFuego(bola.transform, 0.7f);
                Sonar("supay_bola_fuego", 0.8f);
                yield return Esperar(0.35f);
            }
        }

        IEnumerator Rafaga()
        {
            MirarJugador();
            Animar("Golpe");
            float alcance = Alcance(9f);
            AvisoEmpuje(transform.position, alcance, 0.5f);
            yield return Esperar(0.5f);
            float lado = Mathf.Sign(PosJugador.z - transform.position.z);
            if (lado == 0f) lado = 1f;
            Empujar(transform.position, alcance, 12f, new Vector3(0f, 0.25f, lado));    // hacia el borde: el abismo
            if (fuego != null) fuego.Rafaga(new Vector3(0f, 0f, lado), alcance);
            Sonar("supay_rafaga");
            yield return Esperar(0.6f);
        }

        IEnumerator Hundimiento()
        {
            Animar("Coletazo");
            Sonar("supay_temblor");
            float x = Random.value < 0.5f ? arenaInicioX + 10f : arenaFinX - 10f;
            Peligro(new Vector3(x, suelo + 0.1f, 0f), new Vector3(14f, 0.3f, arenaMedioZ * 2f), 1.5f, 4f, new Color(0.6f, 0.15f, 0.05f));
            if (fuego != null) fuego.Brasas(new Vector3(x, suelo + 0.1f, 0f), new Vector3(14f, 0.3f, arenaMedioZ * 2f), 5.5f);
            yield return Esperar(1.5f);
        }

        IEnumerator LluviaDeRocas()
        {
            Animar("Llamarada");
            if (fuego != null) fuego.Cargar(2.4f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = i % 2 == 0 ? new Vector3(PosJugador.x, suelo, PosJugador.z) : PuntoAlAzarEnArena();
                Peligro(p + Vector3.up * 0.05f, new Vector3(2.5f, 0.1f, 2.5f), 1f, 0.6f, Fuego);
                var roca = Proyectil(p + Vector3.up * 14f, Vector3.down * 13f, 1f, Fuego);
                if (fuego != null) fuego.RocaArdiente(roca.transform, 1f);
                Sonar("supay_roca", 0.8f, 14f / 13f);                   // cae 14 m a 13 m/s: suena al llegar al suelo
                yield return Esperar(0.4f);
            }
        }

        IEnumerator InvocarAmarus(int fase)
        {
            Animar("Llamarada");
            yield return Esperar(0.5f);
            int n = fase == 1 ? 1 : 3;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = PuntoAlAzarEnArena(0.6f);
                if (prefabAmaru == null) { Invocar(p, Amaru, 3f + fase * 0.5f, 2f); continue; }
                p.y = suelo;                                         // emerge del suelo entre brasas, mirando al robot
                if (fuego != null) fuego.Brasas(p, new Vector3(2.2f, 0.1f, 2.2f), 1.2f);
                var amaru = Instantiate(prefabAmaru).GetComponent<AmaruSupay>();
                amaru.velocidad = 2.6f + fase * 0.4f;
                amaru.Emerger(p, PosJugador - p);
                Sonar("supay_amaru", 0.8f, i * 0.15f);
            }
            Tocado(true);
            yield return VentanaDeCastigo(exposicion, "Reposo");    // el tocado brilla: expuesto
            Tocado(false);
        }

        protected override void AlCambiarFase(int fase)
        {
            if (fase == 3) creciendo = StartCoroutine(Crecer());
        }

        // Fase 3: crece envuelto en una columna de fuego (se ve claro que la pelea cambia).
        IEnumerator Crecer()
        {
            if (fuego != null) fuego.Estallido(duracionCrecer);
            Sonar("supay_crecer");
            Vector3 desde = transform.localScale, hasta = escalaInicial * escalaFase3;
            for (float t = 0f; t < duracionCrecer; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t / duracionCrecer));
                yield return null;
            }
            transform.localScale = hasta;
            creciendo = null;
        }

        void Tocado(bool brilla)
        {
            if (cabeza == null) return;
            cabeza.GetPropertyBlock(bloque);
            bloque.SetColor("_EmissionColor", brilla ? new Color(4f, 3f, 1f) : new Color(1.5f, 1.5f, 1.5f));
            cabeza.SetPropertyBlock(bloque);
        }

        protected override void AlReiniciar()
        {
            if (creciendo != null) { StopCoroutine(creciendo); creciendo = null; }
            transform.localScale = escalaInicial;
            Tocado(false);
            QuitarAmarus();
        }

        protected override void AlMorir() { Tocado(false); QuitarAmarus(); }

        static void QuitarAmarus()
        {
            foreach (var a in AmaruSupay.Vivos.ToArray()) if (a != null) Destroy(a.gameObject);
        }
    }
}
