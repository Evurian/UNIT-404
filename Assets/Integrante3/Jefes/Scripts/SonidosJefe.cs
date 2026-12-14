using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Sonidos de un jefe de los niveles 5-8: los clips de Assets/Integrante3/Audio/Jefes (generados con
    /// Audio/Herramientas~/generar_sonidos.py), buscados por su nombre de archivo ("camazotz_chillido"). Lo pone
    /// ConstructorNiveles.Jefe; JefeBase.Sonar lo usa. Sin este componente los jefes funcionan igual, en silencio.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SonidosJefe : MonoBehaviour
    {
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volumen = 0.85f;
        [Tooltip("Segundos mínimos entre dos veces el mismo sonido (evita que se amontonen, p. ej. varios golpes seguidos).")]
        public float separacionMinima = 0.08f;

        AudioSource fuente;
        Dictionary<string, AudioClip> porNombre;
        readonly Dictionary<string, float> ultimaVez = new Dictionary<string, float>();

        void Awake() => Preparar();

        void Preparar()
        {
            if (fuente == null)
            {
                fuente = GetComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.spatialBlend = 0f;   // la cámara sigue al robot: el jefe siempre está cerca, se oye igual en toda la arena
            }
            if (porNombre == null)
            {
                porNombre = new Dictionary<string, AudioClip>();
                foreach (var c in clips) if (c != null) porNombre[c.name] = c;
            }
        }

        public bool Tiene(string nombre) { Preparar(); return porNombre.ContainsKey(nombre); }

        /// <summary>Reproduce el clip `nombre` (sin extensión); con `retardo`, pasados esos segundos.</summary>
        public void Reproducir(string nombre, float escalaVolumen = 1f, float retardo = 0f)
        {
            if (!Application.isPlaying) return;
            Preparar();
            if (!porNombre.TryGetValue(nombre, out var clip)) return;
            if (retardo > 0f) { StartCoroutine(Diferido(clip, escalaVolumen, retardo)); return; }
            if (ultimaVez.TryGetValue(nombre, out var t) && Time.time - t < separacionMinima) return;
            ultimaVez[nombre] = Time.time;
            fuente.PlayOneShot(clip, volumen * escalaVolumen);
        }

        AudioSource fuenteBucle;
        Coroutine fundidoBucle;

        /// <summary>Enciende (con fundido) un bucle continuo, p. ej. la presencia de la forma real; null o "" lo apaga.</summary>
        public void Bucle(string nombre, float escalaVolumen = 1f, float segundos = 1.5f)
        {
            if (!Application.isPlaying) return;
            Preparar();
            AudioClip clip = null;
            if (!string.IsNullOrEmpty(nombre) && !porNombre.TryGetValue(nombre, out clip)) return;
            if (fuenteBucle == null)
            {
                fuenteBucle = gameObject.AddComponent<AudioSource>();
                fuenteBucle.loop = true; fuenteBucle.playOnAwake = false; fuenteBucle.spatialBlend = 0f; fuenteBucle.volume = 0f;
            }
            if (fundidoBucle != null) StopCoroutine(fundidoBucle);
            fundidoBucle = StartCoroutine(FundirBucle(clip, clip != null ? volumen * escalaVolumen : 0f, segundos));
        }

        public bool BucleSonando => fuenteBucle != null && fuenteBucle.isPlaying && fuenteBucle.volume > 0f;

        IEnumerator FundirBucle(AudioClip clip, float destino, float segundos)
        {
            if (clip != null && fuenteBucle.clip != clip)
            {
                fuenteBucle.clip = clip;
                fuenteBucle.Play();
            }
            float desde = fuenteBucle.volume;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                fuenteBucle.volume = Mathf.Lerp(desde, destino, t / segundos);
                yield return null;
            }
            fuenteBucle.volume = destino;
            if (destino <= 0f) { fuenteBucle.Stop(); fuenteBucle.clip = null; }
            fundidoBucle = null;
        }

        IEnumerator Diferido(AudioClip clip, float escalaVolumen, float retardo)
        {
            yield return new WaitForSeconds(retardo);
            fuente.PlayOneShot(clip, volumen * escalaVolumen);
        }
    }
}
