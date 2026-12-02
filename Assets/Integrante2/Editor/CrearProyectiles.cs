using System.Linq;
using UnityEditor;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Crear proyectiles   (las olas: CrearOlas)
// Crea los prefabs de las bolas de los jefes con la malla de Blender (Modelos/Proyectiles/Bola.fbx,
// 1,5k tris; base generada con IA por el usuario, ver Proyecto_IDSE/Proyectiles):
//   Prefabs/Proyectil_Agua.prefab    chorro y esferas de agua de Tiamat
//   Prefabs/Proyectil_Veneno.prefab  veneno en arco de Apofis (brilla: se ve en la fase oscura)
// Miden 1 m; AtaqueProyectil los escala a su "tamano". CrearPrefabsJefes los asigna a cada jefe.
//   Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod CrearProyectiles.CrearTodos
public static class CrearProyectiles
{
    public const string RutaFbx = "Assets/Integrante2/Modelos/Proyectiles/Bola.fbx";
    const string CarpetaTexturas = "Assets/Integrante2/Modelos/Proyectiles/Texturas/";
    const string CarpetaMateriales = "Assets/Integrante2/Modelos/Proyectiles/";
    public const string RutaAgua = "Assets/Integrante2/Prefabs/Proyectil_Agua.prefab";
    public const string RutaVeneno = "Assets/Integrante2/Prefabs/Proyectil_Veneno.prefab";

    [MenuItem("UNIT-404/Integrante 2/Crear proyectiles")]
    public static void CrearTodos()
    {
        Agua();
        Veneno();
        AssetDatabase.SaveAssets();
    }

    // Proyectiles y los prefabs de Tiamat y Apofis que los usan (sin tocar Cronos ni Chiyou).
    //   -executeMethod CrearProyectiles.CrearConJefes
    public static void CrearConJefes()
    {
        CrearOlas.CrearTodos();
        CrearPrefabsJefes.CrearTiamat();
        CrearPrefabsJefes.CrearApofis();
        AssetDatabase.SaveAssets();
    }

    // Agua: transparente, muy lisa y con un brillo celeste suave.
    public static ProyectilJefe Agua()
    {
        Material m = Material("Bola_Agua", "Bola_Agua_Color.png", transparente: true,
                              color: new Color(1f, 1f, 1f, 0.85f), emision: new Color(0.25f, 0.6f, 0.8f), suavidad: 0.92f);
        return Crear(RutaAgua, "Proyectil_Agua", m, new Vector3(60f, 160f, 40f), pulso: 0.07f);
    }

    // Veneno: opaco (liquido espeso) y con brillo verde propio.
    public static ProyectilJefe Veneno()
    {
        Material m = Material("Bola_Veneno", "Bola_Veneno_Color.png", transparente: false,
                              color: Color.white, emision: new Color(0.55f, 0.9f, 0.3f), suavidad: 0.8f);
        return Crear(RutaVeneno, "Proyectil_Veneno", m, new Vector3(120f, 90f, 150f), pulso: 0.1f);
    }

    static ProyectilJefe Crear(string ruta, string nombre, Material material, Vector3 giro, float pulso)
    {
        PrepararFbx(RutaFbx);
        Mesh malla = AssetDatabase.LoadAllAssetsAtPath(RutaFbx).OfType<Mesh>().FirstOrDefault();
        if (malla == null)
        {
            Debug.LogError("CrearProyectiles: falta la malla " + RutaFbx);
            return null;
        }

        var go = new GameObject(nombre);
        go.tag = Tags.Enemigo;
        int capa = LayerMask.NameToLayer("Proyectil");
        if (capa >= 0) go.layer = capa;
        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.5f;                      // como la esfera de prueba: misma dificultad
        col.isTrigger = true;
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        go.AddComponent<ProyectilJefe>();

        var modelo = new GameObject("Modelo");
        modelo.layer = go.layer;
        modelo.transform.SetParent(go.transform, false);
        modelo.AddComponent<MeshFilter>().sharedMesh = malla;
        var mr = modelo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        // La malla mide ~1 m, pero por si el FBX entra con otra escala: diametro 1 m.
        float diametro = Mathf.Max(malla.bounds.size.x, malla.bounds.size.y, malla.bounds.size.z);
        modelo.transform.localScale = Vector3.one * (diametro > 0.0001f ? 1f / diametro : 1f);
        modelo.transform.localPosition = -malla.bounds.center * modelo.transform.localScale.x;
        var g = modelo.AddComponent<GiroProyectil>();
        g.giro = giro;
        g.pulso = pulso;

        PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        return AssetDatabase.LoadAssetAtPath<ProyectilJefe>(ruta);
    }

    internal static void PrepararFbx(string rutaFbx)
    {
        var mi = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
        if (mi == null) return;
        // bakeAxisConversion: el giro de Blender (Z arriba) queda en la malla y no en el objeto,
        // porque los prefabs usan solo la malla (sin eso la ola sale acostada).
        bool cambio = mi.materialImportMode != ModelImporterMaterialImportMode.None
                      || mi.importAnimation || mi.animationType != ModelImporterAnimationType.None
                      || !mi.bakeAxisConversion;
        if (!cambio) return;
        mi.bakeAxisConversion = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.SaveAndReimport();
    }

    internal static Material Material(string nombre, string textura, bool transparente, Color color, Color emision, float suavidad)
    {
        string ruta = CarpetaMateriales + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetaTexturas + textura);
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", suavidad);
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", emision);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        ConfigurarModelo.Superficie(m, transparente);
        EditorUtility.SetDirty(m);
        return m;
    }
}
