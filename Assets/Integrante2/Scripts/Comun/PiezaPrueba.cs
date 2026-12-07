using UnityEngine;

// Piezas visuales de los sustitutos (ojos, antorchas, armas...) mientras no exista el arte final.
// Sin collider y con el tamano en metros del mundo aunque el padre este escalado.
public static class PiezaPrueba
{
    public static GameObject Crear(PrimitiveType tipo, string nombre, Transform padre, Vector3 posicionLocal, Vector3 tamano)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Collider col = go.GetComponent<Collider>();
        if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicionLocal;
        Vector3 escalaPadre = padre.lossyScale;
        go.transform.localScale = new Vector3(tamano.x / escalaPadre.x, tamano.y / escalaPadre.y, tamano.z / escalaPadre.z);
        return go;
    }

    // Material provisional. El menu "Crear prefabs de jefes" lo cambia por materiales guardados
    // en Assets/Integrante2/Materiales (un material creado aqui no se guarda dentro del prefab).
    public static void Colorear(GameObject go, Color color, bool sinLuz)
    {
        Shader s = Shader.Find(sinLuz ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find(sinLuz ? "Sprites/Default" : "Standard");
        go.GetComponent<Renderer>().sharedMaterial = new Material(s) { color = color };
    }
}
