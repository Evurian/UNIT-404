using System.Linq;
using UnityEditor;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Crear columnas de Cronos
// Proyectil del ataque "Columnas" de Cronos (Modelos/Proyectiles/Columna.fbx, procedural en Blender:
// Proyecto_IDSE/Proyectiles/scripts/columna_unity.py, sin modelos externos ni IA):
//   Prefabs/Proyectil_Columna.prefab  tambor de columna dorica de marmol roto, una de 3 variantes al
//                                     azar, girando, con un hilo de arena dorada detras.
//   Prefabs/Rotura_Columna.prefab     al chocar: pedazos de marmol, polvo y destellos dorados.
// El fuste mide 1 m de diametro; AtaqueProyectil lo escala a su "tamano" (1,4 en Cronos).
// CrearPrefabsJefes.CrearCronos lo asigna a Cronos.columna.
public static class CrearColumnas
{
    public const string RutaFbx = "Assets/Integrante2/Modelos/Proyectiles/Columna.fbx";
    public const string RutaColumna = "Assets/Integrante2/Prefabs/Proyectil_Columna.prefab";
    public const string RutaRotura = "Assets/Integrante2/Prefabs/Rotura_Columna.prefab";
    const string Carpeta = "Assets/Integrante2/Modelos/Proyectiles/";
    const string CarpetaTexturas = Carpeta + "Texturas/";
    public static readonly string[] Variantes = { "Columna_A", "Columna_B", "Columna_C" };
    static readonly string[] Trozos = { "Columna_Trozo_1", "Columna_Trozo_2", "Columna_Trozo_3" };
    public const float RadioGolpe = 0.65f;      // x tamano 1,4 = 0,9 m (el cilindro de prueba: 0,7 x 2,8 m)
    public static readonly Color Oro = new Color(1f, 0.78f, 0.35f);

    [MenuItem("UNIT-404/Integrante 2/Crear columnas de Cronos")]
    public static void CrearTodo()
    {
        Columna();
        AssetDatabase.SaveAssets();
    }

    // Columna y el prefab de Cronos que la lanza (sin tocar los otros jefes).
    //   Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod CrearColumnas.CrearConCronos
    public static void CrearConCronos()
    {
        CrearPrefabsJefes.CrearCronos();       // crea tambien la columna (Cronos.columna)
        AssetDatabase.SaveAssets();
    }

    static Mesh Malla(string nombre)
    {
        return AssetDatabase.LoadAllAssetsAtPath(RutaFbx).OfType<Mesh>().FirstOrDefault(m => m.name == nombre);
    }

