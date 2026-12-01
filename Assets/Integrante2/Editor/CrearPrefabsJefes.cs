using UnityEditor;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Crear prefabs de jefes
// Crea los prefabs de los jefes con una capsula de prueba (hasta tener el modelo) en
// Assets/Integrante2/Prefabs. El Integrante 4 los pone en el marcador con tag Jefe de cada nivel.
// Tambien se puede llamar sin abrir Unity:
//   Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod CrearPrefabsJefes.CrearTodos
public static class CrearPrefabsJefes
{
    const string CarpetaPrefabs = "Assets/Integrante2/Prefabs";
    const string CarpetaMateriales = "Assets/Integrante2/Materiales";

    [MenuItem("UNIT-404/Integrante 2/Crear prefabs de jefes")]
    public static void CrearTodos()
    {
        CrearTiamat();
        AssetDatabase.SaveAssets();
    }

    public static string CrearTiamat()
    {
        GameObject go = Capsula("Tiamat", new Vector3(3f, 3f, 3f), new Color(0.08f, 0.2f, 0.45f));
        go.AddComponent<Tiamat>().Configurar();
        return Guardar(go);
    }

    static GameObject Capsula(string nombre, Vector3 escala, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = nombre;
        go.tag = Tags.Jefe;
        int capa = LayerMask.NameToLayer("Jefe");
        if (capa >= 0) go.layer = capa;
        go.transform.localScale = escala;
        go.AddComponent<Rigidbody>();
        go.AddComponent<AudioSource>().playOnAwake = false;
        go.GetComponent<Renderer>().sharedMaterial = Material(nombre, color);
        return go;
    }

    static Material Material(string nombre, Color color)
    {
        Carpeta(CarpetaMateriales);
        string ruta = CarpetaMateriales + "/" + nombre + "_Prueba.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    static string Guardar(GameObject go)
    {
        Carpeta(CarpetaPrefabs);
        string ruta = CarpetaPrefabs + "/" + go.name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        Debug.Log("[Integrante2] Prefab creado: " + ruta);
        return ruta;
    }

    static void Carpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int barra = ruta.LastIndexOf('/');
        AssetDatabase.CreateFolder(ruta.Substring(0, barra), ruta.Substring(barra + 1));
    }
}
