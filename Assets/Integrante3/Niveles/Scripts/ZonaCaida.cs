using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Trigger bajo todo el nivel: si el jugador cae, vuelve al último punto de control que tocó
    /// (o al inicio). Provisional hasta integrar la reaparición del Integrante 1.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ZonaCaida : MonoBehaviour
    {
        public Transform inicio;
        public Transform[] puntosControl;

        static int ultimo = -1;

        void OnEnable() => ultimo = -1;

        void Update()
        {
            var jugador = GameObject.FindWithTag("Player");
            if (jugador == null || puntosControl == null) return;
            for (int i = ultimo + 1; i < puntosControl.Length; i++)
                if (puntosControl[i] != null && jugador.transform.position.x >= puntosControl[i].position.x) ultimo = i;
        }

        void OnTriggerEnter(Collider otro)
        {
            Transform cuerpo = otro.attachedRigidbody != null ? otro.attachedRigidbody.transform : otro.transform;
            if (!cuerpo.CompareTag("Player")) return;
            Transform destino = ultimo >= 0 ? puntosControl[ultimo] : inicio;
            if (destino == null) return;
            cuerpo.position = destino.position + Vector3.up * 1.5f;
            if (otro.attachedRigidbody != null) otro.attachedRigidbody.linearVelocity = Vector3.zero;
        }
    }
}
