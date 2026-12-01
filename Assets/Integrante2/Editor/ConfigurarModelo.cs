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

        public MaterialModelo(string nombre, bool dosCaras = false, float emision = 1f, bool emisionPorScript = false,
                              bool transparente = false)
        {
            this.nombre = nombre;
            this.dosCaras = dosCaras;
            this.emision = emision;
            this.emisionPorScript = emisionPorScript;
            this.transparente = transparente;
        }
    }

    public static bool Configurar(string carpeta, string nombreFbx, string prefijoTexturas, params MaterialModelo[] materiales)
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
            creados[i] = CrearMaterial(carpeta, texturas, materiales[i]);

        ConfigurarFbx(rutaFbx, materiales, creados);
        CrearController(rutaFbx, carpeta + "/" + nombreFbx + ".controller");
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
    static void Superficie(Material m, bool transparente)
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

    static void ConfigurarFbx(string rutaFbx, MaterialModelo[] datos, Material[] materiales)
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
        if (porDefecto.Length > 0)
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
