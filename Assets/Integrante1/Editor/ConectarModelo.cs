using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// UNIT-404 > Conectar modelo 3D al prefab
// Pone UNIT404.fbx (exportado de unit_juego.blend) como hijo "Modelo" del prefab, oculta la esfera gris,
// crea materiales URP con emision para las partes que brillan, prepara las llamas y asigna el disparo de Pulso.
// Se puede repetir: reemplaza el "Modelo" anterior.
public static class ConectarModelo
{
    const string PrefabPath = "Assets/Integrante1/Prefabs/UNIT-404.prefab";
    const string ModelPath = "Assets/Integrante1/Modelos/UNIT404.fbx";
    const string PulsePath = "Assets/Integrante1/Modelos/UNIT404_Pulso.fbx";
    const string RepairPath = "Assets/Integrante1/Modelos/UNIT404_Reparacion.fbx";
    const string MaterialsDir = "Assets/Integrante1/Materiales";
    const float BodyDiameter = 1f;   // igual al SphereCollider (radio 0.5)

    // Materiales del FBX que deben brillar: nombre -> color de emision (HDR).
    static readonly Dictionary<string, Color> Glow = new Dictionary<string, Color>
    {
        { "Cyan_Glow",        new Color(0.25f, 0.95f, 1f) * 2.5f },
        { "Visor_Glow_Flash", new Color(0.2f, 0.9f, 1f) * 3f },
        { "Flame_Mat",        new Color(0.55f, 0.9f, 1f) * 4f },
        { "Shot_Mat",         new Color(0.3f, 1f, 1f) * 4f },
        { "Repair_Glow",      new Color(0.3f, 1f, 0.4f) * 3f },
    };

    // Materiales que en Blender son transparentes pero el FBX los trae opacos: nombre -> (color con alfa, emision).
    // Visor_Halo envolvia la pantalla y la tapaba; Window_Glass tapaba la vitrina.
    static readonly Dictionary<string, (Color color, Color emission)> Transparent = new Dictionary<string, (Color, Color)>
    {
        { "Visor_Halo",   (new Color(0.1f, 0.8f, 1f, 0.18f),  new Color(0.1f, 0.8f, 1f) * 0.6f) },
        { "Window_Glass", (new Color(0.75f, 0.92f, 1f, 0.12f), Color.black) },
    };

    [MenuItem("UNIT-404/Conectar modelo 3D al prefab")]
    public static void Run()
    {
        ActualizarPrefabJugador.Run();

        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var pulseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PulsePath);
        var repairAsset = PrepareRepairAsset();
        if (modelAsset == null) { Debug.LogError("No se encuentra " + ModelPath); return; }

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // 1. Quitar el modelo anterior y ocultar la esfera de prueba (el collider se queda).
            var old = root.transform.Find("Modelo");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var sphere = root.GetComponent<MeshRenderer>();
            if (sphere != null) sphere.enabled = false;

            // 2. Instanciar el FBX como hijo "Modelo".
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Modelo";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            SetLayerRecursive(model, root.layer);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            // 3. Comprobar escala y orientacion con la malla del cuerpo.
            var body = FindDeep(model.transform, "Cuerpo");
            var screen = FindDeep(model.transform, "Pantalla");
            if (body == null) throw new System.Exception("El FBX no tiene la malla 'Cuerpo'.");
            FixScaleAndFacing(root.transform, model.transform, body, screen);

            // 4. Materiales con emision.
            ApplyGlowMaterials(model);

            // 5. Llamas: un pivote por llama en la boquilla, alineado con el modelo; PlayerVisual escala su eje Y.
            var pivots = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var flame = FindDeep(model.transform, "Llama_" + i);
                if (flame == null) continue;
                var pivot = new GameObject("LlamaPivote_" + i).transform;
                pivot.SetParent(flame.parent, false);
                pivot.position = flame.position;
                pivot.rotation = model.transform.rotation;
                flame.SetParent(pivot, true);
                foreach (var r in flame.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pivot.gameObject.SetActive(false);   // se encienden al usar el propulsor
                pivots.Add(pivot);
            }

            // 6. Componente visual.
            var visual = root.GetComponent<PlayerVisual>();
            if (visual == null) visual = root.AddComponent<PlayerVisual>();
            visual.model = model.transform;
            visual.flames = pivots.ToArray();
            visual.screen = screen != null ? screen.GetComponent<Renderer>() : null;

            // 7. Disparo de Pulso.
            var abilities = root.GetComponent<ChipAbilities>();
            if (abilities != null && pulseAsset != null)
            {
                abilities.pulseVisual = pulseAsset;
                ApplyGlowMaterialsToAsset(pulseAsset);
            }

