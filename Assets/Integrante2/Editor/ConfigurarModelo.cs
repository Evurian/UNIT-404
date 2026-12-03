using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Configuracion comun de los modelos de los jefes exportados desde Blender
// (Assets/Integrante2/Modelos/<Jefe>, scripts <criatura>/unity/scripts/*_unity_*.py del proyecto de Blender):
//   - Texturas del atlas horneado: <prefijo>_color, _normal, _MetallicSmoothness y _emision (4096).
//   - Materiales URP Lit con el atlas (uno por material del FBX: dos caras, emision mas fuerte...).
//   - FBX: rig Generic, un clip "Idle" en bucle con toda la linea de tiempo y blendshapes.
//   - Animator Controller con el Idle.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab del jefe.
public static class ConfigurarModelo
{
    // Un material del FBX y como se crea en Unity.
    public struct MaterialModelo
    {
        public string nombre;        // el mismo nombre que en Blender (asi se remapea)
        public bool dosCaras;        // piezas finas sin grosor (membranas)
        public float emision;        // multiplicador de la emision (HDR): 1 = como se horneo
        // Sin mapa de emision y con emision negra: para piezas que brillan por script
        // (_EmissionColor con MaterialPropertyBlock, p. ej. las armas de Chiyou).
        public bool emisionPorScript;
        // Transparente con el alfa del BaseMap (crin y cola de arena de Cronos, que se desvanecen).
        public bool transparente;
        // Texturas propias en vez del atlas (p. ej. "Hacha": Texturas/Hacha_color, _normal,
        // _MetallicSmoothness y, si esta, _occlusion). Vacio = las del atlas del modelo.
        public string prefijoTexturas;

        public MaterialModelo(string nombre, bool dosCaras = false, float emision = 1f, bool emisionPorScript = false,
                              bool transparente = false, string prefijoTexturas = null)
        {
            this.nombre = nombre;
            this.dosCaras = dosCaras;
            this.emision = emision;
            this.emisionPorScript = emisionPorScript;
            this.transparente = transparente;
            this.prefijoTexturas = prefijoTexturas;
        }
    }

    // Un clip cortado de la linea de tiempo del FBX (fotogramas de Blender, 24 fps).
    // "Idle" es el estado por defecto; "Golpe" va en una capa aditiva aparte; "Muerte" se queda
    // en su ultima pose; los que van en bucle (Caminar) siguen hasta que se pida otro; los demas
    // vuelven solos al Idle al terminar.
    public struct Clip
    {
        public string nombre;
        public int desde, hasta;     // fotogramas de Blender (el idle empieza en 1)
        public bool bucle;

        public Clip(string nombre, int desde, int hasta, bool bucle = false)
        {
            this.nombre = nombre;
            this.desde = desde;
            this.hasta = hasta;
            this.bucle = bucle;
        }
    }

    public static bool Configurar(string carpeta, string nombreFbx, string prefijoTexturas, params MaterialModelo[] materiales)
    {
        return Configurar(carpeta, nombreFbx, prefijoTexturas, null, materiales);
    }

