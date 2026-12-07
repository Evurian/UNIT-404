using System.Collections;
using UnityEngine;

// Animacion de golpe del Pulso: destello con chispas en el punto de impacto y reaccion del enemigo
// (parpadeo blanco, encogido y empujon visual). Solo visual: no toca la fisica ni la vida del enemigo.
public class HitReaction : MonoBehaviour
{
    public float duration = 0.22f;
    public float punch = 0.18f;       // cuanto se encoge/estira al recibir el golpe
    public float knockback = 0.25f;   // desplazamiento visual en la direccion del disparo

    Coroutine running;
    Vector3 baseScale;
    Vector3 basePosition;
    bool active;

    // Agrega la reaccion al objeto que implementa IDamageable (o la reinicia si ya la tiene).
    public static void Play(Collider hit, Vector3 shotDirection)
    {
        if (hit == null) return;
        var target = hit.GetComponentInParent<IDamageable>() as Component;
        if (target == null || !target.gameObject.activeInHierarchy) return;
        var reaction = target.GetComponent<HitReaction>();
        if (reaction == null) reaction = target.gameObject.AddComponent<HitReaction>();
        reaction.Begin(shotDirection);
    }

    void Begin(Vector3 dir)
    {
        if (running != null) StopCoroutine(running);
        if (active) Restore();
        running = StartCoroutine(Run(dir.normalized));
    }

    IEnumerator Run(Vector3 dir)
    {
        active = true;
        baseScale = transform.localScale;
        basePosition = transform.localPosition;
        var renderers = GetComponentsInChildren<Renderer>();
        var saved = new MaterialPropertyBlock[renderers.Length];
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < renderers.Length; i++)
        {
            saved[i] = new MaterialPropertyBlock();
            renderers[i].GetPropertyBlock(saved[i]);
        }

        Vector3 localDir = transform.parent != null ? transform.parent.InverseTransformDirection(dir) : dir;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;                    // 0 -> 1
            float pulse = Mathf.Sin(k * Mathf.PI);     // sube y baja
            transform.localScale = baseScale * (1f - punch * pulse);
            transform.localPosition = basePosition + localDir * (knockback * pulse);

            // Blanco al inicio, vuelve a su color al final.
            Color flash = Color.Lerp(Color.white, new Color(0.3f, 1f, 1f), k);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                block.Clear();
                block.SetColor("_BaseColor", flash);
                block.SetColor("_Color", flash);
                block.SetColor("_EmissionColor", flash * (1f - k) * 2f);
                renderers[i].SetPropertyBlock(block);
            }
            yield return null;
        }

        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].SetPropertyBlock(saved[i]);
        Restore();
        running = null;
    }

    void Restore()
    {
        transform.localScale = baseScale;
        transform.localPosition = basePosition;
        active = false;
    }

    void OnDisable()
    {
        if (active) Restore();
        running = null;
    }
}

// Destello de impacto: esfera que se expande y se desvanece (encogiendose) mas chispas que salen disparadas.
public class ImpactBurst : MonoBehaviour
{
    class Spark { public Transform t; public Vector3 velocity; }

    public static void Spawn(Vector3 point, Vector3 normalOrDir, Color color, int sparks = 7, float seconds = 0.25f)
    {
        var root = new GameObject("PulseImpact");
        root.transform.position = point;
        var burst = root.AddComponent<ImpactBurst>();
        burst.Run(color, normalOrDir, sparks, seconds);
    }

    void Run(Color color, Vector3 dir, int sparkCount, float seconds)
    {
        StartCoroutine(Animate(color, dir, sparkCount, seconds));
    }

    IEnumerator Animate(Color color, Vector3 dir, int sparkCount, float seconds)
    {
        Transform flash = Primitive(color, 0.1f);
        var sparks = new Spark[sparkCount];
        for (int i = 0; i < sparkCount; i++)
        {
            // Las chispas salen en abanico contra la direccion del disparo.
            Vector3 v = (-dir.normalized + Random.insideUnitSphere * 0.9f).normalized * Random.Range(3f, 6f);
            sparks[i] = new Spark { t = Primitive(Color.Lerp(color, Color.white, 0.5f), 0.08f), velocity = v };
        }

        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            // Destello: crece rapido hasta la mitad y luego se encoge.
            float size = Mathf.Sin(k * Mathf.PI) * 0.9f + 0.1f;
            flash.localScale = Vector3.one * size;
            foreach (var s in sparks)
            {
                s.t.position += s.velocity * Time.deltaTime;
                s.velocity *= 1f - 6f * Time.deltaTime;
                s.t.localScale = Vector3.one * 0.08f * (1f - k);
            }
            yield return null;
        }
        Destroy(gameObject);
    }

    Transform Primitive(Color color, float size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * size;
        var r = go.GetComponent<Renderer>();
        r.material.color = color;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }
}
