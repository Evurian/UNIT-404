using System.Collections;
using System.Linq;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Camazotz (jefe 5, GDD §8.5), en la Casa de los Murciélagos.
    /// Fase 1: picadas y chillido que empuja. Fase 2: la caverna se apaga y Camazotz se funde con la oscuridad: queda una
    /// silueta tenue con los ojos encendidos, y se ve entero al chillar o si la Onda de eco lo revela (IRevealable).
    /// Fase 3: chilla y de las grietas de la caverna (lejos del robot, para que los vea venir) salen enjambres de
    /// murciélagos (MurcielagoCamazotz); sigue atacando en picada.
    /// Ventana de castigo: si falla la picada choca contra el suelo y queda aturdido.
    /// </summary>
    public class JefeCamazotz : JefeBase, IRevealable
    {
        [Header("Camazotz")]
        public float alturaVuelo = 6f;
        public float velocidadPicada = 16f;
        public float aturdidoTrasFallo = 3f;
        public Light luzArena;
        [Tooltip("Opacidad de la silueta en la fase 2 cuando no chilla ni está revelado.")]
        [Range(0f, 1f)] public float alfaOculto = 0.12f;
        [Tooltip("Segundos que tarda en aparecer o fundirse con la oscuridad.")]
        public float fundido = 0.35f;
        public Color colorOjos = new Color(1f, 0.3f, 0.08f);
        [Tooltip("Material de los ojos encendidos en la fase 2 (URP Unlit HDR); lo pone el constructor de niveles.")]
        public Material materialOjos;

        [Header("Fase 3: enjambres")]
        [Tooltip("Prefab del murciélago (CMZ_Murcielago.fbx con MurcielagoCamazotz); lo pone el constructor de niveles.")]
        public GameObject prefabMurcielago;
        [Tooltip("Grietas de las paredes de la caverna por las que salen (su eje Z apunta hacia la arena).")]
        public Transform[] grietas = new Transform[0];
        public int murcielagosPorGrieta = 4;
        [Tooltip("Solo salen por grietas a esta distancia del robot o más: le da tiempo a verlos.")]
        public float distanciaMinima = 9f;
        public int maximoMurcielagos = 10;
        public Color brilloGrieta = new Color(1f, 0.3f, 0.08f);

        protected override string Prefijo => "CMZ_";
        protected override bool Vuela => true;

        Renderer[] cuerpo;
        Material[][] originales, translucidos;
        float alfa = 1f;
        Renderer[] brillos;             // el brillo de cada grieta y su material apagado
        Material[] brillosApagados;
        Renderer ojos;                  // la malla CMZ_Ojos del modelo: va pegada a la cabeza en todas las animaciones
        Material[] ojosOriginales;
        bool oscuro, chillando;
        float reveladoHasta;
        float luzOriginal;
        Color ambienteOriginal;

        protected override void Awake()
        {
            base.Awake();
            cuerpo = GetComponentsInChildren<Renderer>();
            ojos = System.Array.Find(cuerpo, r => r.name.Contains("Ojos"));
            if (ojos != null)
            {
                ojosOriginales = ojos.sharedMaterials;
                cuerpo = System.Array.FindAll(cuerpo, r => r != ojos);   // los ojos no se funden: brillan
            }
            brillos = System.Array.ConvertAll(grietas, g => g == null ? null : g.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("Brillo")));
            brillosApagados = System.Array.ConvertAll(brillos, b => b != null ? b.sharedMaterial : null);
            if (luzArena == null) luzArena = FindFirstObjectByType<Light>();
            if (luzArena != null) luzOriginal = luzArena.intensity;
            ambienteOriginal = RenderSettings.ambientLight;
        }

        protected override void Update()
        {
            base.Update();
            if (!oscuro) return;
            float objetivo = chillando || Time.time < reveladoHasta ? 1f : alfaOculto;
            alfa = Mathf.MoveTowards(alfa, objetivo, Time.deltaTime / Mathf.Max(0.01f, fundido));
            Opacidad(alfa);
        }

        // Fase 2: los ojos del modelo pasan a un material Unlit con color HDR (el bloom de la noche los hace brillar).
        void OjosEncendidos(bool si)
        {
            if (ojos == null) return;
            if (!si) { ojos.sharedMaterials = ojosOriginales; return; }
            if (materialOjos == null) { materialOjos = new Material(Shader.Find("Universal Render Pipeline/Unlit")); materialOjos.color = colorOjos * 4f; }
            ojos.sharedMaterials = System.Array.ConvertAll(ojosOriginales, _ => materialOjos);
        }

        public void Reveal(float segundos) => reveladoHasta = Time.time + segundos;

        protected override IEnumerator AlEmpezar()
        {
            Animar("Vuelo_Idle");
            yield return Carga(transform.position + Vector3.up * alturaVuelo, 5f);
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 3) yield return Enjambre();

            yield return Picada();
            yield return Esperar(fase == 1 ? 1.2f : 0.8f);
            yield return Chillido();
            yield return Esperar(1f);
            if (fase >= 2) yield return Picada();
        }

        IEnumerator Picada()
        {
            Animar("Vuelo_Idle");
            Vector3 arriba = DentroDeArena(new Vector3(PosJugador.x, suelo + alturaVuelo, PosJugador.z));
            yield return Carga(arriba, 8f);
            MirarJugador();
            Animar("Picada");
            yield return Esperar(0.45f);                                   // anuncio: se pliega antes de caer
            Vector3 objetivo = DentroDeArena(new Vector3(PosJugador.x, suelo, PosJugador.z), 1f);
            bool acerto = false;
            yield return Carga(objetivo, velocidadPicada, t => acerto = t);
            if (!acerto) yield return VentanaDeCastigo(aturdidoTrasFallo, "Aturdido");   // choca contra las estalagmitas
            Animar("Vuelo_Idle");
            yield return Carga(new Vector3(transform.position.x, suelo + alturaVuelo, transform.position.z), 6f);
        }

        IEnumerator Chillido()
        {
            MirarJugador();
            Animar("Chillido");
            chillando = true;
            yield return Esperar(0.5f);
            Empujar(transform.position, 10f, 14f);
            yield return Esperar(0.9f);
            chillando = false;
        }

        // Chilla y las grietas elegidas se encienden (aviso) antes de que salgan los murciélagos.
        IEnumerator Enjambre()
        {
            if (prefabMurcielago == null || grietas == null || grietas.Length == 0)
            {
                for (int i = 0; i < 4; i++) Invocar(transform.position + Random.insideUnitSphere * 2f, new Color(0.15f, 0.1f, 0.15f), 4f);
                yield break;
            }
            var lejos = grietas.Where(g => g != null && Vector3.Distance(g.position, PosJugador) >= distanciaMinima).ToList();
            if (lejos.Count == 0) lejos = grietas.Where(g => g != null).OrderByDescending(g => Vector3.Distance(g.position, PosJugador)).Take(1).ToList();
            var elegidas = lejos.OrderBy(_ => Random.value).Take(2).ToArray();
            MirarJugador();
            Animar("Chillido");
            chillando = true;
            foreach (var g in elegidas) StartCoroutine(SalirDeGrieta(System.Array.IndexOf(grietas, g)));
            yield return Esperar(1f);
            chillando = false;
        }

        IEnumerator SalirDeGrieta(int i)
        {
            Transform grieta = grietas[i];
            var brillo = brillos[i];
            if (brillo != null) brillo.material.color = brilloGrieta * 3f;
            yield return Esperar(0.6f);
            for (int k = 0; k < murcielagosPorGrieta && MurcielagoCamazotz.Vivos.Count < maximoMurcielagos; k++)
            {
                var m = Instantiate(prefabMurcielago).GetComponent<MurcielagoCamazotz>();
                m.Salir(grieta.position, grieta.forward, 1.2f + k * 0.3f);   // se lanzan escalonados, no todos a la vez
                yield return Esperar(0.15f);
            }
            yield return Esperar(0.4f);
            if (brillo != null) brillo.sharedMaterial = brillosApagados[i];
        }

        void QuitarMurcielagos()
        {
            foreach (var m in MurcielagoCamazotz.Vivos.ToArray()) if (m != null) Destroy(m.gameObject);
            for (int i = 0; i < brillos.Length; i++) if (brillos[i] != null) brillos[i].sharedMaterial = brillosApagados[i];
        }

        protected override void AlCambiarFase(int fase)
        {
            if (fase != 2) return;
            oscuro = true;
            Translucido(true);
            OjosEncendidos(true);
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0.85f; return; }   // la noche de la arena apaga la caverna
            if (luzArena != null) luzArena.intensity = luzOriginal * 0.12f;
            RenderSettings.ambientLight = ambienteOriginal * 0.15f;
        }

        // Fase 2: los materiales pasan a una copia transparente (URP Lit) para fundirse; al salir se devuelven los originales.
        void Translucido(bool si)
        {
            if (originales == null)
            {
                originales = new Material[cuerpo.Length][];
                translucidos = new Material[cuerpo.Length][];
                for (int i = 0; i < cuerpo.Length; i++)
                {
                    if (cuerpo[i] == null) continue;
                    originales[i] = cuerpo[i].sharedMaterials;
                    translucidos[i] = System.Array.ConvertAll(originales[i], m => m == null ? null : ATransparente(new Material(m)));
                }
            }
            for (int i = 0; i < cuerpo.Length; i++)
                if (cuerpo[i] != null && originales[i] != null) cuerpo[i].sharedMaterials = si ? translucidos[i] : originales[i];
            alfa = 1f;
        }

        static Material ATransparente(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        void Opacidad(float a)
        {
            if (translucidos == null) return;
            foreach (var mats in translucidos)
                if (mats != null)
                    foreach (var m in mats)
                        if (m != null && m.HasProperty("_BaseColor")) { var col = m.GetColor("_BaseColor"); col.a = a; m.SetColor("_BaseColor", col); }
        }

        void Restaurar()
        {
            oscuro = false;
            if (originales != null) Translucido(false);
            OjosEncendidos(false);
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0f; return; }
            if (luzArena != null) luzArena.intensity = luzOriginal;
            RenderSettings.ambientLight = ambienteOriginal;
        }

        protected override void AlReiniciar() { Restaurar(); QuitarMurcielagos(); }
        protected override void AlMorir() { Restaurar(); QuitarMurcielagos(); }
    }
}
