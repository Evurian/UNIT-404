using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu: UNIT-404 > Integrante 2 > Crear Observadores / Insertar Observadores en niveles
// Personajes de Blender (Proyecto_IDSE/Observadores: cuerpos realistas de hombre y de mujer -base TurboSquid
// 1425443 FreeM&F- con vestuario por cultura, rig compartido y 6 animaciones) para los Observadores de los
// niveles 1 a 4: Guardia_Meso (nivel 1), Sacerdote_Meso (ritual del nivel 1), Sacerdote_Egipcio y
// Arquero_Egipcio (nivel 2), Hoplita_Griego (casco corintio, dory y aspis; nivel 3), Ballestero_Han (ballesta
// nu, en las torres) y Alabardero_Han (ji, en el suelo y el adarve) del nivel 4, cada uno en version hombre
// (<nombre>) y mujer (<nombre>_Mujer).
// En los niveles se alternan hombre y mujer (ver PersonajePara).
// Crear: configura cada FBX (clips, materiales del atlas), su controller y Prefabs/Observadores/<nombre>.prefab.
// Insertar: en cada NivelN, a cada capsula con tag Observador (la pone LevelSceneBuilder del Integrante 4):
//   - oculta la capsula y ajusta su collider al tamano de una persona (conserva nombre, tag, capa);
//   - le pone el personaje (hijo "Personaje", mirando al jugador, -X) y el campo de vision (hijo "Vision"
//     con Observador: cono vertical de 7 m y 70 grados, como en la escena de prueba).
// Se puede correr las veces que haga falta. Para no perderlos al regenerar los niveles: menu "Regenerar
// niveles (con jefes y Observadores)" (RegenerarNiveles.cs), o BuildAll llama a RegenerarNiveles.Insertar().
//   Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod CrearObservadores.Todo
public static class CrearObservadores
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Observadores";
    public const string CarpetaPrefabs = "Assets/Integrante2/Prefabs/Observadores";
    public static readonly string[] Tipos = { "Guardia_Meso", "Sacerdote_Meso", "Sacerdote_Egipcio", "Arquero_Egipcio", "Ballestero_Han", "Alabardero_Han", "Hoplita_Griego" };
    public const string SufijoMujer = "_Mujer";
    public static readonly string[] Personajes = Tipos.SelectMany(t => new[] { t, t + SufijoMujer }).ToArray();
    public const float Alto = 1.8f;
    // Radio de la esfera de vision guardado en las escenas (Observador.Awake pone el alcance real).
    public const float RadioGuardado = 0.05f;

    public struct Clip
    {
        public string nombre; public int desde, hasta; public bool bucle;
        public Clip(string n, int d, int h, bool b) { nombre = n; desde = d; hasta = h; bucle = b; }
    }

    // Mismos rangos que Observadores/scripts/animaciones.py (30 fps).
    public static readonly Clip[] Clips =
    {
        new Clip("Quieto", 1, 97, true), new Clip("Patrulla", 101, 133, true), new Clip("Alerta", 141, 176, false),
        new Clip("Golpe", 181, 194, false), new Clip("Caida", 201, 246, false), new Clip("Ataque", 251, 275, false),
    };

    // Que personaje va en cada capsula, por nivel y nombre (Guardia_1, Sacerdote_2, Arquero_1...).
    // Hombre y mujer se alternan con el numero de la capsula, y el nivel cambia quien empieza:
    //   nivel 1: Guardia_1 hombre, Guardia_2 mujer; nivel 2: Sacerdote_1 mujer, Sacerdote_2 hombre, Arquero_1 mujer.
    // Nivel 4 (LevelSceneBuilder las llama a todas Ballestero_N): las de las torres (1 y 2) son ballesteros
    // y las del suelo y el adarve (3, 4 y 5) alabarderos con ji.
    public static readonly string[] BallesterosEnTorre = { "Ballestero_1", "Ballestero_2" };

    public static string PersonajePara(int nivel, string nombreCapsula)
    {
        string tipo = null;
        if (nombreCapsula.StartsWith("Ballestero")) tipo = BallesterosEnTorre.Contains(nombreCapsula) ? "Ballestero_Han" : "Alabardero_Han";
        else if (nombreCapsula.StartsWith("Guardia")) tipo = "Guardia_Meso";
        else if (nombreCapsula.StartsWith("Hoplita")) tipo = "Hoplita_Griego";
        else if (nombreCapsula.StartsWith("Arquero")) tipo = "Arquero_Egipcio";
        else if (nombreCapsula.StartsWith("Sacerdote")) tipo = nivel == 1 ? "Sacerdote_Meso" : "Sacerdote_Egipcio";
        if (tipo == null) return null;
        return EsMujer(nivel, nombreCapsula) ? tipo + SufijoMujer : tipo;
    }

    public static bool EsMujer(int nivel, string nombreCapsula)
    {
        int guion = nombreCapsula.LastIndexOf('_');
        int n = 1;
        if (guion >= 0) int.TryParse(nombreCapsula.Substring(guion + 1), out n);
        return (n + nivel) % 2 == 1;
    }

    // Piel de los cuerpos realistas: textura neutra (AO horneado) tenida por el tono de cada cultura.
    // Tinte = tono del atlas / piel neutra (mismos valores que material_piel de observadores.py).
    public static readonly (string tono, Color tinte)[] Tonos =
    {
        ("Meso", new Color(0.47f, 0.326f, 0.221f)), ("Egi", new Color(0.55f, 0.359f, 0.209f)),
        ("Han", new Color(0.62f, 0.489f, 0.372f)), ("Gre", new Color(0.60f, 0.457f, 0.326f)),
    };
    public static readonly string[] Sexos = { "Hombre", "Mujer" };

    [MenuItem("UNIT-404/Integrante 2/Crear Observadores")]
    public static void CrearTodos()
    {
        Material atlas = MaterialAtlas("MAT_Observadores_Atlas", false);
        Material ojos = MaterialAtlas("MAT_Observadores_Ojos", true);
        foreach (string sexo in Sexos)
            foreach (var t in Tonos) MaterialPiel(sexo, t.tono, t.tinte);
        foreach (string n in Personajes) Crear(n, atlas, ojos);
        AssetDatabase.SaveAssets();
    }

    public static void Todo()
    {
        CrearTodos();
        InsertarObservadores();
    }

    static Material MaterialAtlas(string nombre, bool ojos)
    {
        string rutaTex = Carpeta + "/Texturas/Observadores_Atlas.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(rutaTex);
        if (ti != null && (ti.mipmapEnabled || ti.filterMode != FilterMode.Bilinear))
        {
            ti.mipmapEnabled = false;                  // celdas de color: sin mezclar vecinas al alejarse
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }
        string ruta = Carpeta + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", ojos ? 0.7f : 0.2f);
        if (ojos)
        {
            m.EnableKeyword("_EMISSION");              // ObservadorVisual la enciende al ver al jugador
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material MaterialPiel(string sexo, string tono, Color tinte)
    {
        string rutaColor = Carpeta + "/Texturas/Piel_" + sexo + ".png";
        string rutaNormal = Carpeta + "/Texturas/Piel_" + sexo + "_Normal.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(rutaNormal);
        if (ti != null && ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        string ruta = Carpeta + "/MAT_Piel_" + sexo + "_" + tono + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaColor));
        m.SetColor("_BaseColor", tinte);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaNormal));
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static GameObject Crear(string nombre, Material atlas, Material ojos)
    {
        string rutaFbx = Carpeta + "/" + nombre + ".fbx";
        var mi = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
        if (mi == null) { Debug.LogError("[Observadores] Falta " + rutaFbx); return null; }

        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.importAnimation = true;
        mi.resampleCurves = false;
        ModelImporterClipAnimation[] porDefecto = mi.defaultClipAnimations;
        ModelImporterClipAnimation basePor = porDefecto.Length > 0 ? porDefecto[0] : new ModelImporterClipAnimation();
        mi.clipAnimations = Clips.Select(c => new ModelImporterClipAnimation
        {
            name = c.nombre, takeName = basePor.takeName, firstFrame = c.desde, lastFrame = c.hasta,
            loopTime = c.bucle, loopPose = false, lockRootRotation = true, lockRootHeightY = false,
        }).ToArray();
        mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_Observadores_Atlas"), atlas);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_Observadores_Ojos"), ojos);
        foreach (string sexo in Sexos)
            foreach (var t in Tonos)
            {
                string mp = "MAT_Piel_" + sexo + "_" + t.tono;
                var piel = AssetDatabase.LoadAssetAtPath<Material>(Carpeta + "/" + mp + ".mat");
                if (piel != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mp), piel);
            }
        mi.SaveAndReimport();

        RuntimeAnimatorController ctrl = CrearController(rutaFbx, Carpeta + "/" + nombre + ".controller");

        // Prefab: raiz con los pies en el origen, personaje mirando a -X (al jugador).
        var raiz = new GameObject(nombre);
        GameObject modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx));
        modelo.name = "Modelo";
        modelo.transform.SetParent(raiz.transform, false);
        Transform frente = modelo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Frente");
        if (frente != null)
        {
            Vector3 d = frente.position - modelo.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) modelo.transform.rotation = Quaternion.FromToRotation(d.normalized, Vector3.left) * modelo.transform.rotation;
        }
        else Debug.LogWarning("[Observadores] " + nombre + " sin vacio 'Frente': se deja sin girar");

        var anim = modelo.GetComponent<Animator>() ?? modelo.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        var vis = raiz.AddComponent<ObservadorVisual>();
        vis.animator = anim;
        vis.cuerpo = modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
        vis.ranuraOjos = vis.cuerpo != null ? System.Array.FindIndex(vis.cuerpo.sharedMaterials, m => m == ojos) : 1;
        foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        Directory.CreateDirectory(CarpetaPrefabs);
        string ruta = CarpetaPrefabs + "/" + nombre + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        Object.DestroyImmediate(raiz);
        Debug.Log("[Observadores] Prefab creado: " + ruta);
        return AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
    }

    static RuntimeAnimatorController CrearController(string rutaFbx, string ruta)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(rutaFbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        AssetDatabase.DeleteAsset(ruta);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        ctrl.AddParameter(ObservadorVisual.ParamAlerta, AnimatorControllerParameterType.Bool);
        ctrl.AddParameter(ObservadorVisual.ParamPatrulla, AnimatorControllerParameterType.Bool);
        ctrl.AddParameter(ObservadorVisual.ParamGolpe, AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter(ObservadorVisual.ParamCaida, AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter(ObservadorVisual.ParamAtaque, AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState Estado(string n)
        {
            AnimatorState e = sm.AddState(n);
            if (clips.TryGetValue(n, out AnimationClip c)) e.motion = c;
            else Debug.LogError("[Observadores] " + rutaFbx + " no trae el clip " + n);
            return e;
        }
        AnimatorState quieto = Estado("Quieto"), patrulla = Estado("Patrulla"), alerta = Estado("Alerta"),
                      golpe = Estado("Golpe"), caida = Estado("Caida"), ataque = Estado("Ataque");
        sm.defaultState = quieto;

        AnimatorStateTransition T(AnimatorState de, AnimatorState a, float dur)
        {
            AnimatorStateTransition t = de.AddTransition(a);
            t.hasExitTime = false; t.hasFixedDuration = true; t.duration = dur;
            return t;
        }
        // Patrulla manda sobre Alerta: un guardia que persigue al jugador camina (alerta y quieto = Alerta).
        AnimatorStateTransition t;
        t = T(quieto, alerta, 0.1f); t.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamAlerta); t.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla);
        t = T(patrulla, alerta, 0.1f); t.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamAlerta); t.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla);
        t = T(alerta, quieto, 0.4f); t.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamAlerta); t.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla);
        T(alerta, patrulla, 0.2f).AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamPatrulla);
        T(quieto, patrulla, 0.25f).AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamPatrulla);
        t = T(patrulla, quieto, 0.25f); t.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla); t.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamAlerta);
        AnimatorStateTransition g = sm.AddAnyStateTransition(golpe);
        g.hasExitTime = false; g.duration = 0.05f; g.canTransitionToSelf = false;
        g.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamGolpe);
        AnimatorStateTransition vuelta = golpe.AddTransition(quieto);
        vuelta.hasExitTime = true; vuelta.exitTime = 1f; vuelta.duration = 0.15f;
        AnimatorStateTransition a = sm.AddAnyStateTransition(ataque);
        a.hasExitTime = false; a.duration = 0.05f; a.canTransitionToSelf = false;
        a.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamAtaque);
        AnimatorStateTransition finAtaque = ataque.AddTransition(alerta);
        finAtaque.hasExitTime = true; finAtaque.exitTime = 1f; finAtaque.duration = 0.1f;
        AnimatorStateTransition c2 = sm.AddAnyStateTransition(caida);
        c2.hasExitTime = false; c2.duration = 0.05f; c2.canTransitionToSelf = false;
        c2.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamCaida);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // ------------------------------------------------------------------ niveles
    // Enemigos de mas, repartidos por el recorrido (nunca en la arena, x >= 120) y sin hacer dificil el nivel:
    // pocos, lentos o a distancia, en sitios con espacio para esquivarlos. LevelSceneBuilder solo ponia
    // enemigos en el tramo de x 40-80. 'suelo' = altura de lo que pisan (para la base de la capsula).
    public struct Puesto
    {
        public int nivel; public string nombre; public float x, suelo; public string donde;
        public float? z;                                  // null = la z que ya tenga la capsula
        public Puesto(int n, string nom, float x, float s, string d) { nivel = n; nombre = nom; this.x = x; suelo = s; donde = d; z = null; }
        public Puesto(int n, string nom, float x, float s, float z, string d) : this(n, nom, x, s, d) { this.z = z; }
    }

    public const float InicioArena = 120f;
    // Los enemigos no patrullan por aqui (x < 10): el jugador aparece cerca de x 0 (en el nivel 4 el suelo
    // sigue abierto hasta Torre_1 y el alabardero de x 20 llegaba al inicio).
    public const float ZonaInicio = 10f;

    public static readonly Puesto[] Puestos =
    {
        // Nivel 1, Mesopotamia
        new Puesto(1, "Sacerdote_1", 24f, 3.5f, "terraza flotante de la orilla (Terraza_Orilla, x 21-27)"),
        new Puesto(1, "Guardia_3", 100f, 0f, "suelo de la escalinata, bajo las terrazas (hasta Estaca_2)"),
        new Puesto(1, "Sacerdote_2", 98f, 6f, "Terraza_3 del zigurat (x 95-101)"),
        // Nivel 2, Egipto (el muelle ya lo recorre la patrulla de Sacerdote_1, de x 22 a 53)
        new Puesto(2, "Sacerdote_3", 95f, 0f, "sala de columnas, entre Columna_2 y Columna_3"),
        new Puesto(2, "Arquero_2", 107f, 0f, "sala de columnas, entre Columna_4 y Columna_5"),
    };

    // Capsulas de LevelSceneBuilder que caen en la arena del jefe o en un sitio donde no se puede estar, y se
    // llevan a otro puesto.
    public static readonly Puesto[] Reubicar =
    {
        // Nivel 4: LevelSceneBuilder las pone sobre Torre_1 y Torre_2 (collider plano a y 8), pero el modelo
        // china_tower tiene un tejado de 4 aguas de y 8,3 a 10,1 sin collider: quedaban hundidas en el tejado.
        // Ballesteros al pie de cada torre, en el lado de fuera (Torre_1 x 48-52, Torre_2 x 68-72).
        // Ballestero_1 en la Puerta3 (leones, x 44), 4 m antes de la torre: LevelSceneTests pide guardia en 3 puertas.
        new Puesto(4, "Ballestero_1", 44f, 0f, 0f, "suelo, en la Puerta3 (leones), al pie de Torre_1"),
        new Puesto(4, "Ballestero_2", 74.5f, 0f, 0f, "suelo, al pie de Torre_2 (despues de la torre)"),
        new Puesto(4, "Ballestero_5", 108.5f, 6f, "adarve de la muralla (x 92-120), entre el 2.o y el 3.er carro"),
        // Nivel 3: LevelSceneBuilder pone Hoplita_5 en el altar de la arena de Cronos (x 170)
        new Puesto(3, "Hoplita_5", 104f, 4f, -9f, "sendero lateral de la ladera (x 93-107, z -12..-6), pasado el tronco lateral (x 98-100)"),
    };

    // Pone en su sitio las capsulas de Reubicar que no esten ya alli. Devuelve cuantas movio.
    public static int ReubicarPuestos(Scene escena, int nivel)
    {
        int n = 0;
        foreach (Puesto p in Reubicar.Where(p => p.nivel == nivel))
        {
            Transform t = escena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                                .FirstOrDefault(o => o.name == p.nombre && o.CompareTag(Tags.Observador));
            if (t == null) continue;
            float pies = BaseMundo(t.gameObject);
            if (Mathf.Abs(t.position.x - p.x) < 0.05f && Mathf.Abs(pies - p.suelo) < 0.05f) continue;   // ya esta
            t.position = new Vector3(p.x, t.position.y + p.suelo - pies, p.z ?? t.position.z);
            Debug.Log("[Observadores] " + p.nombre + " ahora en " + p.donde);
            n++;
        }
        return n;
    }

    // Niveles con Observadores con personaje.
    public static readonly int[] Niveles = { 1, 2, 3, 4 };

    // Crea las capsulas de los Puestos del nivel que falten (como Guard() de LevelSceneBuilder: capsula de
    // 2 m escalada a 3 m, tag Observador, capa Enemigo, dentro de "Nivel"). Devuelve cuantas creo.
    public static int AgregarPuestos(Scene escena, int nivel)
    {
        GameObject raiz = escena.GetRootGameObjects().FirstOrDefault(r => r.name == "Nivel");
        if (raiz == null) return 0;
        int n = 0;
        foreach (Puesto p in Puestos.Where(p => p.nivel == nivel))
        {
            if (raiz.GetComponentsInChildren<Transform>(true).Any(t => t.name == p.nombre && t.CompareTag(Tags.Observador))) continue;
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = p.nombre;
            g.tag = Tags.Observador;
            g.layer = LayerMask.NameToLayer("Enemigo");
            g.transform.SetParent(raiz.transform, false);
            g.transform.position = new Vector3(p.x, p.suelo + 1.5f, 0f);
            g.transform.localScale = new Vector3(1f, 1.5f, 1f);
            n++;
        }
        return n;
    }
    [MenuItem("UNIT-404/Integrante 2/Insertar Observadores en niveles")]
    public static void InsertarObservadores() => InsertarObservadores(Niveles);

    // Solo el nivel 4 o el 3 (sin volver a guardar los demas):
    //   Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod CrearObservadores.Nivel4 (o Nivel3)
    public static void Nivel4() => SoloNivel(4, "_Han");
    public static void Nivel3() => SoloNivel(3, "Hoplita_");

    static void SoloNivel(int nivel, string contiene)
    {
        Material atlas = MaterialAtlas("MAT_Observadores_Atlas", false);
        Material ojos = MaterialAtlas("MAT_Observadores_Ojos", true);
        foreach (string sexo in Sexos)
            foreach (var t in Tonos) MaterialPiel(sexo, t.tono, t.tinte);
        foreach (string n in Personajes.Where(n => n.Contains(contiene))) Crear(n, atlas, ojos);
        AssetDatabase.SaveAssets();
        InsertarObservadores(new[] { nivel });
    }

    public static void InsertarObservadores(int[] niveles)
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            int nivel = InsertarJefes.NumeroNivel(Path.GetFileNameWithoutExtension(ruta));
            if (!niveles.Contains(nivel)) continue;
            Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            ReubicarPuestos(escena, nivel);
            int nuevos = AgregarPuestos(escena, nivel);
            if (nuevos > 0) Debug.Log("[Observadores] " + escena.name + ": " + nuevos + " enemigos nuevos repartidos por el recorrido");
            int n = 0;
            foreach (GameObject g in escena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                                          .Select(t => t.gameObject).Where(o => o.CompareTag(Tags.Observador) && o.GetComponent<Observador>() == null).ToList())
            {
                string personaje = PersonajePara(nivel, g.name);
                if (personaje == null) continue;
                Apoyar(g, escena);
                Vestir(g, personaje);
                n++;
            }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Observadores] " + escena.name + ": " + n + " Observadores con personaje y vision");
        }
    }

    // Base (pies) de la capsula en el mundo, a partir de su CapsuleCollider (Collider.bounds no se
    // actualiza en batchmode).
    public static float BaseMundo(GameObject capsula)
    {
        var cap = capsula.GetComponent<CapsuleCollider>();
        float baseLocal = cap != null ? cap.center.y - cap.height * 0.5f : -1f;
        return capsula.transform.TransformPoint(new Vector3(0f, baseLocal, 0f)).y;
    }

    // Un Observador que flota (LevelSceneBuilder pone al Arquero_1 del nivel 2 a 3,5 m sobre el patio, sin
    // nada debajo) se sube al bloque o muro mas cercano (1,5 a 8 m de ancho) y queda de pie en su centro.
    // Si ya pisa algo, no se toca. Devuelve true si lo movio.
    public static bool Apoyar(GameObject capsula, Scene escena)
    {
        float pies = BaseMundo(capsula);
        float x = capsula.transform.position.x;
        Bounds? mejor = null;
        foreach (GameObject r in escena.GetRootGameObjects())
        {
            if (r.name == "Limites") continue;
            foreach (Collider c in r.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || c.gameObject == capsula || c.transform.IsChildOf(capsula.transform)) continue;
                if (c.CompareTag(Tags.Observador) || c.CompareTag(Tags.Obstaculo) || c.CompareTag(Tags.Jefe)) continue;
                var mr = c.GetComponent<Renderer>();
                Bounds b = mr != null ? mr.bounds : c.bounds;
                if (x >= b.min.x && x <= b.max.x && Mathf.Abs(b.max.y - pies) < 0.3f) return false;   // ya pisa algo
                if (b.size.x < 1.5f || b.size.x > 8f || b.max.y < 0.5f) continue;                       // bloques, no suelos
                if (mejor == null || Mathf.Abs(b.center.x - x) < Mathf.Abs(mejor.Value.center.x - x)) mejor = b;
            }
        }
        if (mejor == null) return false;
        Bounds m = mejor.Value;
        capsula.transform.position += new Vector3(m.center.x - x, m.max.y - pies, 0f);
        Debug.Log("[Observadores] " + capsula.name + " flotaba: ahora sobre el bloque de x " + m.min.x.ToString("0.0") + ".." + m.max.x.ToString("0.0") + " (alto " + m.max.y.ToString("0.0") + ")");
        return true;
    }

    // Capsula de LevelSceneBuilder (primitiva de 2 m escalada): pies en su base.
    public static void Vestir(GameObject capsula, string personaje)
    {
        foreach (string hijo in new[] { "Personaje", "Vision" })
        {
            Transform viejo = capsula.transform.Find(hijo);
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        }
        Vector3 ls = capsula.transform.lossyScale;
        var cap = capsula.GetComponent<CapsuleCollider>();
        float baseLocal = cap != null ? cap.center.y - cap.height * 0.5f : -1f;
        var inversa = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);

        // Collider del tamano de una persona, con la base donde estaba (el jugador choca con el, no con 3 m de aire).
        if (cap != null)
        {
            cap.direction = 1;
            cap.radius = 0.32f / ls.x;
            cap.height = Alto / ls.y;
            cap.center = new Vector3(0f, baseLocal + cap.height * 0.5f, 0f);
        }
        var mr = capsula.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/" + personaje + ".prefab");
        if (prefab == null) { Debug.LogError("[Observadores] Falta el prefab de " + personaje + " (Crear Observadores)"); return; }
        var p = (GameObject)PrefabUtility.InstantiatePrefab(prefab, capsula.transform);
        p.name = "Personaje";
        p.transform.localPosition = new Vector3(0f, baseLocal, 0f);
        p.transform.rotation = Quaternion.identity;
        p.transform.localScale = inversa;                  // la capsula esta escalada (1, 1.5, 1)
        foreach (Transform t in p.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capsula.layer;

        // Sin tag: el tag Observador es del cuerpo (la capsula). Con el, LevelSceneTests tomaba la esfera de
        // 7 m del cono como si fuera el guardia y no quedaba carril libre en las puertas de los niveles 3 y 4.
        var vision = new GameObject("Vision");
        vision.layer = capsula.layer;
        vision.transform.SetParent(capsula.transform, false);
        vision.transform.position = capsula.transform.TransformPoint(new Vector3(0f, baseLocal, 0f)) + Vector3.up * 1.6f;   // los ojos
        vision.transform.rotation = Quaternion.LookRotation(Vector3.left);                                                 // mira al jugador
        vision.transform.localScale = inversa;            // el cono no se deforma con la escala de la capsula
        vision.AddComponent<SphereCollider>().isTrigger = true;
        var obs = vision.AddComponent<Observador>();
        obs.alcance = 7f;
        obs.anguloVision = 70f;
        obs.conoVertical = true;
        // En la escena guardada la esfera es minima: Observador.Awake la agranda al alcance al empezar el
        // juego. Con 7 m guardados, en los niveles 3D se salia de los limites (z +-13) y tocaba la decoracion.
        vision.GetComponent<SphereCollider>().radius = RadioGuardado;
        p.GetComponent<ObservadorVisual>().observador = obs;

        // Todos patrullan y atacan (EnemigoHumano): lanza, flechas o hechizo (sacerdotes).
        var viejoEnemigo = capsula.GetComponent<EnemigoHumano>();
        if (viejoEnemigo != null) Object.DestroyImmediate(viejoEnemigo);
        TipoEnemigo? tipo = TipoPara(personaje);
        if (tipo == null) return;
        var e = capsula.AddComponent<EnemigoHumano>();
        e.Configurar(tipo.Value);
        e.limiteIzqMinimo = ZonaInicio;                  // no baja hasta donde aparece el jugador
        e.visual = p.GetComponent<ObservadorVisual>();
        e.observador = obs;
        e.personaje = p.transform;
    }

    public static TipoEnemigo? TipoPara(string personaje)
    {
        if (personaje.StartsWith("Guardia_Meso") || personaje.StartsWith("Alabardero_Han") || personaje.StartsWith("Hoplita_Griego")) return TipoEnemigo.Lancero;
        if (personaje.StartsWith("Arquero_Egipcio") || personaje.StartsWith("Ballestero_Han")) return TipoEnemigo.Arquero;
        if (personaje.StartsWith("Sacerdote")) return TipoEnemigo.Sacerdote;
        return null;
    }
}
