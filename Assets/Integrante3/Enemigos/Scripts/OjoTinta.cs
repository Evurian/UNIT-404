using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Ojo de tinta del nivel 8 (GDD §9.8): la gota flota despacio y el globo ocular (el iris) mira hacia donde apunta la
    /// visión de su Observador; cuando ve al robot, lo sigue con el ojo (el iris se enciende con ObservadorVisual).
    /// La gota y sus goterones no giran con la mirada: cuelgan siempre hacia abajo.
    /// </summary>
    public class OjoTinta : MonoBehaviour
    {
        [Tooltip("Modelo entero (gota y ojo): sube y baja.")]
        public Transform cuerpo;
        [Tooltip("Globo ocular (pivote en su centro): gira hacia el robot.")]
        public Transform globo;
        [Tooltip("Vacío 'Frente' del modelo: marca hacia dónde mira el ojo en reposo.")]
        public Transform frente;
        public Observador observador;

        public float flotacion = 0.12f;
        public float periodo = 2.8f;
        [Tooltip("Ángulo máximo que el ojo se aparta de su frente.")]
        public float giroMaximo = 80f;
        public float velocidadMirada = 5f;

        Vector3 baseCuerpo;
        Quaternion reposoGlobo;
        Vector3 frenteLocal;          // frente en el espacio del padre del globo
        Transform jugador;
        float fase, buscarJugador;

        void Start()
        {
            fase = Random.value * 10f;
            if (cuerpo != null) baseCuerpo = cuerpo.localPosition;
            if (globo != null)
            {
                reposoGlobo = globo.localRotation;
                Vector3 f = frente != null ? frente.position - globo.position : -transform.right;
                f.y = 0f;
                frenteLocal = globo.parent != null ? globo.parent.InverseTransformDirection(f.normalized) : f.normalized;
            }
        }

        void Update()
        {
            float t = Time.time + fase;
            if (cuerpo != null) cuerpo.localPosition = baseCuerpo + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / periodo) * flotacion);
            if (globo == null) return;

            Vector3 objetivo = DireccionVagando(t);
            if (observador != null && observador.isActiveAndEnabled && globo.parent != null)
                objetivo = globo.parent.InverseTransformDirection(observador.transform.forward);   // el ojo va con su visión
            if (observador != null && observador.ViendoAlJugador && BuscarJugador())
            {
                Vector3 d = jugador.position - globo.position;
                if (d.sqrMagnitude > 0.01f && globo.parent != null) objetivo = globo.parent.InverseTransformDirection(d.normalized);
            }
            objetivo = Vector3.RotateTowards(frenteLocal, objetivo, giroMaximo * Mathf.Deg2Rad, 0f);
            Quaternion meta = Quaternion.FromToRotation(frenteLocal, objetivo) * reposoGlobo;
            globo.localRotation = Quaternion.Slerp(globo.localRotation, meta, 1f - Mathf.Exp(-velocidadMirada * Time.deltaTime));
        }

        // Mirada en reposo: se mueve lenta y suave alrededor del frente.
        Vector3 DireccionVagando(float t)
        {
            float yaw = (Mathf.PerlinNoise(t * 0.25f, fase) - 0.5f) * 70f;
            float pitch = (Mathf.PerlinNoise(fase, t * 0.2f) - 0.5f) * 30f;
            Vector3 arriba = globo.parent != null ? globo.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            Vector3 lado = Vector3.Cross(arriba, frenteLocal).normalized;
            return Quaternion.AngleAxis(yaw, arriba) * Quaternion.AngleAxis(pitch, lado) * frenteLocal;
        }

        bool BuscarJugador()
        {
            if (jugador != null) return true;
            if (Time.time < buscarJugador) return false;
            buscarJugador = Time.time + 1f;
            var g = GameObject.FindWithTag("Player");
            jugador = g != null ? g.transform : null;
            return jugador != null;
        }
    }
}
