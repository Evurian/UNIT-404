using UnityEngine;

// Disparo de Pulso. No usa collider propio: avanza con SphereCast para no atravesar enemigos a alta velocidad
// y no depender de la matriz de colisiones entre capas.
public class PulseProjectile : MonoBehaviour
{
    public float speed = 28f;
    public float lifetime = 2.5f;
    public float radius = 0.25f;
    public float damage = 1f;
    public float homingTurnRate = 6f;   // rad/s hacia el objetivo fijado

    Vector3 direction;
    Transform owner;
    Transform homingTarget;
    bool planar;   // 2.5D: se queda en Z = 0
    float dieAt;

    // visual: malla del disparo (UNIT404_Pulso.fbx, alargada hacia +Z). Sin ella se usa una esfera.
    public static PulseProjectile Spawn(Vector3 position, Vector3 dir, float damage, Transform owner, Transform homingTarget, bool planar, GameObject visual = null)
    {
        GameObject go;
        if (visual != null)
        {
            go = new GameObject("Pulso");
            var mesh = Instantiate(visual, go.transform);
            mesh.transform.localPosition = Vector3.zero;
            mesh.transform.localRotation = Quaternion.identity;
            foreach (var c in mesh.GetComponentsInChildren<Collider>()) { c.enabled = false; Destroy(c); }
            foreach (var mr in mesh.GetComponentsInChildren<Renderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Pulso";
            // Desactivado ya: Destroy espera al final del cuadro y, si el pulso avanza antes, su
            // SphereCast choca con su propio collider y desaparece sin hacer dano.
            var propio = go.GetComponent<Collider>();
            propio.enabled = false;
            Object.Destroy(propio);
            go.transform.localScale = Vector3.one * 0.35f;
            var r = go.GetComponent<Renderer>();
            r.material.color = new Color(0.3f, 1f, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        go.transform.position = position;
        go.transform.rotation = Quaternion.LookRotation(dir);

        var p = go.AddComponent<PulseProjectile>();
        p.direction = dir.normalized;
        p.damage = damage;
        p.owner = owner;
        p.homingTarget = homingTarget;
        p.planar = planar;
        p.dieAt = Time.time + p.lifetime;
        return p;
    }

    void Update()
    {
        if (Time.time >= dieAt) { Destroy(gameObject); return; }

        if (homingTarget != null && homingTarget.gameObject.activeInHierarchy)
        {
            Vector3 to = (TargetLock.CenterOf(homingTarget) - transform.position).normalized;
            direction = Vector3.RotateTowards(direction, to, homingTurnRate * Time.deltaTime, 0f);
        }
        if (planar) { direction.z = 0f; direction.Normalize(); }

        float step = speed * Time.deltaTime;
        if (step <= 0f) return;

        var hits = Physics.SphereCastAll(transform.position, radius, direction, step, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (owner != null && hit.transform.IsChildOf(owner)) continue;

            bool damaged = ChipDamage.Apply(hit.collider, damage);
            if (damaged || !hit.collider.isTrigger)
            {
                Vector3 at = hit.point == Vector3.zero ? transform.position : hit.point;   // punto 0 si ya estaba dentro
                ImpactBurst.Spawn(at, direction, new Color(0.3f, 1f, 1f));
                if (damaged) HitReaction.Play(hit.collider, direction);
                Destroy(gameObject);
                return;
            }
        }
        transform.position += direction * step;
        transform.rotation = Quaternion.LookRotation(direction);
    }
}
