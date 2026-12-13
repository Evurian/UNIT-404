using UnityEngine;
using UnityEngine.Rendering;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Noche de la arena (como ArenaAmbience del Integrante 4 en los niveles 1-4): el recorrido es el día de la cultura y,
    /// al entrar el robot en la arena del jefe, el sol baja, entra un contraluz del color de la cultura, la bruma se
    /// oscurece, el cielo pasa a color sólido, cambia el postproceso y suben brasas del suelo. Al vencer al jefe vuelve el
    /// día. A diferencia del de los niveles 1-4, el cambio es un fundido de unos segundos y se reevalúa cada fotograma, así
    /// que convive con los jefes: <see cref="oscuridad"/> deja a Camazotz apagar la caverna en su fase 2.
    /// La construye ConstructorNiveles.Paisaje.
    /// </summary>
    public class AmbienteArena : MonoBehaviour
    {
        public float arenaInicioX = 120f;
        public float arenaFinX = 160f;
        [Tooltip("Segundos del fundido entre día y noche.")]
        public float fundido = 1.5f;
        public Light sol;
        public Light contraluz;
        public Camera camara;
        public GameObject brasas;
        public Volume volumenDia;
        public Volume volumenNoche;
        [Tooltip("Luces propias de la arena (antorchas de la caverna): las apaga la oscuridad que pide un jefe.")]
        public Light[] lucesArena = new Light[0];
        float[] intensidadLuces;
        [Tooltip("Nubes y sol decorados del cielo de día: se desvanecen con la noche de la arena.")]
        public SpriteRenderer[] cielo = new SpriteRenderer[0];
        float[] alfaCielo;

        [Header("Recorrido: día de la cultura")]
        public Color solDia = Color.white;
        public float solDiaIntensidad = 1.2f;
        public Color contraluzDia = new Color(0.7f, 0.8f, 1f);
        public float contraluzDiaIntensidad = 0.25f;
        public Color ambienteDia = Color.gray;
        public Color brumaDia = Color.white;
        public float brumaDiaDensidad = 0.0055f;

        [Header("Arena: noche con el acento de la cultura")]
        public Color solNoche = new Color(0.55f, 0.62f, 0.8f);
        public float solNocheIntensidad = 0.35f;
        public Color contraluzNoche = Color.white;
        public float contraluzNocheIntensidad = 2.2f;
        public Color ambienteNoche = new Color(0.03f, 0.03f, 0.04f);
        public Color brumaNoche = new Color(0.02f, 0.015f, 0.02f);
        public float brumaNocheDensidad = 0.02f;

        [Tooltip("0-1: oscuridad extra que pide un jefe (Camazotz apaga la caverna en su fase 2).")]
        [Range(0f, 1f)] public float oscuridad;
        [Header("Oscuridad que pide un jefe")]
        [Tooltip("Segundos que tarda la caverna en apagarse o en volver.")]
        public float fundidoOscuridad = 1.2f;
        [Tooltip("Postproceso de la oscuridad (menos exposición, viñeta cerrada): su peso es la oscuridad.")]
        public Volume volumenOscuridad;
        [Tooltip("Suelos que brillan (las grietas del acento de la losa de la arena): la oscuridad los apaga casi del todo.")]
        public Renderer[] brilloSuelo = new Renderer[0];
        Color[] emisionSuelo;
        MaterialPropertyBlock bloque;

        /// <summary>Oscuridad que se ve ahora (sigue a <see cref="oscuridad"/> con un fundido).</summary>
        public float OscuridadVisible { get; private set; }

        /// <summary>0 = día, 1 = noche de la arena.</summary>
        public float Noche { get; private set; }

        bool jefeVencido;
        Transform jugador;

        void OnEnable()
        {
            GameEvents.OnBossDefeated += AlVencer;
            GameEvents.OnPlayerRespawned += AlReaparecer;
        }

        void OnDisable()
        {
            GameEvents.OnBossDefeated -= AlVencer;
            GameEvents.OnPlayerRespawned -= AlReaparecer;
        }

        void AlVencer() => jefeVencido = true;
        void AlReaparecer() => oscuridad = 0f;

        void Start()
        {
            intensidadLuces = System.Array.ConvertAll(lucesArena, l => l != null ? l.intensity : 0f);
            alfaCielo = System.Array.ConvertAll(cielo, s => s != null ? s.color.a : 0f);
            emisionSuelo = System.Array.ConvertAll(brilloSuelo, r => r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_EmissionColor")
                ? r.sharedMaterial.GetColor("_EmissionColor") : Color.black);
            Aplicar(Noche = 0f);
        }

        /// <summary>¿Toca noche? Solo con el robot dentro de la arena y el jefe vivo.</summary>
        public static bool EsNoche(float x, float inicio, float fin, bool vencido) => !vencido && x >= inicio && x <= fin;

        void Update()
        {
            if (jugador == null)
            {
                var j = GameObject.FindWithTag("Player");
                if (j != null) jugador = j.transform;
            }
            float objetivo = jugador != null && EsNoche(jugador.position.x, arenaInicioX, arenaFinX, jefeVencido) ? 1f : 0f;
            Noche = Mathf.MoveTowards(Noche, objetivo, Time.unscaledDeltaTime / Mathf.Max(0.01f, fundido));
            OscuridadVisible = Mathf.MoveTowards(OscuridadVisible, oscuridad, Time.unscaledDeltaTime / Mathf.Max(0.01f, fundidoOscuridad));
            Aplicar(Noche);
        }

        /// <summary>Aplica el ambiente para t (0 = día, 1 = noche de la arena), sin fundido.</summary>
        public void Aplicar(float t)
        {
            float oscuridad = OscuridadVisible;   // la que se ve, con fundido
            float luz = 1f - oscuridad * 0.9f;
            if (sol != null)
            {
                sol.color = Color.Lerp(solDia, solNoche, t);
                sol.intensity = Mathf.Lerp(solDiaIntensidad, solNocheIntensidad, t) * luz;
            }
            if (contraluz != null)
            {
                contraluz.color = Color.Lerp(contraluzDia, contraluzNoche, t);
                contraluz.intensity = Mathf.Lerp(contraluzDiaIntensidad, contraluzNocheIntensidad, t) * (1f - oscuridad * 0.5f);
            }
            RenderSettings.ambientLight = Color.Lerp(ambienteDia, ambienteNoche, t) * (1f - oscuridad * 0.85f);
            RenderSettings.fogColor = Color.Lerp(brumaDia, brumaNoche, t);
            RenderSettings.fogDensity = Mathf.Lerp(brumaDiaDensidad, brumaNocheDensidad, t);
            if (camara != null)
            {
                camara.clearFlags = t > 0.5f ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                camara.backgroundColor = RenderSettings.fogColor;
            }
            if (volumenDia != null) volumenDia.weight = 1f - t;
            if (volumenNoche != null) volumenNoche.weight = t;
            if (brasas != null && brasas.activeSelf != t > 0.05f) brasas.SetActive(t > 0.05f);
            if (alfaCielo != null)
                for (int i = 0; i < cielo.Length; i++)
                    if (cielo[i] != null) { var c = cielo[i].color; c.a = alfaCielo[i] * (1f - t); cielo[i].color = c; }
            if (intensidadLuces != null)
                for (int i = 0; i < lucesArena.Length; i++)
                    if (lucesArena[i] != null) lucesArena[i].intensity = intensidadLuces[i] * (1f - oscuridad * 0.9f);
            if (volumenOscuridad != null) volumenOscuridad.weight = oscuridad;
            if (emisionSuelo != null)
            {
                bloque ??= new MaterialPropertyBlock();
                for (int i = 0; i < brilloSuelo.Length; i++)
                {
                    if (brilloSuelo[i] == null) continue;
                    if (oscuridad <= 0.001f) { brilloSuelo[i].SetPropertyBlock(null); continue; }
                    brilloSuelo[i].GetPropertyBlock(bloque);
                    bloque.SetColor("_EmissionColor", emisionSuelo[i] * (1f - oscuridad * 0.9f));
                    brilloSuelo[i].SetPropertyBlock(bloque);
                }
            }
        }
    }
}
