using System.Linq;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Encierro de la arena de los jefes 5 a 8, como el PuertaArena del Integrante 2 en los niveles 1 a 4: mientras el jefe
    /// pelea, dos paredes (entrada y salida) impiden saltarse la pelea. Se cierran solo cuando el robot ya está bien dentro,
    /// para no empujarlo, y se abren si el jefe se reinicia (el robot murió) o cae derrotado.
    /// Una cortina dorada translúcida marca cada pared. Las paredes van en la capa Ignore Raycast: chocan con el robot, pero
    /// la cámara 3D (que se acerca al chocar con un muro) no se pega a él cuando pelea junto a la entrada.
    /// </summary>
    public class EncierroArena : MonoBehaviour
    {
        public JefeBase jefe;
        [Tooltip("Material translúcido de la cortina que marca cada pared.")]
        public Material materialBarrera;
        [Tooltip("Alto de la cortina sobre el suelo de cada lado.")]
        public float altoCortina = 16f;
        [Tooltip("Ancho (Z) de la cortina; 0 = todo el ancho de la arena. En la caverna, el de la boca del camino.")]
        public float anchoCortina = 0f;

        // Grosor de cada pared; el robot debe pasar este margen dentro de la arena para que se cierren.
        public const float Grosor = 2f, Margen = 1.5f;
        // Las paredes cubren de sobra el alto y el fondo del nivel (los límites del nivel quedan dentro).
        const float AltoPared = 200f, FondoPared = 200f;
        const int CapaIgnoreRaycast = 2;

        GameObject paredes;
        Transform jugador;
        float buscarJugador;

        public bool Cerrada => paredes != null && paredes.activeSelf;

        // Al reaparecer el robot se abre en el acto (el jefe vuelve a la fase 1); si reaparece dentro, se cierra al volver a pelear.
        void OnEnable() => GameEvents.OnPlayerRespawned += Abrir;
        void OnDisable() => GameEvents.OnPlayerRespawned -= Abrir;
        void Abrir() { if (paredes != null) paredes.SetActive(false); }

        void Start()
        {
            if (jefe == null) jefe = FindFirstObjectByType<JefeBase>();
            if (jefe == null) { enabled = false; return; }
            paredes = new GameObject("ParedesArena");
            paredes.transform.SetParent(transform, false);
            Pared("ParedArena_Entrada", jefe.arenaInicioX - Grosor / 2f, +1f);
            Pared("ParedArena_Salida", jefe.arenaFinX + Grosor / 2f, -1f);
            paredes.SetActive(false);
        }

        void Update()
        {
            if (jefe == null || paredes == null) return;
            bool pelea = jefe.Activo && !jefe.Derrotado;
            if (!pelea) { if (Cerrada) paredes.SetActive(false); return; }
            if (Cerrada || !BuscarJugador()) return;
            float x = jugador.position.x;
            if (x > jefe.arenaInicioX + Margen && x < jefe.arenaFinX - Margen) paredes.SetActive(true);
        }

        // haciaDentro: +1 si la arena queda en +X de la pared (entrada), -1 si queda en -X (salida).
        void Pared(string nombre, float x, float haciaDentro)
        {
            float suelo = Suelo(x + haciaDentro * (Grosor + 0.5f));
            var go = new GameObject(nombre) { layer = CapaIgnoreRaycast };
            go.transform.SetParent(paredes.transform, false);
            go.transform.position = new Vector3(x, suelo, 0f);
            go.AddComponent<BoxCollider>().size = new Vector3(Grosor, AltoPared, FondoPared);

            if (materialBarrera == null) return;
            var cortina = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cortina.name = "Barrera";
            Destroy(cortina.GetComponent<Collider>());
            cortina.layer = CapaIgnoreRaycast;
            cortina.transform.SetParent(go.transform, false);
            // delgada y un poco por delante de la pared, dentro de la arena: si quedara en el plano de un muro del nivel
            // (los frentes de roca de la caverna) los dos se pisarían y parpadearía
            const float grosorCortina = 0.08f, separacion = 0.2f;
            float ancho = anchoCortina > 0f ? anchoCortina : Mathf.Max(2f, jefe.arenaMedioZ * 2f);
            cortina.transform.localPosition = new Vector3(haciaDentro * (Grosor / 2f + separacion + grosorCortina / 2f), altoCortina / 2f - 1f, 0f);
            cortina.transform.localScale = new Vector3(grosorCortina, altoCortina, ancho);
            var r = cortina.GetComponent<Renderer>();
            r.sharedMaterial = materialBarrera;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // El primer suelo (capa Entorno) de arriba abajo en esa X, saltando el techo de los límites y el de la caverna.
        static float Suelo(float x)
        {
            int entorno = LayerMask.GetMask("Entorno");
            var hits = Physics.RaycastAll(new Vector3(x, 60f, 0f), Vector3.down, 120f, entorno == 0 ? ~0 : entorno, QueryTriggerInteraction.Ignore)
                .Where(h => h.transform.root.name != "Limites" && !h.collider.name.StartsWith("Techo"))
                .OrderBy(h => h.distance).ToArray();
            return hits.Length > 0 ? hits[0].point.y : 0f;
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
