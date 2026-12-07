using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>Zona de viento: empuja al jugador en una dirección constante mientras está dentro.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ZonaViento : MonoBehaviour
    {
        public Vector3 fuerza = new Vector3(0f, 0f, 12f);

        void OnTriggerStay(Collider otro)
        {
            var rb = otro.attachedRigidbody;
            if (rb != null && rb.CompareTag("Player")) rb.AddForce(fuerza, ForceMode.Acceleration);
        }
    }
}