    public static Material Marmol()
    {
        string ruta = Carpeta + "Columna_Marmol.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetaTexturas + "Columna_Color.png"));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.35f);
        // Solo brillan las grietas doradas de la cara rota (mapa de emision aparte, negro en el resto).
        m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetaTexturas + "Columna_Emision.png"));
        m.SetColor("_EmissionColor", Color.white * 2.5f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        ConfigurarModelo.Superficie(m, false);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static ProyectilJefe Columna()
    {
        CrearProyectiles.PrepararFbx(RutaFbx);
        Mesh referencia = Malla("Columna_A");
        if (referencia == null)
        {
            Debug.LogError("CrearColumnas: falta la malla Columna_A en " + RutaFbx);
            return null;
        }
        Material marmol = Marmol();
        // El diametro del fuste (Columna_A, sin capitel) define la escala: 1 m.
        float escala = 1f / Mathf.Max(0.0001f, Mathf.Min(referencia.bounds.size.x, referencia.bounds.size.z));

        var go = new GameObject("Proyectil_Columna");
        go.tag = Tags.Enemigo;
        int capa = LayerMask.NameToLayer("Proyectil");
        if (capa >= 0) go.layer = capa;
        var col = go.AddComponent<SphereCollider>();
        col.radius = RadioGolpe;
        col.isTrigger = true;
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        var p = go.AddComponent<ProyectilJefe>();
        p.efectoImpacto = Rotura(marmol, escala);

        // Modelos: gira (sin estirarse: es piedra) y deja activa una variante al azar.
        var modelos = new GameObject("Modelos");
        modelos.layer = go.layer;
        modelos.transform.SetParent(go.transform, false);
        var giro = modelos.AddComponent<GiroProyectil>();
        giro.giro = new Vector3(150f, 70f, 110f);
        giro.pulso = 0f;
        modelos.AddComponent<VarianteAleatoria>();
        foreach (string nombre in Variantes)
        {
            Mesh malla = Malla(nombre);
            if (malla == null) { Debug.LogError("CrearColumnas: falta " + nombre); continue; }
            var v = new GameObject(nombre);
            v.layer = go.layer;
            v.transform.SetParent(modelos.transform, false);
            v.transform.localScale = Vector3.one * escala;
            v.transform.localPosition = -malla.bounds.center * escala;
            v.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = v.AddComponent<MeshRenderer>();
            mr.sharedMaterial = marmol;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;   // pesa: que se vea su sombra al caer
            mr.receiveShadows = true;
        }

        // Hilo de arena dorada que queda atras al volar.
        Material arena = CrearOlas.MaterialParticula("Columna_ArenaDorada", new Color(Oro.r, Oro.g, Oro.b, 0.9f));
        ParticleSystem estela = CrearOlas.Particulas(go, "Estela", arena, Vector3.zero, Vector3.one * 0.6f, 0f,
                                                     vida: 0.9f, velocidad: new Vector2(0.1f, 0.5f), tam: new Vector2(0.08f, 0.22f),
                                                     ritmo: 45f, gravedad: 0.25f);
        var main = estela.main;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var colorVida = estela.colorOverLifetime;
        colorVida.enabled = true;
        colorVida.color = CrearOlas.Degradado(new Color(1f, 0.9f, 0.55f), new Color(0.8f, 0.6f, 0.3f), 0.9f);

        PrefabUtility.SaveAsPrefabAsset(go, RutaColumna);
        Object.DestroyImmediate(go);
        Debug.Log("[Integrante2] Columna creada: " + RutaColumna);
        return AssetDatabase.LoadAssetAtPath<ProyectilJefe>(RutaColumna);
    }

    // Rotura al chocar: trozos de marmol que saltan y caen, una nube de polvo y destellos dorados.
    // ProyectilJefe la crea con la escala del proyectil y la borra a los 3 s.
    static GameObject Rotura(Material marmol, float escala)
    {
        var go = new GameObject("Rotura_Columna");

        ParticleSystem trozos = Rafaga(go, "Trozos", 7, vida: new Vector2(1.0f, 1.5f), velocidad: new Vector2(3f, 6.5f),
                                       tam: new Vector2(0.22f, 0.45f), gravedad: 1.6f, angulo: 55f);
        var r = trozos.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.SetMeshes(Trozos.Select(Malla).Where(m => m != null).ToArray());
        r.sharedMaterial = marmol;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var m = trozos.main;
        m.startRotation3D = true;
        m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var giro = trozos.rotationOverLifetime;
        giro.enabled = true;
        giro.separateAxes = true;
        giro.x = giro.y = giro.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        var choque = trozos.collision;          // rebotan en el suelo en vez de atravesarlo
        choque.enabled = true;
        choque.type = ParticleSystemCollisionType.World;
        choque.mode = ParticleSystemCollisionMode.Collision3D;
        choque.dampen = 0.5f;
        choque.bounce = 0.3f;
        choque.collidesWith = ~LayerMask.GetMask("Proyectil", "Player", "Jefe", "Ignore Raycast");
        var achica = trozos.sizeOverLifetime;
        achica.enabled = true;
        achica.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0.7f, 1f, 1f, 0f));

        Material polvoMat = CrearOlas.MaterialParticula("Columna_Polvo", new Color(0.85f, 0.75f, 0.58f, 0.75f));
        ParticleSystem polvo = Rafaga(go, "Polvo", 22, vida: new Vector2(0.9f, 1.6f), velocidad: new Vector2(1f, 3f),
                                      tam: new Vector2(0.7f, 1.5f), gravedad: -0.05f, angulo: 80f);
        polvo.GetComponent<ParticleSystemRenderer>().sharedMaterial = polvoMat;
        var crece = polvo.sizeOverLifetime;
        crece.enabled = true;
        crece.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        var colorPolvo = polvo.colorOverLifetime;
        colorPolvo.enabled = true;
        colorPolvo.color = CrearOlas.Degradado(new Color(0.9f, 0.82f, 0.65f), new Color(0.75f, 0.65f, 0.5f), 0.8f);

        Material oroMat = CrearOlas.MaterialParticula("Columna_Destello", new Color(1f, 0.82f, 0.4f, 1f));
        ParticleSystem destellos = Rafaga(go, "Destellos", 18, vida: new Vector2(0.4f, 0.8f), velocidad: new Vector2(2f, 5f),
                                          tam: new Vector2(0.06f, 0.14f), gravedad: 0.6f, angulo: 70f);
        destellos.GetComponent<ParticleSystemRenderer>().sharedMaterial = oroMat;

        PrefabUtility.SaveAsPrefabAsset(go, RutaRotura);
        Object.DestroyImmediate(go);
        return AssetDatabase.LoadAssetAtPath<GameObject>(RutaRotura);
    }

    static ParticleSystem Rafaga(GameObject padre, string nombre, int cantidad, Vector2 vida, Vector2 velocidad,
                                 Vector2 tam, float gravedad, float angulo)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = true;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad.x, velocidad.y);
        main.startSize = new ParticleSystem.MinMaxCurve(tam.x, tam.y);
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;      // la columna grande, rotura grande
        main.maxParticles = cantidad;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;                // hacia arriba y a los lados
        sh.angle = angulo;
        sh.radius = 0.4f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }
}