            // 8. Animacion de Reparacion (Blender).
            if (abilities != null && repairAsset != null) abilities.repairVisual = repairAsset;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("[ConectarModelo] Listo: modelo, " + pivots.Count + " llamas, pantalla " + (screen != null ? "si" : "no") +
                      ", disparo de Pulso " + (pulseAsset != null ? "si" : "no") +
                      ", animacion de Reparacion " + (repairAsset != null ? "si" : "no") + ".");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[ConectarModelo] " + e.Message);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // El FBX de Reparacion lleva un clip de Blender: se importa como Legacy (se reproduce con el componente
    // Animation, sin Animator Controller) y con su material verde brillante.
    static GameObject PrepareRepairAsset()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(RepairPath);
        if (asset == null) { Debug.LogWarning("[ConectarModelo] No se encuentra " + RepairPath); return null; }
        var importer = AssetImporter.GetAtPath(RepairPath) as ModelImporter;
        if (importer != null && importer.animationType != ModelImporterAnimationType.Legacy)
        {
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            importer.SaveAndReimport();
            asset = AssetDatabase.LoadAssetAtPath<GameObject>(RepairPath);
        }
        ApplyGlowMaterialsToAsset(asset);
        return AssetDatabase.LoadAssetAtPath<GameObject>(RepairPath);
    }

    static void FixScaleAndFacing(Transform root, Transform model, Transform body, Transform screen)
    {
        // Orientacion: la pantalla debe quedar hacia +Z y las llamas abajo.
        if (screen != null)
        {
            Vector3 local = root.InverseTransformPoint(BoundsOf(screen).center);
            if (local.z < 0f)
            {
                model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;
                Debug.LogWarning("[ConectarModelo] La pantalla miraba hacia -Z: se giro el modelo 180 grados.");
            }
        }

        // Escala: el cuerpo debe medir BodyDiameter de alto.
        Bounds b = BoundsOf(body);
        float height = b.size.y;
        if (height > 0.0001f && Mathf.Abs(height - BodyDiameter) > 0.05f)
        {
            float k = BodyDiameter / height;
            model.localScale *= k;
            Debug.LogWarning("[ConectarModelo] El cuerpo media " + height.ToString("0.###") + " m: se escalo x" + k.ToString("0.###"));
            b = BoundsOf(body);
        }

        // Centro de la esfera sobre el pivote del jugador.
        Vector3 offset = root.InverseTransformPoint(b.center);
        offset.x = 0f;   // las aletas son simetricas; solo corregir alto y profundidad
        model.localPosition -= offset;
    }

    static Bounds BoundsOf(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position, Vector3.zero);
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static void ApplyGlowMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var glow = GlowMaterial(mats[i]);
                if (glow != null) { mats[i] = glow; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    // El FBX del Pulso es un asset: su material se cambia en el importador (remapeo de materiales).
    static void ApplyGlowMaterialsToAsset(GameObject asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        bool changed = false;
        foreach (var r in asset.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                var glow = GlowMaterial(m);
                if (glow == null) continue;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), BaseName(m.name)), glow);
                changed = true;
            }
        }
        if (changed) importer.SaveAndReimport();
    }

    static Material GlowMaterial(Material source)
    {
        string name = BaseName(source.name);
        bool glow = Glow.TryGetValue(name, out Color emission);
        bool transparent = Transparent.TryGetValue(name, out var clear);
        if (!glow && !transparent) return null;

        if (!AssetDatabase.IsValidFolder(MaterialsDir))
            AssetDatabase.CreateFolder("Assets/Integrante1", "Materiales");
        string path = MaterialsDir + "/M_" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Debug.LogWarning("No se encontro el shader URP/Lit"); return null; }
        mat = new Material(shader) { name = "M_" + name };

        if (transparent)
        {
            mat.SetColor("_BaseColor", clear.color);
            mat.SetFloat("_Smoothness", 0.9f);
            MakeTransparent(mat);
            emission = clear.emission;
        }
        else
        {
            Color baseColor = emission.maxColorComponent > 1f ? emission / emission.maxColorComponent : emission;
            mat.SetColor("_BaseColor", baseColor);
        }

        if (emission.maxColorComponent > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // URP Lit: Surface Type = Transparent, Blend = Alpha.
    static void MakeTransparent(Material mat)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetShaderPassEnabled("ShadowCaster", false);
    }

    // "Cyan_Glow (Instance)" o "Cyan_Glow.001" -> "Cyan_Glow"
    static string BaseName(string n)
    {
        n = n.Replace(" (Instance)", "");
        int dot = n.LastIndexOf('.');
        if (dot > 0 && int.TryParse(n.Substring(dot + 1), out _)) n = n.Substring(0, dot);
        return n;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            var r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
    }
}
