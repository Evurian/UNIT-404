using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>Criatura invocada (murciélagos, amarus): persigue al jugador; tag Enemigo, IDamageable e IStunnable.</summary>
    public class EsbirroJefe : MonoBehaviour, IDamageable, IStunnable
    {
        public float velocidad = 3.5f;
        public float vida = 2f;
        public float vidaUtil = 20f;

        Transform jugador;
        float aturdido, edad;

        public static EsbirroJefe Crear(Vector3 pos, Color color, float velocidad, float vida)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Esbirro";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.7f;
            go.tag = "Enemigo";
            int capa = LayerMask.NameToLayer("Enemigo");
            if (capa >= 0) go.layer = capa;
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.GetComponent<Renderer>().material.color = color;
            var e = go.AddComponent<EsbirroJefe>();
            e.velocidad = velocidad; e.vida = vida;
            return e;
        }

        void Update()
        {
            edad += Time.deltaTime;
            if (edad > vidaUtil) { Destroy(gameObject); return; }
            if (aturdido > 0f) { aturdido -= Time.deltaTime; return; }
            if (jugador == null) { var j = GameObject.FindWithTag("Player"); if (j == null) return; jugador = j.transform; }
            float dt = LocalTime.Delta(transform.position);
            transform.position = Vector3.MoveTowards(transform.position, jugador.position + Vector3.up * 0.5f, velocidad * dt);
            transform.position += Vector3.up * Mathf.Sin(edad * 6f) * 0.5f * dt;
        }

        public void TakeDamage(float cantidad) { vida -= cantidad; if (vida <= 0f) Destroy(gameObject); }
        public void Stun(float segundos) => aturdido = segundos;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.CompareTag("Player")) Destroy(gameObject, 0.05f);   // golpea una vez y se deshace
        }
    }
}
