using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Espejo de obsidiana de Tezcatlipoca (fase 3): los rayos que lo tocan rebotan hacia el jugador.
    /// Se puede destruir (IDamageable); al romperse quita vida al jefe y acorta la fase 3 (GDD §8.6).
    /// </summary>
    public class EspejoRebote : MonoBehaviour, IDamageable
    {
        public float vida = 3f;
        public JefeBase duenio;
        public float danoAlDuenio = 6f;

        public static EspejoRebote Crear(Vector3 pos, JefeBase duenio)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "EspejoObsidiana";
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.6f, 0.08f, 1.6f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.GetComponent<Renderer>().material.color = new Color(0.08f, 0.05f, 0.12f);
            var e = go.AddComponent<EspejoRebote>();
            e.duenio = duenio;
            Disenos.Espejo(go);
            return e;
        }

        void OnTriggerEnter(Collider otro)
        {
            var p = otro.GetComponent<ProyectilJefe>();
            if (p == null || p.Reflejado) return;
            var j = GameObject.FindWithTag("Player");
            if (j != null) p.Rebotar(j.transform.position - transform.position);
        }

        public void TakeDamage(float cantidad)
        {
            vida -= cantidad;
            if (vida > 0f) return;
            if (duenio != null) duenio.DanoDirecto(danoAlDuenio);
            Destroy(gameObject);
        }
    }
}
