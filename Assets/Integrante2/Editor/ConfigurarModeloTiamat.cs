using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Tiamat
// Prepara el modelo de Tiamat exportado desde Blender (Assets/Integrante2/Modelos/Tiamat):
//   - FBX: rig Generic, clip "Idle" (8 s, en bucle) y blendshapes (cara, crestas, membrana).
//   - Texturas: normal map y mapas lineales (metal/suavidad), 4096.
//   - Materiales URP Lit con el atlas horneado: Tiamat_Atlas y Tiamat_Atlas_DosCaras (membrana y
//     aletas finas, Render Face = Both).
//   - Animator Controller con el Idle.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Tiamat/unity/scripts/ del proyecto de Blender (tiamat_unity_*.py).
public static class ConfigurarModeloTiamat
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Tiamat";
    public const string RutaFbx = Carpeta + "/Tiamat.fbx";
    public const string RutaController = Carpeta + "/Tiamat.controller";
    const string Texturas = Carpeta + "/Texturas";

    // Piezas finas que se ven por los dos lados (en Blender no tienen grosor).
    static readonly string[] DosCaras = { "Tiamat_Atlas_DosCaras" };

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Tiamat")]
    public static void Configurar()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaFbx) == null)
        {
            Debug.LogError("[Integrante2] No existe " + RutaFbx + ". Exportalo desde Blender (tiamat_unity_fbx.py).");
            return;
        }
        ConfigurarTexturas();
        Material frente = CrearMaterial("Tiamat_Atlas", false);
        Material dos = CrearMaterial("Tiamat_Atlas_DosCaras", true);
        ConfigurarFbx(frente, dos);
        CrearController();
        AssetDatabase.SaveAssets();
        Debug.Log("[Integrante2] Modelo de Tiamat configurado.");
    }

    static void ConfigurarTexturas()
    {
        Textura("Tiamat_color", TextureImporterType.Default, true);
        Textura("Tiamat_normal", TextureImporterType.NormalMap, false);
        Textura("Tiamat_MetallicSmoothness", TextureImporterType.Default, false);
        Textura("Tiamat_emision", TextureImporterType.Default, true);
    }

    static void Textura(string nombre, TextureImporterType tipo, bool srgb)
    {
        string ruta = Texturas + "/" + nombre + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        if (ti == null) { Debug.LogError("[Integrante2] Falta " + ruta); return; }
        ti.textureType = tipo;
        ti.sRGBTexture = srgb;
        ti.maxTextureSize = 4096;
        ti.mipmapEnabled = true;
        ti.alphaIsTransparency = false;
        if (nombre == "Tiamat_MetallicSmoothness") ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.SaveAndReimport();
    }

    static Texture2D Tex(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Texturas + "/" + nombre + ".png");
    }

    public static Material CrearMaterial(string nombre, bool dosCaras)
    {
        string ruta = Carpeta + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null)
        {
            m = new Material(s);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.shader = s;
        m.SetTexture("_BaseMap", Tex("Tiamat_color"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", Tex("Tiamat_normal"));
        m.SetFloat("_BumpScale", 1f);
        m.SetTexture("_MetallicGlossMap", Tex("Tiamat_MetallicSmoothness"));
        m.SetFloat("_Smoothness", 1f);                 // con mapa: escala de la suavidad del alfa
        m.SetFloat("_SmoothnessTextureChannel", 0f);   // suavidad en el alfa del mapa de metal
        m.SetTexture("_EmissionMap", Tex("Tiamat_emision"));
        m.SetColor("_EmissionColor", Color.white);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetFloat("_Cull", dosCaras ? 0f : 2f);        // 0 = Both, 2 = Back
        m.doubleSidedGI = dosCaras;
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
        return m;
    }

    static void ConfigurarFbx(Material frente, Material dos)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(RutaFbx);
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = true;
        mi.importAnimation = true;
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.importTangents = ModelImporterTangents.CalculateMikk;   // como en el horneado de Blender
        mi.meshCompression = ModelImporterMeshCompression.Off;

        // Un solo clip: toda la linea de tiempo (1-192) en bucle.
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
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Tiamat_Atlas"), frente);
        foreach (string n in DosCaras)
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), dos);
        mi.SaveAndReimport();
    }

    static void CrearController()
    {
        AnimationClip idle = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(RutaFbx))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) idle = c;
        if (idle == null) { Debug.LogError("[Integrante2] El FBX no trae el clip Idle."); return; }

        AssetDatabase.DeleteAsset(RutaController);
        AnimatorController.CreateAnimatorControllerAtPathWithClip(RutaController, idle);
    }
}
