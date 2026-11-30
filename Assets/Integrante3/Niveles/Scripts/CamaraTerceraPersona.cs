using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Cámara de prueba para los niveles 3D 5 a 8: detrás del jugador provisional, el ratón la orbita.
    /// Se apaga sola si el jugador no es el provisional (el robot real trae su propia cámara).
    /// </summary>
    public class CamaraTerceraPersona : MonoBehaviour
    {
        public Transform objetivo;
        public float distancia = 9f;
        public float altura = 1.5f;
        public float yaw;
        public float pitch = 20f;
        public float sensibilidad = 3f;
        public float suavizado = 10f;

        void LateUpdate()
        {
            if (objetivo == null)
            {
                var jugador = GameObject.FindWithTag("Player");
                if (jugador == null) return;
                objetivo = jugador.transform;
            }
            if (objetivo.GetComponent<JugadorProvisional>() == null) { enabled = false; return; }

            yaw += Input.GetAxis("Mouse X") * sensibilidad;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensibilidad, -10f, 60f);
            Vector3 foco = objetivo.position + Vector3.up * altura;
            Vector3 meta = foco + Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 0f, -distancia);
            transform.position = Vector3.Lerp(transform.position, meta, 1f - Mathf.Exp(-suavizado * Time.deltaTime));
            transform.rotation = Quaternion.LookRotation(foco - transform.position, Vector3.up);
        }
    }
}
