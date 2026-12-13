using System.Collections;
using System.Linq;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Fuego de Supay (MEJORAS_JEFES.md 3, 7_Supay/TRASPASO.md): las tres puntas del tridente arden siempre y se cargan de
    /// fuego en la Llamarada antes de lanzar; las bolas de fuego salen de ahí y son fuego de verdad (núcleo, llamas, humo y
    /// luz, sin la esfera); las rocas de la fase 3 caen ardiendo; la ráfaga es una ola de fuego y brasas hacia el abismo; y
    /// la zona que se hunde hacia el Uku Pacha echa brasas.
    /// Las puntas se buscan en la malla SPY_Arma al arrancar (lo más alejado de la mano, en tres franjas) y los emisores van
    /// en el hueso DEF-hand.R, así siguen todas las animaciones. Los materiales los pone el constructor del nivel.
    /// </summary>
    public class FuegoSupay : MonoBehaviour
    {
        [Tooltip("Bocanada suave (URP Particles aditivo): llamas y brasas.")]
        public Material materialFuego;
        [Tooltip("Bocanada suave con mezcla alfa: humo oscuro.")]
        public Material materialHumo;
        [Tooltip("Brillo redondo aditivo: núcleo de las bolas de fuego.")]
        public Material materialNucleo;
        [Tooltip("Roca oscura con grietas de lava (URP Lit con emisión).")]
        public Material materialRoca;
        public Color colorLuz = new Color(1f, 0.45f, 0.12f);
        public float ritmoCalma = 10f, ritmoCarga = 70f;

        ParticleSystem[] puntas = new ParticleSystem[0];
        Light luzPuntas;
        float cargaHasta;
        Transform mano;

        /// <summary>Emisores de las tres puntas del tridente (para los tests).</summary>
        public ParticleSystem[] Puntas => puntas;
        public int RafagasHechas { get; private set; }

        /// <summary>Centro de las puntas del tridente: de ahí salen las bolas de fuego.</summary>
        public Vector3 PuntoTridente
        {
            get
            {
                if (puntas.Length == 0) return transform.position + Vector3.up * 2.5f * transform.localScale.y;
                return puntas.Aggregate(Vector3.zero, (a, p) => a + p.transform.position) / puntas.Length;
            }
        }

        float Escala => Mathf.Max(0.01f, transform.lossyScale.y);

        void Awake()
        {
            var arma = GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name.Contains("Arma"));
            mano = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "DEF-hand.R");
            if (arma == null || mano == null) return;
            var malla = new Mesh(); arma.BakeMesh(malla, true);
            var vs = malla.vertices.Select(v => arma.transform.TransformPoint(v)).ToArray();
            Destroy(malla);
            Vector3 o = mano.position;
            Vector3 eje = (vs.OrderByDescending(v => (v - o).sqrMagnitude).First() - o).normalized;
            float max = vs.Max(v => Vector3.Dot(v - o, eje));
            var cabeza = vs.Where(v => Vector3.Dot(v - o, eje) > max - 0.5f).ToArray();   // la cabeza del tridente
            Vector3 c = cabeza.Aggregate(Vector3.zero, (a, v) => a + v) / cabeza.Length;
            System.Func<Vector3, Vector3> perp = v => { var d = v - c; return d - eje * Vector3.Dot(d, eje); };
            Vector3 lado = perp(cabeza.OrderByDescending(v => perp(v).sqrMagnitude).First()).normalized;
            var franjas = new[] { cabeza.Where(v => Vector3.Dot(perp(v), lado) < -0.09f), cabeza.Where(v => Mathf.Abs(Vector3.Dot(perp(v), lado)) <= 0.09f), cabeza.Where(v => Vector3.Dot(perp(v), lado) > 0.09f) };
            puntas = franjas.Where(f => f.Any())
                            .Select((f, i) => Punta("Fuego_Punta_" + (i + 1), f.OrderByDescending(v => Vector3.Dot(v - o, eje)).First(), eje))
                            .ToArray();
            var go = new GameObject("Luz_Tridente");
            go.transform.SetParent(mano, false);
            go.transform.position = PuntoTridente;
            luzPuntas = go.AddComponent<Light>();
            luzPuntas.type = LightType.Point; luzPuntas.color = colorLuz; luzPuntas.range = 5f * Escala; luzPuntas.shadows = LightShadows.None;
        }

        /// <summary>Las puntas del tridente se cargan de fuego durante `segundos` (anuncio de la Llamarada).</summary>
        public void Cargar(float segundos) => cargaHasta = Time.time + segundos;

        /// <summary>Viste un proyectil como bola de fuego: sin esfera, núcleo brillante, llamas, humo y luz.</summary>
        public void BolaDeFuego(Transform bola, float tamano)
        {
            var esfera = bola.GetComponent<Renderer>();
            if (esfera != null) esfera.enabled = false;
            Nucleo(bola, tamano * 1.6f);
            Llamas(bola, tamano, 30f);
            Humo(bola, tamano);
            Luz(bola, 3.5f, 6f);
        }

        /// <summary>Viste un proyectil como roca ardiente: roca oscura con lava, llamas y humo detrás.</summary>
        public void RocaArdiente(Transform roca, float tamano)
        {
            var r = roca.GetComponent<Renderer>();
            if (r != null && materialRoca != null)
            {
                r.sharedMaterial = materialRoca;
                roca.localScale = new Vector3(tamano * 1.15f, tamano * 0.85f, tamano);   // menos bola, más piedra
                roca.rotation = Random.rotation;
            }
            Llamas(roca, tamano * 0.8f, 40f);
            Humo(roca, tamano);
            Luz(roca, 2.5f, 5f);
        }

        /// <summary>Ola de fuego y brasas que sale de Supay hacia `direccion` (la ráfaga que empuja al abismo).</summary>
        public void Rafaga(Vector3 direccion, float alcance)
        {
            RafagasHechas++;
            direccion.y = 0f; direccion.Normalize();
            var ps = Sistema("Rafaga_Fuego", null, materialFuego, 400, true);
            ps.transform.position = transform.position + (Vector3.up * 1.2f + direccion * 0.8f) * Escala;
            ps.transform.rotation = Quaternion.LookRotation(direccion);
            ps.transform.localScale = Vector3.one * Escala;                 // llamas del tamaño del jefe
            var m = ps.main;
            float velocidad = alcance / 0.6f;
            m.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.7f, velocidad);
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.7f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            m.gravityModifier = -0.1f;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Cone; f.angle = 28f; f.radius = 0.6f;
            StartCoroutine(Pulsos(ps, 0.3f, 130));
            var humo = Sistema("Rafaga_Humo", ps.transform, materialHumo, 120, false);
            humo.transform.localScale = Vector3.one * Escala;   // modo Local: solo cuenta su propia escala
            var hm = humo.main;
            hm.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.4f, velocidad * 0.7f);
            hm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            hm.startSize = new ParticleSystem.MinMaxCurve(1f, 2f);
            var hf = humo.shape; hf.enabled = true; hf.shapeType = ParticleSystemShapeType.Cone; hf.angle = 30f; hf.radius = 0.6f;
            StartCoroutine(Pulsos(humo, 0.3f, 40));
            StartCoroutine(Fogonazo(ps.transform.position, 0.6f));
            Destroy(ps.gameObject, 2f);
        }

        /// <summary>Columna de fuego que lo envuelve mientras crece (entrada en la fase 3).</summary>
        public void Estallido(float segundos)
        {
            var ps = Sistema("Estallido_Fuego", transform, materialFuego, 600, true);
            ps.transform.localPosition = Vector3.zero;
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);      // el cono hacia arriba
            ps.transform.localScale = Vector3.one * Escala;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            m.gravityModifier = -0.2f;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Cone; f.angle = 8f; f.radius = 1.4f;
            f.radiusThickness = 0.3f;                                        // un anillo: no tapa al jefe por dentro
            StartCoroutine(Pulsos(ps, segundos, 260));
            var humo = Sistema("Estallido_Humo", ps.transform, materialHumo, 200, false);
            humo.transform.localScale = Vector3.one * Escala;   // modo Local: solo cuenta su propia escala
            var hm = humo.main;
            hm.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            hm.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            hm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            var hf = humo.shape; hf.enabled = true; hf.shapeType = ParticleSystemShapeType.Cone; hf.angle = 15f; hf.radius = 1.6f;
            StartCoroutine(Pulsos(humo, segundos, 70));
            StartCoroutine(Fogonazo(transform.position + Vector3.up * 2f * Escala, segundos));
            Destroy(ps.gameObject, segundos + 2.5f);
        }

        /// <summary>Brasas y resplandor de lava que suben de la zona que se hunde durante `segundos`.</summary>
        public void Brasas(Vector3 centro, Vector3 tamano, float segundos)
        {
            var ps = Sistema("Brasas_Uku_Pacha", null, materialFuego, 500, true);
            ps.transform.position = centro;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // (la duración solo se cambia parado)
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
            m.startSpeed = 0f;
            m.gravityModifier = -0.35f;                                  // suben solas
            m.duration = segundos; m.loop = false;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Box; f.scale = new Vector3(tamano.x, 0.1f, tamano.z);
            var e = ps.emission; e.rateOverTime = tamano.x * tamano.z * 1.2f;
            ps.Play();
            var luz = new GameObject("Luz_Uku_Pacha").AddComponent<Light>();
            luz.transform.SetParent(ps.transform, false);
            luz.transform.localPosition = Vector3.up * 1f;
            luz.type = LightType.Point; luz.color = new Color(1f, 0.3f, 0.05f); luz.range = Mathf.Max(tamano.x, tamano.z) * 0.8f;
            luz.intensity = 3f; luz.shadows = LightShadows.None;
            Destroy(ps.gameObject, segundos + 2f);
        }

        // Emite `total` partículas repartidas en `segundos` (una ola que sale, no un estallido blanco).
        static IEnumerator Pulsos(ParticleSystem ps, float segundos, int total)
        {
            int hechas = 0;
            for (float t = 0f; t < segundos && ps != null; t += Time.deltaTime)
            {
                int toca = Mathf.CeilToInt(total * Mathf.Clamp01(t / segundos));
                if (toca > hechas) { ps.Emit(toca - hechas); hechas = toca; }
                yield return null;
            }
            if (ps != null && hechas < total) ps.Emit(total - hechas);
        }

        IEnumerator Fogonazo(Vector3 donde, float segundos)
        {
            var luz = new GameObject("Luz_Rafaga").AddComponent<Light>();
            luz.transform.position = donde;
            luz.type = LightType.Point; luz.color = colorLuz; luz.range = 10f; luz.shadows = LightShadows.None;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                luz.intensity = 6f * (1f - t / segundos);
                yield return null;
            }
            Destroy(luz.gameObject);
        }

        void Update()
        {
            bool cargando = Time.time < cargaHasta;
            foreach (var p in puntas)
            {
                if (p == null) continue;
                var e = p.emission; e.rateOverTime = cargando ? ritmoCarga : ritmoCalma;
                var m = p.main; m.startSize = cargando ? new ParticleSystem.MinMaxCurve(0.3f, 0.5f) : new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            }
            if (luzPuntas != null)
            {
                float temblor = 0.75f + Mathf.PerlinNoise(Time.time * 9f, 0.7f) * 0.5f;
                luzPuntas.intensity = (cargando ? 7f : 2f) * temblor;
            }
        }

        // Emisor de una punta del tridente: llamas que suben hacia la punta y se quedan atrás al moverse.
        ParticleSystem Punta(string nombre, Vector3 donde, Vector3 eje)
        {
            var ps = Sistema(nombre, mano, materialFuego, 200, true);
            ps.transform.position = donde;
            ps.transform.rotation = Quaternion.LookRotation(eje);
            ps.transform.localScale = Vector3.one * Escala;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);   // en calma (cargando crecen: Update)
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            m.gravityModifier = -0.35f;                                  // las llamas suben
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Cone; f.angle = 15f; f.radius = 0.04f;
            var e = ps.emission; e.rateOverTime = ritmoCalma;
            return ps;
        }

        void Nucleo(Transform padre, float tamano)
        {
            var ps = Sistema("Nucleo_Fuego", padre, materialNucleo, 1, false);
            ps.transform.localPosition = Vector3.zero;
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = 100000f; m.startSpeed = 0f; m.startSize = tamano;
            m.startColor = new Color(1f, 0.6f, 0.2f) * 2f;
            var col = ps.colorOverLifetime; col.enabled = false;
            var tam = ps.sizeOverLifetime; tam.enabled = false;
            var e = ps.emission; e.rateOverTime = 0f;
            ps.Emit(1);
        }

        void Llamas(Transform padre, float tamano, float porMetro)
        {
            var ps = Sistema("Llamas", padre, materialFuego, 300, true);
            ps.transform.localPosition = Vector3.zero;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.8f, tamano * 1.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.5f);
            m.gravityModifier = -0.3f;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = tamano * 0.3f;
            var e = ps.emission; e.rateOverTime = 25f; e.rateOverDistance = porMetro;
        }

        void Humo(Transform padre, float tamano)
        {
            var ps = Sistema("Humo", padre, materialHumo, 200, false);
            ps.transform.localPosition = Vector3.zero;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            m.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.9f, tamano * 1.5f);
            m.startSpeed = 0f;
            m.gravityModifier = -0.1f;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = tamano * 0.3f;
            var e = ps.emission; e.rateOverTime = 0f; e.rateOverDistance = 6f;
        }

        void Luz(Transform padre, float intensidad, float alcance)
        {
            var luz = new GameObject("Luz_Fuego").AddComponent<Light>();
            luz.transform.SetParent(padre, false);
            luz.type = LightType.Point; luz.color = colorLuz; luz.intensity = intensidad; luz.range = alcance; luz.shadows = LightShadows.None;
        }

        // Sistema base en espacio del mundo, tamaños en metros. Fuego: blanco-amarillo → naranja → rojo oscuro, aditivo.
        // Humo: gris oscuro, mezcla alfa.
        static ParticleSystem Sistema(string nombre, Transform padre, Material material, int maximo, bool fuego)
        {
            var go = new GameObject(nombre);
            if (padre != null) go.transform.SetParent(padre, false);
            go.transform.localScale = Vector3.one;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Local;
            m.maxParticles = maximo;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = fuego ? Color.white : new Color(0.12f, 0.1f, 0.09f, 0.75f);
            m.playOnAwake = true;
            var sh = ps.shape; sh.enabled = false;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, fuego ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f))
                                                                : new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.8f)));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            if (fuego)
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.75f, 0.35f), 0f), new GradientColorKey(new Color(1f, 0.38f, 0.06f), 0.3f), new GradientColorKey(new Color(0.5f, 0.05f, 0.01f), 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.1f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            else
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var ruido = ps.noise; ruido.enabled = true; ruido.strength = fuego ? 0.4f : 0.3f; ruido.frequency = 1.2f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }
    }
}
