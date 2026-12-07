using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Proyectil de jefe: capa Proyectil y tag Enemigo (golpea al jugador según el contrato del Integrante 1).
    /// IReflectable: el Escudo espejo lo devuelve; entonces deja de dañar al jugador y daña a los IDamageable.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class ProyectilJefe : MonoBehaviour, IReflectable
    {
        public Vector3 velocidad;
        public bool gravedad;
        public float vidaUtil = 7f;
        public float danoReflejado = 3f;
        public bool Reflejado { get; private set; }

        float edad;

        public static ProyectilJefe Crear(Vector3 desde, Vector3 velocidad, float tamano, Color color, bool gravedad, float danoReflejado)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ProyectilJefe";
            go.transform.position = desde;
            go.transform.localScale = Vector3.one * tamano;
            int capa = LayerMask.NameToLayer("Proyectil");
            if (capa >= 0) go.layer = capa;
            go.tag = "Enemigo";
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<Rigidbody>().isKinematic = true;
            var r = go.GetComponent<Renderer>();
            r.material.color = color;
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", color * 2f);
            var p = go.AddComponent<ProyectilJefe>();
            p.velocidad = velocidad; p.gravedad = gravedad; p.danoReflejado = danoReflejado;
            return p;
        }

        void Update()
        {
            float dt = LocalTime.Delta(transform.position);
            if (gravedad) velocidad += Physics.gravity * dt;
            transform.position += velocidad * dt;
            edad += Time.deltaTime;
            if (edad > vidaUtil) Destroy(gameObject);
        }

        public void Reflect(Vector3 nuevaDireccion)
        {
            Reflejado = true;
            gravedad = false;
            gameObject.tag = "Untagged";
            velocidad = nuevaDireccion.normalized * Mathf.Max(velocidad.magnitude, 12f);
            edad = 0f;
        }

        /// <summary>Lo usan los espejos de Tezcatlipoca: cambia la dirección sin dejar de ser enemigo.</summary>
        public void Rebotar(Vector3 nuevaDireccion) => velocidad = nuevaDireccion.normalized * velocidad.magnitude;

        void OnTriggerEnter(Collider otro)
        {
            if (Reflejado)
            {
                var d = otro.GetComponentInParent<IDamageable>();
                if (d != null && !otro.CompareTag("Player")) { d.TakeDamage(danoReflejado); Destroy(gameObject); }
                return;
            }
            if (otro.CompareTag("Player")) { Destroy(gameObject, 0.02f); return; }
            if (!otro.isTrigger && otro.GetComponentInParent<JefeBase>() == null && otro.GetComponentInParent<EspejoRebote>() == null)
                Destroy(gameObject);
        }
    }
}
