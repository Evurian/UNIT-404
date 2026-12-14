using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Sonido ambiente de los niveles 5-8: un bucle para el recorrido (el de la cultura) y otro para la arena del jefe.
    /// Pasa de uno a otro con la misma noche de la arena (<see cref="AmbienteArena.Noche"/>): al entrar en la arena se
    /// funde al de tensión y al vencer al jefe vuelve el del recorrido. Lo construye ConstructorNiveles.Paisaje.
    /// </summary>
    public class AmbienteSonoro : MonoBehaviour
    {
        public AudioClip recorrido;
        public AudioClip arena;
        [Range(0f, 1f)] public float volumenRecorrido = 0.45f;
        [Range(0f, 1f)] public float volumenArena = 0.5f;
        public AmbienteArena ambiente;

        AudioSource fuenteRecorrido, fuenteArena;

        void Start()
        {
            if (ambiente == null) ambiente = FindFirstObjectByType<AmbienteArena>();
            fuenteRecorrido = Fuente(recorrido);
            fuenteArena = Fuente(arena);
            Update();
        }

        AudioSource Fuente(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            if (clip != null) s.Play();
            return s;
        }

        void Update()
        {
            if (fuenteRecorrido == null) return;
            float noche = ambiente != null ? ambiente.Noche : 0f;
            fuenteRecorrido.volume = volumenRecorrido * (1f - noche);
            fuenteArena.volume = volumenArena * noche;
        }
    }
}
