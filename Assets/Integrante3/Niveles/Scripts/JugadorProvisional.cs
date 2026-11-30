using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Sustituto de UNIT-404 para probar los niveles 5 a 8 mientras el robot del Integrante 1
    /// no esté en esta rama. Se borra solo si aparece otro objeto con tag Player.
    /// WASD mueve (relativo a la cámara), Espacio impulsa hacia arriba.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class JugadorProvisional : MonoBehaviour
    {
        public float velocidad = 8f;
        public float impulso = 22f;
        public float subidaMaxima = 7f;

        Rigidbody cuerpo;

        void Awake()
        {
            cuerpo = GetComponent<Rigidbody>();
            cuerpo.constraints = RigidbodyConstraints.FreezeRotation;
        }

        IEnumerator Start()
        {
            yield return null;
            foreach (var otro in GameObject.FindGameObjectsWithTag("Player"))
                if (otro != gameObject) { Destroy(gameObject); yield break; }
        }

        void FixedUpdate()
        {
            float yaw = 0f;
            var cam = Camera.main != null ? Camera.main.GetComponent<CamaraTerceraPersona>() : null;
            if (cam != null && cam.enabled) yaw = cam.yaw;
            Vector3 entrada = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.ClampMagnitude(entrada, 1f);
            Vector3 v = cuerpo.linearVelocity;
            v.x = dir.x * velocidad;
            v.z = dir.z * velocidad;
            if (Input.GetKey(KeyCode.Space)) v.y = Mathf.Min(v.y + impulso * Time.fixedDeltaTime, subidaMaxima);
            cuerpo.linearVelocity = v;
        }
    }
}
