using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Trigger bajo todo el nivel. Con el robot del Integrante 1 usa su reaparición (último punto de control);
    /// con cualquier otro objeto Player lo devuelve al último punto de control que pasó, o al inicio.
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
            // Con la pantalla "Sistema caído" del Integrante 4 en la escena, es ella quien reaparece al jugador.
            var pantalla = FindFirstObjectByType<FallScreen>();
            if (pantalla != null) { pantalla.Show(cuerpo); return; }
            // Robot del Integrante 1: caer al vacío es una muerte (GDD 5.6); su PlayerRespawn devuelve vidas y
            // combustible y lanza OnPlayerRespawned para que el jefe vuelva a la fase 1.
            var reaparicion = cuerpo.GetComponent<PlayerRespawn>();
            if (reaparicion != null) { reaparicion.RespawnNow(true); return; }
            Transform destino = ultimo >= 0 ? puntosControl[ultimo] : inicio;
            if (destino == null) return;
            cuerpo.position = destino.position + Vector3.up * 1.5f;
            if (otro.attachedRigidbody != null) otro.attachedRigidbody.linearVelocity = Vector3.zero;
        }
    }
}
