using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Terreno a los costados del camino: se puede pisar (tiene suelo un poco más bajo que el camino), pero quema. Al
    /// entrar quita una vida y, mientras el robot siga dentro, otra cada `intervalo` segundos; cada golpe le da un pequeño
    /// salto hacia arriba para que pueda volver al camino. Respeta la invulnerabilidad del robot (PlayerHealth).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SueloPeligroso : MonoBehaviour
    {
        public float intervalo = 1.2f;
        public float rebote = 4f;
        [Tooltip("Altura de la cara de arriba del suelo que pisa el robot.")]
        public float superficie;

        float siguiente;

        void OnTriggerEnter(Collider otro) => Golpear(otro);
        void OnTriggerStay(Collider otro) => Golpear(otro);

        void Golpear(Collider otro)
        {
            if (Time.time < siguiente) return;
            var rb = otro.attachedRigidbody;
            Transform cuerpo = rb != null ? rb.transform : otro.transform;
            if (!cuerpo.CompareTag("Player")) return;
            var vida = cuerpo.GetComponent<PlayerHealth>();
            if (vida == null) return;
            siguiente = Time.time + intervalo;
            vida.TakeHit();
            if (rb != null && !rb.isKinematic && rebote > 0f)
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, rebote), rb.linearVelocity.z);
        }
    }
}
