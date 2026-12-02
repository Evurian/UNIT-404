using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Camazotz (jefe 5, GDD §8.5), en la Casa de los Murciélagos.
    /// Fase 1: picadas y chillido que empuja. Fase 2: la caverna se apaga y Camazotz se funde con la oscuridad: queda una
    /// silueta tenue con los ojos encendidos, y se ve entero al chillar o si la Onda de eco lo revela (IRevealable).
    /// Fase 3: invoca enjambres de murciélagos y sigue atacando en picada.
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
        [Tooltip("Material de los ojos (URP Unlit); lo pone el constructor de niveles.")]
        public Material materialOjos;

        protected override string Prefijo => "CMZ_";
        protected override bool Vuela => true;

        Renderer[] cuerpo;
        Material[][] originales, translucidos;
        float alfa = 1f;
        Transform cabeza;
        GameObject[] ojos;
        bool oscuro, chillando;
        float reveladoHasta;
        float luzOriginal;
        Color ambienteOriginal;

        protected override void Awake()
        {
            base.Awake();
            cuerpo = GetComponentsInChildren<Renderer>();
            foreach (var tr in GetComponentsInChildren<Transform>())
                if (tr.name.Contains("Cabeza") || tr.name.ToLowerInvariant().Contains("head")) { cabeza = tr; break; }
            ojos = new[] { Ojo("Ojo_I"), Ojo("Ojo_D") };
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

        void LateUpdate()
        {
            if (ojos == null || !oscuro) return;
            // los ojos siguen a la cabeza (o a lo alto del cuerpo) mirando hacia delante, sin depender de cómo esté orientado el hueso
            Vector3 c = cabeza != null ? cabeza.position : transform.position + Vector3.up * 2.4f;
            Vector3 delante = transform.forward * 0.22f, lado = transform.right * 0.09f;
            ojos[0].transform.position = c + delante - lado + Vector3.up * 0.04f;
            ojos[1].transform.position = c + delante + lado + Vector3.up * 0.04f;
        }

        GameObject Ojo(string nombre)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            o.name = nombre;
            Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(transform, true);
            o.transform.localScale = Vector3.one * 0.08f / Mathf.Max(0.01f, transform.lossyScale.x);
            var m = materialOjos != null ? materialOjos : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (materialOjos == null) m.color = colorOjos * 4f;   // HDR: el bloom de la noche los hace brillar
            var r = o.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            o.SetActive(false);
            return o;
        }

        public void Reveal(float segundos) => reveladoHasta = Time.time + segundos;

        protected override IEnumerator AlEmpezar()
        {
            Animar("Vuelo_Idle");
            yield return Carga(transform.position + Vector3.up * alturaVuelo, 5f);
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 3)
                for (int i = 0; i < 4; i++)
                    Invocar(transform.position + Random.insideUnitSphere * 2f, new Color(0.15f, 0.1f, 0.15f), 4f);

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

        protected override void AlCambiarFase(int fase)
        {
            if (fase != 2) return;
            oscuro = true;
            Translucido(true);
            foreach (var o in ojos) o.SetActive(true);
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
            if (ojos != null) foreach (var o in ojos) o.SetActive(false);
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0f; return; }
            if (luzArena != null) luzArena.intensity = luzOriginal;
            RenderSettings.ambientLight = ambienteOriginal;
        }

        protected override void AlReiniciar() => Restaurar();
        protected override void AlMorir() => Restaurar();
    }
}
