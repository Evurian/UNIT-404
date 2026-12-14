using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Peligro del escenario anunciado: primero parpadea la marca (aviso), luego la zona golpea (tag Enemigo) y desaparece.
    /// Sirve para la lluvia de rocas de Supay, el suelo que se hunde o los golpes de área.
    /// </summary>
    public class AreaPeligro : MonoBehaviour
    {
        public float aviso = 1f;
        public float duracion = 1f;
        public Color color = new Color(1f, 0.4f, 0.1f);

        float t;
        Collider col;
        Renderer rend;

        public static AreaPeligro Crear(Vector3 centro, Vector3 tamano, float aviso, float duracion, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "AreaPeligro";
            go.transform.position = centro;
            go.transform.localScale = tamano;
            var a = go.AddComponent<AreaPeligro>();
            a.aviso = aviso; a.duracion = duracion; a.color = color;
            return a;
        }

        void Awake()
        {
            col = GetComponent<Collider>();
            col.isTrigger = true;
            col.enabled = false;
            rend = GetComponent<Renderer>();
        }

        // En Start: ya tiene el tamano y el color que le puso Crear.
        void Start() => Disenos.Peligro(gameObject, color, () => col != null && col.enabled);

        void Update()
        {
            t += LocalTime.Delta(transform.position);
            if (t < aviso)
            {
                rend.material.color = color * (0.35f + 0.35f * Mathf.Abs(Mathf.Sin(t * 10f)));
            }
            else if (!col.enabled)
            {
                col.enabled = true;
                gameObject.tag = "Enemigo";
                rend.material.color = color;
                rend.material.EnableKeyword("_EMISSION");
                rend.material.SetColor("_EmissionColor", color * 1.5f);
            }
            if (t >= aviso + duracion) Destroy(gameObject);
        }
    }
}
