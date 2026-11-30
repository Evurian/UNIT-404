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
}
