using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Unit404.Integrante3.Herramientas
{
    /// <summary>
    /// Enemigos de los niveles 5-8 con el sistema de Observadores del Integrante 2 (CrearObservadores), sin tocar su carpeta:
    /// mismos cuerpos, rig de 21 huesos y 6 clips (Conceptos/Enemigos/blender), con trajes maya, azteca (águila y jaguar),
    /// inca y el ojo de tinta del Archivo. Configura los FBX, materiales, controladores y prefabs en Assets/Integrante3/Enemigos
    /// y viste las cápsulas "Observador" que pone ConstructorNiveles: personaje, campo de visión (Observador) y su
    /// EnemigoHumano (los ojos de tinta solo vigilan).
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod Unit404.Integrante3.Herramientas.CrearEnemigos.Crear
    /// </summary>
    public static class CrearEnemigos
    {
        public const string Carpeta = "Assets/Integrante3/Enemigos";
        public const string CarpetaModelos = Carpeta + "/Modelos";
        public const string CarpetaMateriales = Carpeta + "/Materiales";
        public const string CarpetaPrefabs = Carpeta + "/Prefabs";
        public const string Atlas = CarpetaModelos + "/Texturas/Enemigos58_Atlas.png";
        // Texturas del Integrante 2 que se reutilizan (solo se leen): piel neutra con AO, sus normales y su atlas (ojos).
        const string TexturasI2 = "Assets/Integrante2/Modelos/Observadores/Texturas";

        public static readonly string[] Tipos = { "Guerrero_Atlatl", "Guerrero_Aguila", "Guerrero_Jaguar", "Guerrero_Honda" };
        public const string SufijoMujer = "_Mujer";
        public const string Ojo = "Ojo_Tinta";
        public static readonly string[] Personajes = Tipos.SelectMany(t => new[] { t, t + SufijoMujer }).ToArray();
        public const float Alto = 1.8f;

        // Tono de piel de cada cultura (tinte sobre la piel neutra, como los Tonos del Integrante 2).
        public static readonly (string cultura, Color tinte)[] Tonos =
        {
            ("Maya", new Color(0.46f, 0.30f, 0.19f)), ("Azteca", new Color(0.44f, 0.29f, 0.18f)), ("Inca", new Color(0.49f, 0.33f, 0.22f)),
        };

        public static string CulturaDe(string personaje) =>
            personaje.StartsWith("Guerrero_Atlatl") ? "Maya" : personaje.StartsWith("Guerrero_Honda") ? "Inca" : "Azteca";

        public static TipoEnemigo? TipoPara(string personaje)
        {
            if (personaje.StartsWith("Guerrero_Atlatl") || personaje.StartsWith("Guerrero_Honda")) return TipoEnemigo.Arquero;
            if (personaje.StartsWith("Guerrero_Aguila") || personaje.StartsWith("Guerrero_Jaguar")) return TipoEnemigo.Lancero;
            return null;                                     // Ojo_Tinta: solo Observador
        }

        // Qué personaje va en cada cápsula de ConstructorNiveles. Hombre y mujer se alternan como en los niveles 1-4.
        public static string PersonajePara(int nivel, string capsula)
        {
            int n = Numero(capsula);
            if (capsula.StartsWith(Ojo)) return Ojo;
            string tipo = Tipos.FirstOrDefault(t => capsula.StartsWith(t));
            if (tipo == null) return null;
            // águila y jaguar van por parejas en el mercado: el sexo cambia cada dos puestos
            int clave = tipo == "Guerrero_Aguila" || tipo == "Guerrero_Jaguar" ? (n + 1) / 2 : n;
            return (clave + nivel) % 2 == 1 ? tipo + SufijoMujer : tipo;
        }

        static int Numero(string nombre)
        {
            int g = nombre.LastIndexOf('_'), n = 1;
            if (g >= 0) int.TryParse(nombre.Substring(g + 1), out n);
            return n;
        }

        // ------------------------------------------------------------------ assets

        [MenuItem("UNIT-404/Integrante 3/Crear enemigos 5-8")]
        public static void Crear()
        {
            Carpetas();
            Material atlas = MaterialAtlas("MAT_Enemigos58_Atlas", Atlas, 0.2f, false);
            Material ojos = MaterialAtlas("MAT_Enemigos58_Ojos", TexturasI2 + "/Observadores_Atlas.png", 0.7f, true);
            foreach (string sexo in new[] { "Hombre", "Mujer" })
                foreach (var t in Tonos) MaterialPiel(sexo, t.cultura, t.tinte);
            foreach (string p in Personajes) CrearPersonaje(p, atlas, ojos);
            CrearOjo();
            AssetDatabase.SaveAssets();
        }

        // Crea lo que falte o esté más viejo que su FBX (ConstruirTodo lo llama una vez por nivel).
        public static void Preparar()
        {
            bool falta = Personajes.Concat(new[] { Ojo }).Any(p =>
            {
                string prefab = CarpetaPrefabs + "/" + p + ".prefab", fbx = CarpetaModelos + "/" + p + ".fbx";
                return !File.Exists(prefab) || (File.Exists(fbx) && File.GetLastWriteTimeUtc(fbx) > File.GetLastWriteTimeUtc(prefab));
            });
            if (falta) Crear();
        }

        static void Carpetas()
        {
            foreach (string c in new[] { CarpetaMateriales, CarpetaPrefabs })
                if (!AssetDatabase.IsValidFolder(c)) AssetDatabase.CreateFolder(Path.GetDirectoryName(c).Replace('\\', '/'), Path.GetFileName(c));
        }

        static Material Mat(string nombre)
        {
            string ruta = CarpetaMateriales + "/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            return m;
        }

        static Material MaterialAtlas(string nombre, string textura, float brillo, bool emisivo)
        {
            if (textura == Atlas && AssetImporter.GetAtPath(textura) is TextureImporter ti && (ti.mipmapEnabled || ti.filterMode != FilterMode.Bilinear))
            {
                ti.mipmapEnabled = false;                  // casillas de color: sin mezclar vecinas al alejarse (como el atlas del I2)
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }
            Material m = Mat(nombre);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textura));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", brillo);
            if (emisivo)
            {
                m.EnableKeyword("_EMISSION");              // ObservadorVisual la enciende al ver al jugador
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MaterialPiel(string sexo, string cultura, Color tinte)
        {
            Material m = Mat("MAT_Piel_" + sexo + "_" + cultura);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasI2 + "/Piel_" + sexo + ".png"));
            m.SetColor("_BaseColor", tinte);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasI2 + "/Piel_" + sexo + "_Normal.png"));
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static ModelImporter Importador(string fbx)
        {
            var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (mi == null) Debug.LogError("[Enemigos 5-8] Falta " + fbx);
            return mi;
        }

        public static GameObject CrearPersonaje(string nombre, Material atlas, Material ojos)
        {
            string fbx = CarpetaModelos + "/" + nombre + ".fbx";
            ModelImporter mi = Importador(fbx);
            if (mi == null) return null;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.importAnimation = true;
            mi.resampleCurves = false;
            ModelImporterClipAnimation[] porDefecto = mi.defaultClipAnimations;
            ModelImporterClipAnimation basePor = porDefecto.Length > 0 ? porDefecto[0] : new ModelImporterClipAnimation();
            // mismos clips y rangos que CrearObservadores.Clips del Integrante 2
            mi.clipAnimations = CrearObservadores.Clips.Select(c => new ModelImporterClipAnimation
            {
                name = c.nombre, takeName = basePor.takeName, firstFrame = c.desde, lastFrame = c.hasta,
                loopTime = c.bucle, loopPose = false, lockRootRotation = true, lockRootHeightY = false,
            }).ToArray();
            string sexo = nombre.EndsWith(SufijoMujer) ? "Mujer" : "Hombre";
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_Enemigos58_Atlas"), atlas);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_Enemigos58_Ojos"), ojos);
            string piel = "MAT_Piel_" + sexo + "_" + CulturaDe(nombre);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), piel), Mat(piel));
            mi.SaveAndReimport();

            RuntimeAnimatorController ctrl = CrearController(fbx, CarpetaModelos + "/" + nombre + ".controller");

            // Prefab: raíz con los pies en el origen, personaje mirando a -X (al jugador), como los del Integrante 2.
            var raiz = new GameObject(nombre);
            GameObject modelo = Modelo(fbx, raiz.transform);
            var anim = modelo.GetComponent<Animator>();
            if (anim == null) anim = modelo.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var vis = raiz.AddComponent<ObservadorVisual>();
            vis.animator = anim;
            vis.cuerpo = modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
            vis.ranuraOjos = vis.cuerpo != null ? System.Array.FindIndex(vis.cuerpo.sharedMaterials, m => m == ojos) : 1;
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return Guardar(raiz, nombre);
        }

        // Ojo de tinta: sin rig ni clips; OjoTinta lo hace flotar y mirar, ObservadorVisual enciende el iris.
        public static GameObject CrearOjo()
        {
            string fbx = CarpetaModelos + "/" + Ojo + ".fbx";
            ModelImporter mi = Importador(fbx);
            if (mi == null) return null;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            Material tinta = MaterialAtlas("MAT_Enemigos58_Tinta", Atlas, 0.85f, false);     // tinta húmeda: brilla
            Material iris = MaterialAtlas("MAT_OjoTinta_Iris", Atlas, 0.8f, true);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_Enemigos58_Atlas"), tinta);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_OjoTinta_Iris"), iris);
            mi.SaveAndReimport();

            var raiz = new GameObject(Ojo);
            GameObject modelo = Modelo(fbx, raiz.transform);
            Transform globo = modelo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "OT_Ojo");
            var vis = raiz.AddComponent<ObservadorVisual>();
            vis.cuerpo = globo != null ? globo.GetComponent<Renderer>() : null;
            vis.ranuraOjos = vis.cuerpo != null ? System.Array.FindIndex(vis.cuerpo.sharedMaterials, m => m == iris) : 1;
            vis.colorOjosAlerta = new Color(1f, 0.45f, 0.05f) * 5f;
            var ojo = raiz.AddComponent<OjoTinta>();
            ojo.cuerpo = modelo.transform;
            ojo.globo = globo;
            ojo.frente = modelo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Frente");
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return Guardar(raiz, Ojo);
        }

        // Instancia el FBX como hijo "Modelo" girado para que su vacío Frente mire a -X.
        static GameObject Modelo(string fbx, Transform padre)
        {
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            modelo.name = "Modelo";
            modelo.transform.SetParent(padre, false);
            Transform frente = modelo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Frente");
            if (frente != null)
            {
                Vector3 d = frente.position - modelo.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 1e-4f) modelo.transform.rotation = Quaternion.FromToRotation(d.normalized, Vector3.left) * modelo.transform.rotation;
            }
            else Debug.LogWarning("[Enemigos 5-8] " + fbx + " sin vacío 'Frente'");
            return modelo;
        }

        static GameObject Guardar(GameObject raiz, string nombre)
        {
            string ruta = CarpetaPrefabs + "/" + nombre + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            Object.DestroyImmediate(raiz);
            return AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        }

        // Mismo grafo que el controlador del Integrante 2 (CrearObservadores.CrearController), con sus parámetros.
        static RuntimeAnimatorController CrearController(string fbx, string ruta)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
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
                else Debug.LogError("[Enemigos 5-8] " + fbx + " no trae el clip " + n);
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
            AnimatorStateTransition tr;
            tr = T(quieto, alerta, 0.1f); tr.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamAlerta); tr.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla);
            tr = T(patrulla, alerta, 0.1f); tr.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamAlerta); tr.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla);
            tr = T(alerta, quieto, 0.4f); tr.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamAlerta); tr.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla);
            T(alerta, patrulla, 0.2f).AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamPatrulla);
            T(quieto, patrulla, 0.25f).AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamPatrulla);
            tr = T(patrulla, quieto, 0.25f); tr.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamPatrulla); tr.AddCondition(AnimatorConditionMode.IfNot, 0, ObservadorVisual.ParamAlerta);
            AnimatorStateTransition g = sm.AddAnyStateTransition(golpe);
            g.hasExitTime = false; g.duration = 0.05f; g.canTransitionToSelf = false;
            g.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamGolpe);
            AnimatorStateTransition vuelta = golpe.AddTransition(quieto);
            vuelta.hasExitTime = true; vuelta.exitTime = 1f; vuelta.duration = 0.15f;
            AnimatorStateTransition a2 = sm.AddAnyStateTransition(ataque);
            a2.hasExitTime = false; a2.duration = 0.05f; a2.canTransitionToSelf = false;
            a2.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamAtaque);
            AnimatorStateTransition fin = ataque.AddTransition(alerta);
            fin.hasExitTime = true; fin.exitTime = 1f; fin.duration = 0.1f;
            AnimatorStateTransition c2 = sm.AddAnyStateTransition(caida);
            c2.hasExitTime = false; c2.duration = 0.05f; c2.canTransitionToSelf = false;
            c2.AddCondition(AnimatorConditionMode.If, 0, ObservadorVisual.ParamCaida);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ------------------------------------------------------------------ escenas

        /// <summary>Viste todas las cápsulas Observador de la escena abierta. Devuelve cuántas vistió.</summary>
        public static int Insertar(int nivel)
        {
            Preparar();
            int n = 0;
            foreach (GameObject g in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Select(t => t.gameObject).Where(o => o.CompareTag("Observador")).OrderBy(o => o.name).ToList())
            {
                string personaje = PersonajePara(nivel, g.name);
                if (personaje == null) continue;
                Vestir(g, personaje);
                n++;
            }
            Debug.Log("[Enemigos 5-8] nivel " + nivel + ": " + n + " enemigos con personaje y visión");
            return n;
        }

        // Como CrearObservadores.Vestir del Integrante 2, con los prefabs de esta carpeta.
        public static void Vestir(GameObject capsula, string personaje)
        {
            foreach (string hijo in new[] { "Personaje", "Vision" })
            {
                Transform viejo = capsula.transform.Find(hijo);
                if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
            }
            bool ojo = personaje == Ojo;
            Vector3 ls = capsula.transform.lossyScale;
            var cap = capsula.GetComponent<CapsuleCollider>();
            float baseLocal = cap != null ? cap.center.y - cap.height * 0.5f : -1f;
            float centroLocal = cap != null ? cap.center.y : 0f;
            var inversa = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            if (cap != null)
            {
                cap.direction = 1;
                if (ojo)
                {   // la gota flota en el centro de la cápsula
                    cap.radius = 0.42f / ls.x;
                    cap.height = 1.0f / ls.y;
                    cap.center = new Vector3(0f, centroLocal, 0f);
                }
                else
                {   // tamaño de una persona, con los pies donde estaba la base
                    cap.radius = 0.32f / ls.x;
                    cap.height = Alto / ls.y;
                    cap.center = new Vector3(0f, baseLocal + cap.height * 0.5f, 0f);
                }
            }
            var mr = capsula.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/" + personaje + ".prefab");
            if (prefab == null) { Debug.LogError("[Enemigos 5-8] Falta el prefab de " + personaje); return; }
            var p = (GameObject)PrefabUtility.InstantiatePrefab(prefab, capsula.transform);
            p.name = "Personaje";
            p.transform.localPosition = new Vector3(0f, ojo ? centroLocal : baseLocal, 0f);
            p.transform.rotation = Quaternion.identity;
            p.transform.localScale = inversa;                // la cápsula está escalada (1, 1.5, 1)
            foreach (Transform t in p.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capsula.layer;

            // Sin tag (el tag Observador es del cuerpo): ver la nota de CrearObservadores.Vestir.
            var vision = new GameObject("Vision");
            vision.layer = capsula.layer;
            vision.transform.SetParent(capsula.transform, false);
            vision.transform.position = ojo ? capsula.transform.TransformPoint(new Vector3(0f, centroLocal, 0f))
                                            : capsula.transform.TransformPoint(new Vector3(0f, baseLocal, 0f)) + Vector3.up * 1.6f;
            vision.transform.rotation = Quaternion.LookRotation(Vector3.left);
            vision.transform.localScale = inversa;
            vision.AddComponent<SphereCollider>().isTrigger = true;
            var obs = vision.AddComponent<Observador>();
            obs.alcance = ojo ? 9f : 7f;                          // los ojos vigilan desde lo alto: miran hacia el pasillo
            obs.anguloVision = ojo ? 80f : 70f;
            obs.conoVertical = true;
            vision.GetComponent<SphereCollider>().radius = CrearObservadores.RadioGuardado;
            p.GetComponent<ObservadorVisual>().observador = obs;
            var ot = p.GetComponent<OjoTinta>();
            if (ot != null) ot.observador = obs;

            var piedraPrevia = capsula.GetComponent<PiedraHonda>();
            if (piedraPrevia != null) Object.DestroyImmediate(piedraPrevia);         // antes que el EnemigoHumano que requiere
            var viejoEnemigo = capsula.GetComponent<EnemigoHumano>();
            if (viejoEnemigo != null) Object.DestroyImmediate(viejoEnemigo);
            var viejoOjo = capsula.GetComponent<OjoTintaEnemigo>();
            if (viejoOjo != null) Object.DestroyImmediate(viejoOjo);
            if (ojo)
            {   // patrulla por la estantería, barre con la mirada y escupe tinta al ver al robot
                var oe = capsula.AddComponent<OjoTintaEnemigo>();
                oe.observador = obs;
                oe.ojo = ot;
                oe.personaje = p.transform;
            }
            TipoEnemigo? tipo = TipoPara(personaje);
            if (tipo == null) return;
            var e = capsula.AddComponent<EnemigoHumano>();
            e.Configurar(tipo.Value);
            e.limiteIzqMinimo = CrearObservadores.ZonaInicio;
            e.visual = p.GetComponent<ObservadorVisual>();
            e.observador = obs;
            e.personaje = p.transform;
            if (personaje.StartsWith("Guerrero_Honda")) capsula.AddComponent<PiedraHonda>();   // la honda lanza piedras, no flechas
        }
    }
}
