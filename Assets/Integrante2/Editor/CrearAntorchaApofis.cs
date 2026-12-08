using System.Linq;
using UnityEditor;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Crear antorcha de Apofis
// Brasero egipcio de bronce sobre una columna de papiro (Blender, procedural:
// Proyecto_IDSE/Proyectiles/scripts/antorcha_unity.py, ~2,9k tris con la llama).
//   Prefabs/Antorcha_Apofis.prefab
//     Brasero, Rescoldo (brasas), Fuste (PieAntorcha lo estira hasta el suelo), Base
//     Llama: lenguas de fuego aditivas + chispas (LlamaParpadeo); Antorcha la enciende y apaga
// Todo va 0,7 m por detras del plano del jugador (z = 0), que pasa por delante sin atravesarlo.
// Apofis.CrearAntorcha lo pone en cada antorcha. CrearPrefabsJefes.CrearApofis lo asigna.
public static class CrearAntorchaApofis
{
    public const string RutaFbx = "Assets/Integrante2/Modelos/Proyectiles/Antorcha.fbx";
    public const string RutaPrefab = "Assets/Integrante2/Prefabs/Antorcha_Apofis.prefab";
    const string Carpeta = "Assets/Integrante2/Modelos/Proyectiles/";
    public const float Fondo = 0.7f;

    [MenuItem("UNIT-404/Integrante 2/Crear antorcha de Apofis")]
    public static GameObject Crear()
    {
        var mi = AssetImporter.GetAtPath(RutaFbx) as ModelImporter;
        if (mi == null)
        {
            Debug.LogError("CrearAntorchaApofis: falta " + RutaFbx);
            return null;
        }
        if (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation)
        {
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.SaveAndReimport();
        }
        var mallas = AssetDatabase.LoadAllAssetsAtPath(RutaFbx).OfType<Mesh>().ToDictionary(m => m.name);

        Material bronce = CrearProyectiles.Material("Antorcha_Bronce", "Antorcha_Bronce_Color.png", transparente: false,
                                                    color: Color.white, emision: Color.black, suavidad: 0.6f);
        bronce.SetFloat("_Metallic", 0.85f);
        Material brasas = CrearProyectiles.Material("Antorcha_Brasas", "Antorcha_Llama_Color.png", transparente: false,
                                                    color: new Color(0.15f, 0.05f, 0.03f), emision: new Color(1f, 0.35f, 0.08f) * 1.5f, suavidad: 0.2f);
        Material fuego = MaterialFuego("Antorcha_Fuego", 1f);
        Material nucleo = MaterialFuego("Antorcha_FuegoNucleo", 1.4f);

        var raiz = new GameObject("Antorcha_Apofis");
        var modelo = new GameObject("Modelo").transform;
        modelo.SetParent(raiz.transform, false);
        modelo.localPosition = new Vector3(0f, 0f, Fondo);

        Pieza(mallas, "Brasero", modelo, Vector3.zero, bronce);
        // "Rescoldo" y no "Brasas": LevelSceneTests (Integrante 4) exige que no haya un objeto "Brasas"
        // (sus brasas de la arena) a lo largo del recorrido.
        Pieza(mallas, "Brasas", modelo, Vector3.zero, brasas).name = "Rescoldo";
        Transform fuste = Pieza(mallas, "Fuste", modelo, new Vector3(0f, -0.55f, 0f), bronce);
        Transform peana = Pieza(mallas, "Base", modelo, new Vector3(0f, -4f, 0f), bronce);

        var llama = new GameObject("Llama").transform;
        llama.SetParent(raiz.transform, false);
        llama.localPosition = new Vector3(0f, 0f, Fondo);
        Transform l1 = Pieza(mallas, "Llama", llama, Vector3.zero, fuego);
        Transform l2 = Pieza(mallas, "LlamaNucleo", llama, Vector3.zero, nucleo);
        l1.name = "Fuego";
        l2.name = "FuegoNucleo";
        Chispas(llama);
        var parpadeo = llama.gameObject.AddComponent<LlamaParpadeo>();
        parpadeo.lenguas = new[] { l1, l2 };

        var pie = raiz.AddComponent<PieAntorcha>();
        pie.fuste = fuste;
        pie.peana = peana;
        pie.arribaDelFuste = -0.55f;
        pie.altoPeana = mallas.TryGetValue("Base", out Mesh b) ? b.bounds.max.y : 0.3f;
        pie.Ajustar(4f);

        PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        Object.DestroyImmediate(raiz);
        Debug.Log("[Integrante2] Antorcha creada: " + RutaPrefab);
        return AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
    }

    static Transform Pieza(System.Collections.Generic.Dictionary<string, Mesh> mallas, string nombre, Transform padre,
                           Vector3 posicion, Material material)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        if (mallas.TryGetValue(nombre, out Mesh m))
        {
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            bool fuego = material.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mr.shadowCastingMode = fuego ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
        else Debug.LogError("CrearAntorchaApofis: el FBX no tiene la pieza " + nombre);
        return go.transform;
    }

    // Fuego aditivo (sin luz, suma brillo): se ve vivo a oscuras y no tapa lo de atras.
    static Material MaterialFuego(string nombre, float brillo)
    {
        string ruta = Carpeta + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "Texturas/Antorcha_Llama_Color.png"));
        m.SetColor("_BaseColor", new Color(brillo, brillo, brillo, 1f));
        ConfigurarModelo.Superficie(m, true);
        m.SetFloat("_Blend", 2f);                                   // Additive
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Chispas que suben del brasero.
    static void Chispas(Transform llama)
    {
        var go = new GameObject("Chispas");
        go.transform.SetParent(llama, false);
        go.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.1f));
        main.gravityModifier = -0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        var em = ps.emission;
        em.rateOverTime = 12f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 18f;
        sh.radius = 0.18f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MaterialFuego("Antorcha_Chispa", 1.5f);
        r.sharedMaterial.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "Texturas/Particula_Suave.png"));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
