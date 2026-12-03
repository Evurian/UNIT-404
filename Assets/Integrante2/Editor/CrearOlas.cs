using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Crear olas
// Prefabs del aspecto de AtaqueBarrido con las mallas procedurales de Blender
// (Proyecto_IDSE/Proyectiles/scripts/olas_unity.py):
//   Prefabs/Ola_Agua.prefab   coletazo de Tiamat: cresta con rizo y espuma, gotas que salen de la cresta
//   Prefabs/Ola_Arena.prefab  ondas por el suelo de Apofis: loma de arena que se derrama y deja polvo
//   Prefabs/Tajo_Chiyou.prefab tajo de Chiyou: media luna roja de energia que suelta chispas
//                              (Proyecto_IDSE/Proyectiles/scripts/tajo_unity.py)
// El prefab mide 1 x 1 x 1 m centrado (como la caja de prueba): AtaqueBarrido lo escala a
// fondo x alto x grosor, asi la cresta mide justo lo que golpea. +Z = hacia donde avanza.
// Jerarquia: raiz -> Pivote (OlaVisual, en la base) -> Modelo (malla) + Particulas.
public static class CrearOlas
{
    const string Carpeta = "Assets/Integrante2/Modelos/Proyectiles/";
    public const string RutaAgua = "Assets/Integrante2/Prefabs/Ola_Agua.prefab";
    public const string RutaArena = "Assets/Integrante2/Prefabs/Ola_Arena.prefab";
    public const string RutaTajo = "Assets/Integrante2/Prefabs/Tajo_Chiyou.prefab";
    const string RutaParticula = Carpeta + "Texturas/Particula_Suave.png";

    [MenuItem("UNIT-404/Integrante 2/Crear olas")]
    public static void CrearTodos()
    {
        Agua();
        Arena();
        Tajo();
        AssetDatabase.SaveAssets();
    }

