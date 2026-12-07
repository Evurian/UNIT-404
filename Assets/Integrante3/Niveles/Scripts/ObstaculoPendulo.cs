using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>Se balancea alrededor de su pivote (lianas mayas, puentes de cuerda incas).</summary>
    public class ObstaculoPendulo : MonoBehaviour
    {
        public float angulo = 35f;
        public float periodo = 3f;
        public Vector3 eje = Vector3.forward;
        public float desfase;

        Quaternion inicio;

        void Awake() => inicio = transform.localRotation;

        void Update()
        {
            float a = angulo * Mathf.Sin((Time.time / periodo + desfase) * 2f * Mathf.PI);
            transform.localRotation = inicio * Quaternion.AngleAxis(a, eje);
        }
    }
}
