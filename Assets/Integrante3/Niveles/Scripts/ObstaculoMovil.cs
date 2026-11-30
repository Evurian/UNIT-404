using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>Obstáculo que va y viene entre su posición inicial y inicial + recorrido (canoas, estanterías, rocas).</summary>
    public class ObstaculoMovil : MonoBehaviour
    {
        public Vector3 recorrido = Vector3.right * 4f;
        public float velocidad = 2f;
        public float desfase;

        Vector3 origen;

        void Awake() => origen = transform.position;

        void Update()
        {
            float largo = recorrido.magnitude;
            if (largo <= 0f) return;
            float t = Mathf.PingPong(Time.time * velocidad + desfase * largo, largo) / largo;
            transform.position = origen + recorrido * Mathf.SmoothStep(0f, 1f, t);
        }
    }
}