    public static GameObject Agua()
    {
        Material m = CrearProyectiles.Material("Ola_Agua", "Ola_Agua_Color.png", transparente: false,
                                               color: Color.white, emision: new Color(0.12f, 0.3f, 0.4f), suavidad: 0.9f);
        Material gotas = MaterialParticula("Ola_Agua_Gotas", new Color(0.85f, 0.95f, 1f, 0.9f));
        return Crear(RutaAgua, "Ola_Agua", Carpeta + "Ola_Agua.fbx", m, ondulacion: 0.04f, particulas: go =>
        {
            // Gotas y espuma que saltan de la cresta hacia delante y caen.
            ParticleSystem ps = Particulas(go, "Espuma", gotas, centro: new Vector3(0f, 0.92f, 0.3f), tamano: new Vector3(1f, 0.05f, 0.2f),
                                           giroX: -55f, vida: 0.7f, velocidad: new Vector2(2f, 4.5f), tam: new Vector2(0.08f, 0.22f),
                                           ritmo: 70f, gravedad: 0.9f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Degradado(new Color(1f, 1f, 1f), new Color(0.6f, 0.85f, 1f), 0.9f);
        });
    }

    public static GameObject Arena()
    {
        Material m = CrearProyectiles.Material("Ola_Arena", "Ola_Arena_Color.png", transparente: false,
                                               color: Color.white, emision: Color.black, suavidad: 0.1f);
        Material polvo = MaterialParticula("Ola_Arena_Polvo", new Color(0.85f, 0.7f, 0.45f, 0.55f));
        return Crear(RutaArena, "Ola_Arena", Carpeta + "Ola_Arena.fbx", m, ondulacion: 0.06f, particulas: go =>
        {
            // Nube de polvo que sale de la base y queda atras (simula en el mundo).
            ParticleSystem ps = Particulas(go, "Polvo", polvo, centro: new Vector3(0f, 0.1f, 0f), tamano: new Vector3(1f, 0.1f, 0.8f),
                                           giroX: -90f, vida: 1.1f, velocidad: new Vector2(0.4f, 1.4f), tam: new Vector2(0.35f, 0.9f),
                                           ritmo: 45f, gravedad: -0.05f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Degradado(new Color(0.9f, 0.75f, 0.5f), new Color(0.75f, 0.62f, 0.42f), 0.55f);
            var tam = ps.sizeOverLifetime;
            tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
        });
    }

    // Media luna de energia: transparente (la textura trae el alfa: hoja arriba, cortina tenue debajo,
    // puntas que se desvanecen) y con emision fuerte; no ondula, es un corte.
    public static GameObject Tajo()
    {
        Material m = CrearProyectiles.Material("Tajo_Chiyou", "Tajo_Chiyou_Color.png", transparente: true,
                                               color: Color.white, emision: new Color(1.6f, 1.6f, 1.6f), suavidad: 0.5f);
        Material chispas = MaterialParticula("Tajo_Chiyou_Chispas", new Color(1f, 0.6f, 0.2f, 1f));
        GameObject p = Crear(RutaTajo, "Tajo_Chiyou", Carpeta + "Tajo_Chiyou.fbx", m, ondulacion: 0f, particulas: go =>
        {
            // Chispas que salen del filo hacia arriba y atras y caen.
            ParticleSystem ps = Particulas(go, "Chispas", chispas, centro: new Vector3(0f, 0.85f, 0.15f), tamano: new Vector3(0.9f, 0.1f, 0.3f),
                                           giroX: -110f, vida: 0.5f, velocidad: new Vector2(1.5f, 4f), tam: new Vector2(0.05f, 0.14f),
                                           ritmo: 110f, gravedad: 0.8f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Degradado(new Color(1f, 0.85f, 0.5f), new Color(0.9f, 0.1f, 0.05f), 1f);
        });
        // Volumen cerrado y transparente: solo caras de frente (con doble cara las de atras se
        // dibujan encima en desorden y salen manchas en el filo).
        m.SetFloat("_Cull", 2f);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return p;
    }

    static GameObject Crear(string ruta, string nombre, string rutaFbx, Material material, float ondulacion,
                            System.Action<GameObject> particulas)
    {
        CrearProyectiles.PrepararFbx(rutaFbx);
        material.SetFloat("_Cull", 0f);      // doble cara: con el rizo y los grumos se ven caras de dentro
        EditorUtility.SetDirty(material);
        Mesh malla = AssetDatabase.LoadAllAssetsAtPath(rutaFbx).OfType<Mesh>().FirstOrDefault();
        if (malla == null)
        {
            Debug.LogError("CrearOlas: falta la malla " + rutaFbx);
            return null;
        }

        var go = new GameObject(nombre);
        var pivote = new GameObject("Pivote");
        pivote.transform.SetParent(go.transform, false);
        pivote.transform.localPosition = new Vector3(0f, -0.5f, 0f);      // base de la caja
        pivote.AddComponent<OlaVisual>().ondulacion = ondulacion;

        var modelo = new GameObject("Modelo");
        modelo.transform.SetParent(pivote.transform, false);
        modelo.AddComponent<MeshFilter>().sharedMesh = malla;
        var mr = modelo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        Encajar(modelo.transform, malla);

        particulas(pivote);
        PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        Debug.Log("[Integrante2] Ola creada: " + ruta);
        return AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
    }

    // Lleva la malla a la caja unidad sobre el pivote: x e z en [-0,5; 0,5], y en [0; 1], con la
    // cresta hacia +Z. Los ejes se deducen de la forma (no del FBX, que puede entrar acostado):
    //   fondo  = el eje mas largo (6 m);
    //   arriba = de los otros dos, el que tiene la base plana (muchos vertices en un extremo);
    //   frente = el que queda, hacia donde esta la cresta.
    static void Encajar(Transform modelo, Mesh malla)
    {
        Vector3[] vs = malla.vertices;
        Bounds b = malla.bounds;
        int fondo = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : (b.size.y >= b.size.z ? 1 : 2);

        int ejeArriba = -1;
        float signoArriba = 1f;
        int mejor = -1;
        for (int k = 0; k < 3; k++)
        {
            if (k == fondo) continue;
            float tol = b.size[k] * 0.01f;
            int enMin = vs.Count(v => v[k] < b.min[k] + tol);
            int enMax = vs.Count(v => v[k] > b.max[k] - tol);
            if (enMin > mejor) { mejor = enMin; ejeArriba = k; signoArriba = 1f; }     // base abajo: sube hacia +k
            if (enMax > mejor) { mejor = enMax; ejeArriba = k; signoArriba = -1f; }    // base arriba: sube hacia -k
        }
        int ejeFrente = 3 - fondo - ejeArriba;

        Vector3 arriba = Vector3.zero; arriba[ejeArriba] = signoArriba;
        float altura(Vector3 v) => Vector3.Dot(v - b.center, arriba);
        float tope = vs.Max(altura);
        float cresta = vs.Where(v => altura(v) > tope - 0.1f * b.size[ejeArriba]).Average(v => v[ejeFrente]) - b.center[ejeFrente];
        Vector3 frente = Vector3.zero; frente[ejeFrente] = cresta >= 0f ? 1f : -1f;

        // Escala por eje de la malla (se aplica antes del giro) y giro que lleva frente->+Z, arriba->+Y.
        var escala = new Vector3(1f / Mathf.Max(b.size.x, 1e-4f), 1f / Mathf.Max(b.size.y, 1e-4f), 1f / Mathf.Max(b.size.z, 1e-4f));
        Quaternion giro = Quaternion.Inverse(Quaternion.LookRotation(frente, arriba));
        modelo.localScale = escala;
        modelo.localRotation = giro;
        modelo.localPosition = -(giro * Vector3.Scale(b.center, escala)) + new Vector3(0f, 0.5f, 0f);
    }

    internal static ParticleSystem Particulas(GameObject padre, string nombre, Material material, Vector3 centro, Vector3 tamano,
                                     float giroX, float vida, Vector2 velocidad, Vector2 tam, float ritmo, float gravedad)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad.x, velocidad.y);
        main.startSize = new ParticleSystem.MinMaxCurve(tam.x, tam.y);
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // quedan atras al avanzar
        main.scalingMode = ParticleSystemScalingMode.Shape;           // la caja escala la forma, no el tamano
        main.maxParticles = 200;

        var em = ps.emission;
        em.rateOverTime = ritmo;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.position = centro;
        sh.scale = tamano;
        sh.rotation = new Vector3(giroX, 0f, 0f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    internal static Gradient Degradado(Color a, Color b, float alfa)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alfa, 0.1f), new GradientAlphaKey(alfa * 0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    internal static Material MaterialParticula(string nombre, Color color)
    {
        string ruta = Carpeta + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", TexturaParticula());
        m.SetColor("_BaseColor", color);
        ConfigurarModelo.Superficie(m, true);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Circulo suave de 64 px para gotas y polvo.
    static Texture2D TexturaParticula()
    {
        if (!File.Exists(RutaParticula))
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    float a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            File.WriteAllBytes(RutaParticula, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(RutaParticula);
            var ti = (TextureImporter)AssetImporter.GetAtPath(RutaParticula);
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaParticula);
    }
}
