using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Guerreros incas con honda (nivel 7): EnemigoHumano (Integrante 2) dispara siempre una flecha; este componente, en la
    /// misma cápsula, cambia cada flecha recién disparada por su dueño por una piedra que gira en el aire. El proyectil es
    /// el mismo (golpea igual y el Escudo espejo la devuelve): solo cambian su aspecto y su collider.
    /// </summary>
    [RequireComponent(typeof(EnemigoHumano))]
    public class PiedraHonda : MonoBehaviour
    {
        public float tamano = 0.24f;
        public Color colorPiedra = new Color(0.47f, 0.45f, 0.42f);
        [Tooltip("Vueltas por segundo de la piedra.")]
        public float giro = 2.5f;

        EnemigoHumano enemigo;
        static Material material;

        void Awake() => enemigo = GetComponent<EnemigoHumano>();

        void LateUpdate()
        {
            if (enemigo == null) return;
            var e = enemigo.EstadoActual;
            if (e == EnemigoHumano.Estado.Ataca || e == EnemigoHumano.Estado.Espera) Revisar();
        }

        /// <summary>Convierte en piedra las flechas de este enemigo que aún no lo son. Devuelve cuántas cambió.</summary>
        public int Revisar()
        {
            int n = 0;
            foreach (var p in FindObjectsByType<global::ProyectilJefe>(FindObjectsSortMode.None))
                if (p.name == "Flecha" && p.Dueno == transform) { Piedra(p); n++; }
            return n;
        }

        void Piedra(global::ProyectilJefe p)
        {
            p.name = "PiedraHonda";
            for (int i = p.transform.childCount - 1; i >= 0; i--) Destroy(p.transform.GetChild(i).gameObject);
            var cap = p.GetComponent<CapsuleCollider>();
            if (cap != null) { cap.direction = 2; cap.radius = tamano * 0.75f; cap.height = tamano * 1.5f; }

            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "PiedraHonda" };
                material.color = colorPiedra;
                material.SetFloat("_Smoothness", 0.1f);
            }
            var roca = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(roca.GetComponent<Collider>());
            roca.name = "Piedra";
            roca.transform.SetParent(p.transform, false);
            roca.transform.localScale = new Vector3(tamano, tamano * 0.8f, tamano * 0.9f);
            roca.transform.localRotation = Random.rotation;
            var r = roca.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            roca.AddComponent<GiroPiedra>().vueltas = giro;
        }
    }

    /// <summary>La piedra de la honda gira mientras vuela.</summary>
    public class GiroPiedra : MonoBehaviour
    {
        public float vueltas = 2.5f;
        void Update() => transform.Rotate(new Vector3(1f, 0.3f, 0.2f), vueltas * 360f * Time.deltaTime, Space.Self);
    }
}
