using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Imponencia de la forma real de El Olvido (fase 3, GDD §8.8: "un ser hecho de páginas arrancadas con un núcleo de
    /// luz"). La añade JefeOlvido a su forma real:
    /// - Páginas arrancadas que orbitan a su alrededor a distintas alturas, revoloteando; se agitan con cada pulso.
    /// - El núcleo de luz (hueso Nucleo del modelo) late como un corazón (doble latido) con una luz violeta que ilumina el
    ///   Libro; al abrirse la ventana de castigo late más deprisa y brilla más, y cada pulso es un destello fuerte.
    /// Solo es decorado: no golpea.
    /// </summary>
    public class PresenciaFormaReal : MonoBehaviour
    {
        public int paginas = 14;
        [Tooltip("Radio de la órbita de las páginas (m), del más cercano al más lejano.")]
        public Vector2 radioOrbita = new Vector2(3.2f, 5f);
        public Color colorNucleo = new Color(0.62f, 0.3f, 1f);
        public float intensidadLuz = 14f;
        [Tooltip("Alto de la forma real (m): fija las alturas de la órbita y la luz si no se encuentra el núcleo.")]
        public float alto = 6.5f;
        public Material materialPagina;

        class Hoja { public Transform t; public float radio, altura, fase, velocidad, aleteo; public Vector3 deriva, escala; public float retraso; }
        readonly List<Hoja> hojas = new List<Hoja>();
        Transform nucleo, raiz;
        Vector3 escalaNucleo = Vector3.one;
        Light luz;
        float latido, agitacion, destello, soltada = -1f;
        bool expuesto;
        const float DuracionCaida = 3.2f;

        /// <summary>Si ya soltó las páginas (al morir El Olvido).</summary>
        public bool Soltada => soltada >= 0f;

        /// <summary>Luz del núcleo (para las pruebas).</summary>
        public Light Luz => luz;
        /// <summary>Páginas que orbitan (para las pruebas).</summary>
        public IReadOnlyList<Transform> Paginas => hojas.ConvertAll(h => h.t);

        void Awake()
        {
            nucleo = Buscar(transform, "Nucleo");
            if (nucleo != null) escalaNucleo = nucleo.localScale;

            var go = new GameObject("Luz_Nucleo");
            go.transform.SetParent(nucleo != null ? nucleo : transform, false);
            if (nucleo == null) go.transform.localPosition = Vector3.up * alto * 0.55f;
            luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = colorNucleo;
            luz.range = alto * 1.6f;
            luz.intensity = intensidadLuz;
            luz.shadows = LightShadows.None;

            // la órbita va suelta en la escena (sin la escala ni el giro del modelo) y sigue a la forma real
            raiz = new GameObject("Paginas_Orbita_Olvido").transform;
            raiz.position = transform.position;
            raiz.gameObject.SetActive(isActiveAndEnabled);
            var malla = TintaAtaques.MallaPagina();
            for (int i = 0; i < paginas; i++)
            {
                var p = new GameObject("Pagina_" + i);
                p.transform.SetParent(raiz, false);
                p.AddComponent<MeshFilter>().sharedMesh = malla;
                var r = p.AddComponent<MeshRenderer>();
                r.sharedMaterial = materialPagina;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.transform.localScale = new Vector3(1.6f, 2.2f, 1.6f) * Random.Range(0.8f, 1.25f);   // ~0,8 x 1,1 m
                float k = paginas > 1 ? i / (float)(paginas - 1) : 0f;
                hojas.Add(new Hoja
                {
                    t = p.transform,
                    radio = Mathf.Lerp(radioOrbita.x, radioOrbita.y, (i * 0.618f) % 1f),
                    altura = alto * Mathf.Lerp(0.3f, 0.95f, (i * 0.381f + k * 0.5f) % 1f),
                    fase = i * Mathf.PI * 2f / paginas + Random.Range(-0.2f, 0.2f),
                    velocidad = Random.Range(0.35f, 0.6f) * (i % 3 == 0 ? -1f : 1f),
                    aleteo = Random.Range(0f, 10f),
                });
            }
        }

        static Transform Buscar(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t) { var r = Buscar(h, nombre); if (r != null) return r; }
            return null;
        }

        void Caer(float dt)
        {
            soltada += dt;
            float k = Mathf.Clamp01(soltada / DuracionCaida);
            if (luz != null) luz.intensity = Mathf.Lerp(luz.intensity, 0f, 1f - Mathf.Exp(-2.5f * dt));
            if (nucleo != null) nucleo.localScale = Vector3.Lerp(nucleo.localScale, escalaNucleo * 0.6f, 1f - Mathf.Exp(-2f * dt));
            float t = Time.time;
            foreach (var h in hojas)
            {
                if (h.t == null) continue;
                float s = Mathf.Clamp01((soltada - h.retraso) / (DuracionCaida - 0.6f));
                // cae como una hoja: baja despacio, se mece de lado a lado y da vueltas
                Vector3 vaiven = new Vector3(Mathf.Cos(t * 2.4f + h.aleteo), 0f, Mathf.Sin(t * 1.9f + h.aleteo)) * 0.9f;
                h.t.position += (h.deriva + vaiven) * dt;
                h.t.rotation *= Quaternion.Euler(70f * dt, 110f * dt * Mathf.Sign(h.velocidad), 40f * Mathf.Sin(t * 3f + h.aleteo) * dt);
                h.t.localScale = h.escala * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, s)));
            }
            if (k >= 1f && raiz != null) raiz.gameObject.SetActive(false);
        }

        void OnEnable() { if (raiz != null) raiz.gameObject.SetActive(true); }
        void OnDisable() { if (raiz != null) raiz.gameObject.SetActive(false); }
        void OnDestroy() { if (raiz != null) Destroy(raiz.gameObject); }

        /// <summary>Ventana de castigo: el núcleo queda al descubierto, late deprisa y brilla más.</summary>
        public void Expuesto(bool si) => expuesto = si;

        /// <summary>
        /// Al morir El Olvido: las páginas dejan de orbitar y caen revoloteando despacio mientras se desvanecen (se encogen
        /// hasta desaparecer); la luz del núcleo se apaga poco a poco.
        /// </summary>
        public void Soltar()
        {
            if (Soltada || raiz == null) return;
            soltada = 0f;
            expuesto = false;
            foreach (var h in hojas)
            {
                h.escala = h.t.localScale;
                Vector3 fuera = h.t.position - raiz.position; fuera.y = 0f;
                h.deriva = fuera.normalized * Random.Range(0.3f, 0.8f) + Vector3.down * Random.Range(0.7f, 1.1f);
                h.retraso = Random.Range(0f, 0.6f);
            }
        }

        /// <summary>Pulso del núcleo (borra la interfaz): destello fuerte y las páginas se agitan.</summary>
        public void Pulso() { destello = 1f; agitacion = 1f; }

        void LateUpdate()
        {
            float dt = LocalTime.Delta(transform.position);
            if (Soltada) { Caer(dt); return; }
            raiz.position = transform.position;
            // doble latido: dos golpes seguidos y una pausa
            latido += dt * (expuesto ? 1.9f : 0.9f);
            float f = latido % 1f;
            float golpe = Mathf.Exp(-Mathf.Pow((f - 0.1f) / 0.05f, 2f)) + 0.7f * Mathf.Exp(-Mathf.Pow((f - 0.3f) / 0.05f, 2f));
            destello = Mathf.MoveTowards(destello, 0f, dt * 1.5f);
            agitacion = Mathf.MoveTowards(agitacion, 0f, dt * 0.6f);
            float brillo = (expuesto ? 1.6f : 1f) * (0.55f + 0.45f * golpe) + destello * 3f;
            luz.intensity = intensidadLuz * brillo;
            luz.range = alto * (2f + destello * 0.8f);
            if (nucleo != null) nucleo.localScale = escalaNucleo * (1f + 0.18f * golpe + 0.4f * destello);

            float rapidez = 1f + agitacion * 2.5f;
            float t = Time.time;
            foreach (var h in hojas)
            {
                h.fase += h.velocidad * rapidez * dt;
                float r = h.radio + agitacion * 1.5f;
                float y = h.altura + Mathf.Sin(t * 0.8f + h.aleteo) * 0.35f;
                h.t.localPosition = new Vector3(Mathf.Cos(h.fase) * r, y, Mathf.Sin(h.fase) * r);
                // mira en la dirección en que vuela, inclinada y revoloteando
                Vector3 avance = new Vector3(-Mathf.Sin(h.fase), 0f, Mathf.Cos(h.fase)) * Mathf.Sign(h.velocidad);
                h.t.localRotation = Quaternion.LookRotation(avance) *
                                    Quaternion.Euler(25f * Mathf.Sin(t * 3f + h.aleteo), 0f, 40f + 30f * Mathf.Sin(t * 2.2f + h.aleteo));
            }
        }
    }
}
