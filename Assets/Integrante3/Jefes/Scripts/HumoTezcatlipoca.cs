using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Humo de Tezcatlipoca, "espejo humeante" (MEJORAS_JEFES.md 2): el espejo de la espinilla derecha echa humo negro-violeta
    /// con una luz violeta temblorosa (en el guerrero y en el jaguar), humea mucho más mientras recarga (su ventana de
    /// castigo), sus rayos dejan estela de humo y al transformarse lo envuelve una nube que tapa el cambio de forma.
    /// Los sistemas de partículas se crean al arrancar; el material (textura de bocanada suave, URP Particles) lo pone el
    /// constructor del nivel.
    /// También dibuja sus ataques: el rayo de humo (núcleo violeta en estela, humo y luz) que sale del espejo tras cargarlo,
    /// y las tres marcas de garra del zarpazo (materialRayo, aditivo con color HDR).
    /// </summary>
    public class HumoTezcatlipoca : MonoBehaviour
    {
        public Material material;
        public Material materialRayo;
        public Color colorHumo = new Color(0.2f, 0.09f, 0.3f, 0.85f);
        public Color colorLuz = new Color(0.55f, 0.25f, 1f);
        [Tooltip("Bocanadas por segundo del espejo en calma y recargando.")]
        public float ritmoCalma = 12f, ritmoRecarga = 45f;

        ParticleSystem espejoGuerrero, espejoJaguar, nube;
        Light luzGuerrero, luzJaguar;
        bool recargando;
        float cargaHasta;
        JefeTezcatlipoca jefe;

        float Escala => Mathf.Max(0.01f, transform.lossyScale.y);
        public ParticleSystem EspejoGuerrero => espejoGuerrero;
        public ParticleSystem EspejoJaguar => espejoJaguar;

        /// <summary>Dónde está ahora el espejo de la forma activa (de ahí salen los rayos).</summary>
        public Vector3 PuntoEspejo
        {
            get
            {
                var ps = jefe != null && jefe.modeloJaguar != null && jefe.modeloJaguar.activeInHierarchy ? espejoJaguar : espejoGuerrero;
                return ps != null ? ps.transform.position : transform.position + Vector3.up * 1.2f * Escala;
            }
        }

        void Awake()
        {
            jefe = GetComponent<JefeTezcatlipoca>();
            espejoGuerrero = Espejo(jefe != null ? jefe.modeloGuerrero : null, "DEF-shin.R.001", "DEF-foot.R", out luzGuerrero);
            espejoJaguar = Espejo(jefe != null ? jefe.modeloJaguar : null, "DEF-front_shin.R.001", "DEF-front_foot.R", out luzJaguar);
            nube = Sistema("Humo_Transformacion", transform, 120);
            var m = nube.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            m.gravityModifier = -0.15f;                                  // sube: no corta el suelo
            var e = nube.emission; e.rateOverTime = 0f;
            var f = nube.shape; f.shapeType = ParticleSystemShapeType.Hemisphere; f.radius = 0.7f;
            nube.transform.localPosition = Vector3.up * 1.6f;
            nube.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // la semiesfera hacia arriba
        }

        /// <summary>El espejo humea con fuerza (recarga) o en calma.</summary>
        public void Recargando(bool si) => recargando = si;

        /// <summary>Nube que envuelve al jefe al cambiar de forma.</summary>
        public void Nube() => nube.Emit(70);

        /// <summary>El espejo se carga antes de disparar: brilla y junta humo durante `segundos`.</summary>
        public void Cargar(float segundos) => cargaHasta = Time.time + segundos;

        /// <summary>Viste un proyectil como rayo de humo: sin esfera, núcleo violeta en estela, humo detrás y luz.</summary>
        public void Rayo(Transform rayo)
        {
            var esfera = rayo.GetComponent<Renderer>();
            if (esfera != null) esfera.enabled = false;
            var go = new GameObject("Nucleo_Rayo");
            go.transform.SetParent(rayo, false);
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = materialRayo;
            tr.time = 0.18f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.16f), new Keyframe(0.6f, 0.1f), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.minVertexDistance = 0.1f;
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point; luz.color = colorLuz; luz.range = 3f; luz.intensity = 2.5f; luz.shadows = LightShadows.None;
            Estela(rayo);
        }

        /// <summary>Estela de humo detrás de un rayo.</summary>
        public void Estela(Transform rayo)
        {
            var ps = Sistema("Estela_Humo", rayo, 300);
            ps.transform.localPosition = Vector3.zero;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            m.startSpeed = 0f;
            var e = ps.emission; e.rateOverTime = 0f; e.rateOverDistance = 14f;
            var f = ps.shape; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = 0.12f;
        }

        /// <summary>Tres marcas de garra que se dibujan en un arco delante de `centro` y se desvanecen.</summary>
        public void Garras(Vector3 centro, Quaternion orientacion)
        {
            for (int i = 0; i < 3; i++) StartCoroutine(Marca(centro, orientacion, (i - 1) * 0.28f));
        }

        IEnumerator Marca(Vector3 centro, Quaternion orientacion, float desfase)
        {
            var go = new GameObject("Marca_Garra");
            go.transform.SetPositionAndRotation(centro, orientacion);
            go.transform.localScale = Vector3.one * Escala;
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = materialRayo;
            lr.useWorldSpace = false;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 0.09f), new Keyframe(1f, 0f));
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            const int n = 12;
            var puntos = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                // arco en diagonal (de arriba a un lado hacia abajo al otro), un poco curvado hacia delante
                float u = i / (n - 1f);
                puntos[i] = new Vector3(Mathf.Lerp(-0.9f, 0.9f, u) + desfase * 0.4f, Mathf.Lerp(0.8f, -0.6f, u) + desfase,
                                        0.35f * Mathf.Sin(u * Mathf.PI));
            }
            for (float t = 0f; t < 0.1f; t += Time.deltaTime)              // se dibuja
            {
                int k = Mathf.Clamp(Mathf.CeilToInt(t / 0.1f * n), 2, n);
                lr.positionCount = k;
                for (int i = 0; i < k; i++) lr.SetPosition(i, puntos[i]);
                yield return null;
            }
            lr.positionCount = n;
            lr.SetPositions(puntos);
            var c = Color.white;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)             // y se desvanece
            {
                c.a = 1f - t / 0.35f;
                lr.startColor = lr.endColor = c;
                yield return null;
            }
            Destroy(go);
        }

        void Update()
        {
            bool cargando = Time.time < cargaHasta;
            float ritmo = recargando || cargando ? ritmoRecarga : ritmoCalma;
            float temblor = 1f + Mathf.PerlinNoise(Time.time * 6f, 0.3f) * 0.6f - 0.3f;
            foreach (var (ps, luz) in new[] { (espejoGuerrero, luzGuerrero), (espejoJaguar, luzJaguar) })
            {
                if (ps == null) continue;
                var e = ps.emission; e.rateOverTime = ritmo;
                if (luz != null) luz.intensity = (cargando ? 6f : recargando ? 3.5f : 1.6f) * temblor;
            }
        }

        static Transform Hueso(GameObject modelo, string nombre)
        {
            foreach (var t in modelo.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        // El espejo va en la parte baja de la espinilla: entre la mitad de la espinilla y el pie.
        ParticleSystem Espejo(GameObject modelo, string espinilla, string pie, out Light luz)
        {
            luz = null;
            if (modelo == null) return null;
            Transform hueso = Hueso(modelo, espinilla), tobillo = Hueso(modelo, pie);
            if (hueso == null) hueso = modelo.transform;
            Vector3 donde = tobillo != null ? Vector3.Lerp(hueso.position, tobillo.position, 0.45f) : hueso.position;
            var ps = Sistema("Humo_Espejo", hueso, 300);
            ps.transform.position = donde;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            m.gravityModifier = -0.12f;                                  // sube despacio
            var f = ps.shape; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = 0.1f;
            var go = new GameObject("Luz_Espejo");
            go.transform.SetParent(hueso, false);
            go.transform.position = donde;
            luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = colorLuz;
            luz.range = 3.5f * Escala;
            luz.intensity = 1.6f;
            luz.shadows = LightShadows.None;
            return ps;
        }

        // Humo base: espacio del mundo (se queda atrás al moverse), crece y se desvanece, con ruido.
        ParticleSystem Sistema(string nombre, Transform padre, int maximo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            // tamaños en metros a escala 1: el humo del cuerpo crece con el jefe (los rayos sueltos no)
            go.transform.localScale = Vector3.one * (padre != null && padre.IsChildOf(transform) ? Escala : 1f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Local;          // tamaños en metros: no heredan la escala de los huesos
            m.maxParticles = maximo;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = colorHumo;
            m.playOnAwake = true;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f)));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.45f, 0.4f, 0.5f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var ruido = ps.noise; ruido.enabled = true; ruido.strength = 0.35f; ruido.frequency = 0.6f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }
    }
}