    // Con clips: el FBX trae el idle y las animaciones de accion en una sola linea de tiempo.
    public static bool Configurar(string carpeta, string nombreFbx, string prefijoTexturas, Clip[] clips,
                                  params MaterialModelo[] materiales)
    {
        string rutaFbx = carpeta + "/" + nombreFbx + ".fbx";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx) == null)
        {
            Debug.LogError("[Integrante2] No existe " + rutaFbx + ". Exportalo desde Blender (*_unity_fbx.py).");
            return false;
        }
        string texturas = carpeta + "/Texturas/" + prefijoTexturas;
        Textura(texturas + "_color", TextureImporterType.Default, true, false);
        Textura(texturas + "_normal", TextureImporterType.NormalMap, false, false);
        Textura(texturas + "_MetallicSmoothness", TextureImporterType.Default, false, true);
        Textura(texturas + "_emision", TextureImporterType.Default, true, false);

        var creados = new Material[materiales.Length];
        for (int i = 0; i < materiales.Length; i++)
        {
            string propias = texturas;
            if (!string.IsNullOrEmpty(materiales[i].prefijoTexturas))
            {
                propias = carpeta + "/Texturas/" + materiales[i].prefijoTexturas;
                Textura(propias + "_color", TextureImporterType.Default, true, false);
                Textura(propias + "_normal", TextureImporterType.NormalMap, false, false);
                Textura(propias + "_MetallicSmoothness", TextureImporterType.Default, false, true);
                if (Tex(propias + "_occlusion") != null)
                    Textura(propias + "_occlusion", TextureImporterType.Default, false, false);
            }
            creados[i] = CrearMaterial(carpeta, propias, materiales[i]);
        }

        ConfigurarFbx(rutaFbx, materiales, creados, clips);
        if (clips == null) CrearController(rutaFbx, carpeta + "/" + nombreFbx + ".controller");
        else CrearControllerConAcciones(rutaFbx, carpeta + "/" + nombreFbx + ".controller", clips);
        AssetDatabase.SaveAssets();
        Debug.Log("[Integrante2] Modelo " + nombreFbx + " configurado.");
        return true;
    }

    static void Textura(string rutaSinExtension, TextureImporterType tipo, bool srgb, bool alfaDelArchivo)
    {
        string ruta = rutaSinExtension + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        if (ti == null) { Debug.LogError("[Integrante2] Falta " + ruta); return; }
        ti.textureType = tipo;
        ti.sRGBTexture = srgb;
        ti.maxTextureSize = 4096;
        ti.mipmapEnabled = true;
        ti.alphaIsTransparency = false;
        if (alfaDelArchivo) ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.SaveAndReimport();
    }

    static Texture2D Tex(string rutaSinExtension)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(rutaSinExtension + ".png");
    }

    static Material CrearMaterial(string carpeta, string texturas, MaterialModelo datos)
    {
        string ruta = carpeta + "/" + datos.nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null)
        {
            m = new Material(s);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.shader = s;
        m.SetTexture("_BaseMap", Tex(texturas + "_color"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", Tex(texturas + "_normal"));
        m.SetFloat("_BumpScale", 1f);
        m.SetTexture("_MetallicGlossMap", Tex(texturas + "_MetallicSmoothness"));
        m.SetFloat("_Smoothness", 1f);                 // con mapa: escala de la suavidad del alfa
        m.SetFloat("_SmoothnessTextureChannel", 0f);   // suavidad en el alfa del mapa de metal
        Texture2D ao = Tex(texturas + "_occlusion");
        m.SetTexture("_OcclusionMap", ao);
        m.SetFloat("_OcclusionStrength", 1f);
        if (ao != null) m.EnableKeyword("_OCCLUSIONMAP"); else m.DisableKeyword("_OCCLUSIONMAP");
        m.SetTexture("_EmissionMap", datos.emisionPorScript ? null : Tex(texturas + "_emision"));
        m.SetColor("_EmissionColor", datos.emisionPorScript ? Color.black : Color.white * datos.emision);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetFloat("_Cull", datos.dosCaras ? 0f : 2f);  // 0 = Both, 2 = Back
        m.doubleSidedGI = datos.dosCaras;
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.EnableKeyword("_EMISSION");
        Superficie(m, datos.transparente);
        EditorUtility.SetDirty(m);
        return m;
    }

    // URP Lit opaco o transparente (mezcla alfa, sin escribir profundidad).
    public static void Superficie(Material m, bool transparente)
    {
        m.SetFloat("_Surface", transparente ? 1f : 0f);
        m.SetFloat("_Blend", 0f);                                           // Alpha
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_SrcBlend", (float)(transparente ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
        m.SetFloat("_DstBlend", (float)(transparente ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.Zero));
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)(transparente ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.Zero));
        m.SetFloat("_ZWrite", transparente ? 0f : 1f);
        m.SetOverrideTag("RenderType", transparente ? "Transparent" : "Opaque");
        m.renderQueue = transparente ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
        if (transparente) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetShaderPassEnabled("DepthOnly", !transparente);
        m.SetShaderPassEnabled("ShadowCaster", !transparente);
    }

    static void ConfigurarFbx(string rutaFbx, MaterialModelo[] datos, Material[] materiales, Clip[] clips)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(rutaFbx);
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = true;
        mi.importAnimation = true;
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.importTangents = ModelImporterTangents.CalculateMikk;   // como en el horneado de Blender
        mi.meshCompression = ModelImporterMeshCompression.Off;

        // Un solo clip: toda la linea de tiempo en bucle.
        ModelImporterClipAnimation[] porDefecto = mi.defaultClipAnimations;
        if (porDefecto.Length > 0 && clips != null)
        {
            // El clip por defecto empieza en el fotograma 1 de Blender: de ahi sale el desfase.
            ModelImporterClipAnimation c0 = porDefecto[0];
            float desfase = c0.firstFrame - 1f;
            var cortados = new ModelImporterClipAnimation[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                var c = new ModelImporterClipAnimation
                {
                    takeName = c0.takeName,
                    name = clips[i].nombre,
                    firstFrame = clips[i].desde + desfase,
                    lastFrame = clips[i].hasta + desfase,
                    loopTime = clips[i].bucle,
                    loopPose = false,
                };
                cortados[i] = c;
            }
            mi.clipAnimations = cortados;
        }
        else if (porDefecto.Length > 0)
        {
            ModelImporterClipAnimation c = porDefecto[0];
            c.name = "Idle";
            c.loopTime = true;
            c.loopPose = false;   // el idle de Blender ya cierra el bucle
            mi.clipAnimations = new[] { c };
        }

        // Los materiales del FBX se cambian por los del atlas.
        foreach (var r in mi.GetExternalObjectMap()) mi.RemoveRemap(r.Key);
        for (int i = 0; i < datos.Length; i++)
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), datos[i].nombre), materiales[i]);
        mi.SaveAndReimport();
    }

    static void CrearControllerConAcciones(string rutaFbx, string rutaController, Clip[] clips)
    {
        var porNombre = new System.Collections.Generic.Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(rutaFbx))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) porNombre[c.name] = c;

        AssetDatabase.DeleteAsset(rutaController);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(rutaController);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState idle = null;
        var acciones = new System.Collections.Generic.List<AnimatorState>();
        foreach (Clip datos in clips)
        {
            if (datos.nombre == AnimacionJefe.EstadoGolpe) continue;
            if (!porNombre.TryGetValue(datos.nombre, out AnimationClip clip))
            {
                Debug.LogError("[Integrante2] " + rutaFbx + " no trae el clip " + datos.nombre);
                continue;
            }
            AnimatorState e = sm.AddState(datos.nombre);
            e.motion = clip;
            if (datos.nombre == AnimacionJefe.EstadoIdle) idle = e;
            // En bucle (Caminar): se queda hasta que AnimacionJefe pida otro estado.
            else if (datos.nombre != AnimacionJefe.EstadoMuerte && !datos.bucle) acciones.Add(e);
        }
        if (idle == null) { Debug.LogError("[Integrante2] Falta el clip Idle en " + rutaFbx); return; }
        sm.defaultState = idle;
        foreach (AnimatorState e in acciones)
        {
            AnimatorStateTransition t = e.AddTransition(idle);
            t.hasExitTime = true;
            t.exitTime = 1f;
            t.hasFixedDuration = true;
            t.duration = 0.2f;
        }

        // Golpe recibido: capa aditiva encima de lo que este haciendo (un ataque, el idle...).
        if (porNombre.TryGetValue(AnimacionJefe.EstadoGolpe, out AnimationClip golpe))
        {
            ctrl.AddLayer(AnimacionJefe.CapaGolpe);
            AnimatorControllerLayer[] capas = ctrl.layers;
            AnimatorControllerLayer capa = capas[capas.Length - 1];
            capa.blendingMode = AnimatorLayerBlendingMode.Additive;
            capa.defaultWeight = 1f;
            ctrl.layers = capas;
            AnimatorStateMachine smg = capa.stateMachine;
            AnimatorState nada = smg.AddState("Nada");
            smg.defaultState = nada;
            AnimatorState eg = smg.AddState(AnimacionJefe.EstadoGolpe);
            eg.motion = golpe;
            AnimatorStateTransition vuelta = eg.AddTransition(nada);
            vuelta.hasExitTime = true;
            vuelta.exitTime = 1f;
            vuelta.hasFixedDuration = true;
            vuelta.duration = 0.05f;
        }
        EditorUtility.SetDirty(ctrl);
    }

    static void CrearController(string rutaFbx, string rutaController)
    {
        AnimationClip idle = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(rutaFbx))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) idle = c;
        if (idle == null) { Debug.LogError("[Integrante2] " + rutaFbx + " no trae el clip Idle."); return; }

        AssetDatabase.DeleteAsset(rutaController);
        AnimatorController.CreateAnimatorControllerAtPathWithClip(rutaController, idle);
    }
}
