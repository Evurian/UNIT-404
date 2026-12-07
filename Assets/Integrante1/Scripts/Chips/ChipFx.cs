using UnityEngine;

// Efectos provisionales (esferas de color) hasta que llegue el arte final de los chips.
public static class ChipFx
{
    public static GameObject Sphere(Vector3 position, float radius, Color color, float seconds, Transform follow = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ChipFx";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = position;
        go.transform.localScale = Vector3.one * radius * 2f;
        if (follow != null) go.transform.SetParent(follow, true);
        var r = go.GetComponent<Renderer>();
        r.material.color = color;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.Destroy(go, seconds);
        return go;
    }

    // Reproduce un modelo animado (FBX con clip Legacy exportado de Blender) siguiendo a 'follow'.
    // De cara a la camara; se destruye al terminar el clip. Devuelve null si no hay modelo.
    public static GameObject PlayModel(GameObject prefab, Transform follow, float fallbackSeconds = 1f)
    {
        if (prefab == null || follow == null) return null;

        Quaternion rot = Quaternion.identity;
        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 away = Vector3.ProjectOnPlane(follow.position - cam.transform.position, Vector3.up);
            if (away.sqrMagnitude > 0.001f) rot = Quaternion.LookRotation(away.normalized, Vector3.up);
        }

        var go = Object.Instantiate(prefab, follow.position, rot);
        go.name = "ChipFx_" + prefab.name;
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<FollowPosition>().target = follow;

        float seconds = fallbackSeconds;
        var anim = go.GetComponentInChildren<Animation>();
        if (anim != null)
        {
            AnimationClip clip = anim.clip;
            if (clip == null) foreach (AnimationState st in anim) { clip = st.clip; break; }
            if (clip != null)
            {
                clip.wrapMode = WrapMode.Once;
                anim.Play(clip.name);
                seconds = clip.length;
            }
        }
        Object.Destroy(go, seconds + 0.05f);
        return go;
    }
}

// Mantiene un efecto sobre el objetivo sin heredar su rotacion (el robot se inclina al volar).
public class FollowPosition : MonoBehaviour
{
    public Transform target;
    void LateUpdate()
    {
        if (target == null) { Destroy(gameObject); return; }
        transform.position = target.position;
    }
}
