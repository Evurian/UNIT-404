using System;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Fase 3 del selector de niveles: arma la escena Mapa (vista frontal 2.5D) con piezas ya existentes de cada cultura.
// Las 8 islas van en fila sobre pedestales, con el nombre encima; la camara fija las encuadra todas.
// Menu: UNIT-404 > Construir escena Mapa (selector de niveles). Se puede repetir: rehace la escena entera.
// Los .fbx de Integrante 3 y 4 se instancian sin modificarlos; el camino, los nodos y los candados se crean aqui.
public static class ConstruirMapa
{
    public const string ScenePath = "Assets/Integrante1/Scenes/Mapa.unity";
    const string MatFolder = "Assets/Integrante1/Materiales/Mapa";
    const string Art4 = "Assets/Integrante4/Art/";
    const string Art3 = "Assets/Integrante3/Art/";
    const string ScreensFolder = Art4 + "Screens/";
    const string RobotPath = "Assets/Integrante1/Modelos/UNIT404";
    const string BodyFontPath = Art4 + "Fonts/Kenney Future SDF.asset";
    const string TitleFontPath = Art4 + "Fonts/Metamorphous SDF.asset";

    static readonly string[] Prefix =
    {
        Art4 + "Mesopotamia/mesopotamia", Art4 + "Egipto/egipto", Art4 + "Grecia/grecia", Art4 + "China/china",
        Art3 + "Mayas/mayas", Art3 + "Aztecas/aztecas", Art3 + "Incas/incas", Art3 + "Archivo/archivo",
    };
    static readonly string[] Monument = { "landmark", "landmark", "landmark", "landmark", "tower", "tower", "intihuatana", "tower" };
    static readonly string[][] Props =
    {
        new[] { "lamassu", "palm" }, new[] { "sphinx", "obelisk" }, new[] { "olive", "amphorae" }, new[] { "lantern", "bamboo" },
        new[] { "ceiba", "stela" }, new[] { "piedrasol", "maguey" }, new[] { "llama", "qolqa" }, new[] { "bookcase", "globo" },
    };

    // Fila de izquierda a derecha; las pares un poco mas altas para que el camino suba y baje.
    const float Spacing = 6.6f;
    static readonly Vector3[] Pos = BuildPositions();
    static Vector3[] BuildPositions()
    {
        var pos = new Vector3[8];
        for (int i = 0; i < pos.Length; i++) pos[i] = new Vector3((i - 3.5f) * Spacing, i % 2 == 1 ? 1.3f : 0f, 0f);
        return pos;
    }

    // Cajas maximas (ancho/fondo x alto) de la decoracion; la plataforma mide ~5 de ancho.
    const float MonumentXZ = 4.4f, MonumentY = 5.6f;
    const float PropXZ = 2.3f, PropY = 3.2f;

    const float Pitch = 12f;                                            // camara frontal, apenas inclinada
    static readonly Quaternion Facing = Quaternion.Euler(Pitch, 0f, 0f); // textos y candados miran a la camara
    static readonly Color Background = Hex("#16110D");
    static readonly Color PanelColor = Hex("#1B1510", 0.94f);
    static readonly Color BoxColor = Hex("#120E0A", 0.95f);
    static readonly Color Muted = Hex("#A8977A");
    static readonly Color Label = Hex("#E4D8BF");   // etiquetas sobre la ilustracion: claras para leerse
    static readonly Color TextColor = Hex("#F4ECDD");
    static readonly Color Gold = Hex("#FFC233");

    static TMP_FontAsset bodyFont, titleFont;

    [MenuItem("UNIT-404/Construir escena Mapa (selector de niveles)")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
        titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var mats = Materials();

        Lighting();
        var cam = CreateCamera();
        BuildMist();

        var map = new GameObject("Mapa").AddComponent<MapaNiveles>();
        map.cam = cam;
        map.pitch = Pitch;
        map.focus = BuildFocus();
        map.lockedMaterial = mats.locked;
        map.nodeMaterial = mats.node;
        map.litPathMaterial = mats.litPath;
        map.dimPathMaterial = mats.dimPath;

        var islandsRoot = new GameObject("Islas").transform;
        for (int i = 0; i < Pos.Length; i++) map.islands[i] = BuildIsland(i, islandsRoot, mats);

        var pathRoot = new GameObject("Camino").transform;
        for (int i = 0; i < Pos.Length - 1; i++)
            map.segments[i] = BuildSegment(i, map.islands[i].stop.position, map.islands[i + 1].stop.position, pathRoot, mats.dimPath);

        map.robot = BuildRobot();
        BuildUi(map);

        EditorUtility.SetDirty(map);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[ConstruirMapa] Escena guardada en " + ScenePath);
    }

    // ---------- Materiales ----------

    struct Mats { public Material locked, node, litPath, dimPath, lockIcon, pedestal; }

    static Mats Materials()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/Integrante1/Materiales", "Mapa");
        return new Mats
        {
            locked = Mat("Mapa_Bloqueado", false, Hex("#2E261E")),
            node = Mat("Mapa_Nodo", false, Color.white, true),
            litPath = Mat("Mapa_CaminoEncendido", true, Hex("#FF9A2E")),
            dimPath = Mat("Mapa_CaminoApagado", true, Hex("#3A3027")),
            lockIcon = Mat("Mapa_Candado", false, Hex("#8A7D6C")),
            pedestal = Mat("Mapa_Pedestal", false, Hex("#2B221A")),
        };
    }

    static Material Mat(string name, bool unlit, Color color, bool emissive = false)
    {
        string path = MatFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = unlit
                ? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")
                : Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
        if (emissive)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- Escena ----------

    static void Lighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("#3C3128");
        // Niebla del color del fondo: los fondos lejanos se apagan y las islas resaltan.
        // MapaNiveles ajusta las distancias segun donde quede la camara.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Background;

        var sun = new GameObject("Luz").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Hex("#FFE2B8");
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(38f, 25f, 0f);   // de frente, desde arriba a la izquierda
    }

    static Camera CreateCamera()
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        go.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        cam.fieldOfView = 28f;
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 250f;
        go.transform.rotation = Facing;
        go.transform.position = new Vector3(0f, 14f, -60f);   // MapaNiveles la recoloca para que entren todas las islas
        return cam;
    }

    static MapaNiveles.Isla BuildIsland(int i, Transform parent, Mats mats)
    {
        int level = i + 1;
        string culture = CulturePalette.CultureName(level);
        var root = new GameObject("Isla_" + level + "_" + culture).transform;
        root.SetParent(parent);
        root.position = Pos[i];

        var platform = Place(Prefix[i] + "_platform", root, Vector3.zero, 5f, 1.2f, 0f);
        float top = platform != null ? WorldBounds(platform).max.y - root.position.y : 0.5f;
        // Decoracion a escala de la plataforma (como el selector de PvZ2): el monumento domina el fondo y
        // los dos props flanquean al frente; entre los tres cubren casi toda la superficie.
        var monument = Place(Prefix[i] + "_" + Monument[i], root, new Vector3(0f, top - 0.05f, 1.0f), MonumentXZ, MonumentY, 180f);
        var propA = Place(Prefix[i] + "_" + Props[i][0], root, new Vector3(-1.55f, top - 0.05f, -0.2f), PropXZ, PropY, 160f);
        var propB = Place(Prefix[i] + "_" + Props[i][1], root, new Vector3(1.55f, top - 0.05f, 0.1f), PropXZ, PropY, 200f);

        // Pedestal oscuro bajo la plataforma: separa cada isla del fondo.
        Cube(root, "Pedestal", new Vector3(0f, -3.4f, 0f), new Vector3(3.8f, 7f, 3.2f), mats.pedestal);

        var node = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        node.name = "Nodo";
        UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>());
        node.transform.SetParent(root);
        node.transform.localPosition = new Vector3(0f, top + 0.04f, -1.4f);
        node.transform.localScale = new Vector3(1.8f, 0.04f, 1.8f);
        var nodeRenderer = node.GetComponent<Renderer>();
        nodeRenderer.sharedMaterial = NodeMaterial(level);   // MapaNiveles lo ajusta al jugar (bloqueado, pulso)

        var stop = new GameObject("Parada").transform;
        stop.SetParent(root);
        stop.localPosition = new Vector3(0f, top + 0.1f, -1.4f);

        var lockIcon = BuildLock(root, new Vector3(0f, top + 2.2f, -1.6f), mats.lockIcon);

        // Nombre encima de la isla (sobre el monumento), siempre de cara a la camara.
        float summit = WorldBounds(platform, monument, propA, propB).max.y - root.position.y;
        var label = new GameObject("Nombre").AddComponent<TextMeshPro>();
        label.transform.SetParent(root);
        label.rectTransform.sizeDelta = new Vector2(Spacing - 0.4f, 1.6f);
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.transform.localPosition = new Vector3(0f, summit + 0.5f, 0f);
        label.transform.rotation = Facing;
        label.fontSize = 6.5f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 3.5f;
        label.fontSizeMax = 6.5f;
        label.enableWordWrapping = false;
        label.lineSpacing = -10f;
        label.outlineWidth = 0.3f;
        label.outlineColor = new Color32(0x12, 0x0E, 0x0A, 0xFF);
        label.alignment = TextAlignmentOptions.Bottom;
        label.richText = true;
        if (bodyFont != null) label.font = bodyFont;
        label.text = MapaNiveles.LabelText(level, culture, 0, 8, true);

        return new MapaNiveles.Isla
        {
            root = root,
            stop = stop,
            renderers = Renderers(platform, monument, propA, propB),
            node = nodeRenderer,
            lockIcon = lockIcon,
            label = label,
        };
    }

    static GameObject BuildLock(Transform parent, Vector3 localPos, Material mat)
    {
        var root = new GameObject("Candado");
        root.transform.SetParent(parent);
        root.transform.localPosition = localPos;
        root.transform.rotation = Facing;
        Cube(root.transform, "Cuerpo", new Vector3(0f, 0f, 0f), new Vector3(0.8f, 0.6f, 0.28f), mat);
        Cube(root.transform, "ArcoIzq", new Vector3(-0.25f, 0.45f, 0f), new Vector3(0.12f, 0.4f, 0.12f), mat);
        Cube(root.transform, "ArcoDer", new Vector3(0.25f, 0.45f, 0f), new Vector3(0.12f, 0.4f, 0.12f), mat);
        Cube(root.transform, "ArcoSup", new Vector3(0f, 0.65f, 0f), new Vector3(0.62f, 0.12f, 0.12f), mat);
        return root;
    }

    static void Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        UnityEngine.Object.DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false);
        c.transform.localPosition = pos;
        c.transform.localScale = scale;
        c.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // Tramo entre las paradas de dos islas, de cara a la camara.
    static LineRenderer BuildSegment(int i, Vector3 from, Vector3 to, Transform parent, Material mat)
    {
        var go = new GameObject("Tramo_" + (i + 1) + "_" + (i + 2));
        go.transform.SetParent(parent);
        var lr = go.AddComponent<LineRenderer>();
        Vector3 dir = (to - from).normalized;
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.View;
        lr.positionCount = 2;
        lr.SetPosition(0, from + dir * 1.1f);
        lr.SetPosition(1, to - dir * 1.1f);
        lr.widthMultiplier = 0.18f;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.sharedMaterial = mat;
        return lr;
    }

    static Transform BuildRobot()
    {
        var root = new GameObject("Robot").transform;
        root.position = Pos[0];
        var model = Place(RobotPath, root, Vector3.zero, 1.6f, 1.7f, 0f);
        if (model == null)
        {
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            UnityEngine.Object.DestroyImmediate(capsule.GetComponent<Collider>());
            capsule.transform.SetParent(root, false);
            capsule.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            capsule.transform.localPosition = Vector3.up * 0.8f;
        }
        return root;
    }

    // ---------- Interfaz (Canvas) ----------

    static void BuildUi(MapaNiveles map)
    {
        var canvasGo = new GameObject("Interfaz");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;   // el ancho manda: la barra de abajo nunca se monta sobre si misma
        canvasGo.AddComponent<GraphicRaycaster>();
        var ui = canvasGo.transform;

        // Cabecera
        MakeText(ui, "Seccion", "UNIT-404 · ARCHIVO DE CULTURAS", 18, Muted, false, TL(60, -40, 700, 26), TextAlignmentOptions.TopLeft);
        MakeText(ui, "Titulo", "Mapa de niveles", 54, TextColor, true, TL(60, -68, 900, 70), TextAlignmentOptions.TopLeft);
        map.totalGlyphs = TotalBox(ui, "Glifos", 2, Gold);
        map.totalSeals = TotalBox(ui, "Sellos", 1, TextColor);
        map.totalBosses = TotalBox(ui, "Guardianes", 0, TextColor);

        // Panel del nivel: barra ancha abajo, para que las islas ocupen el centro de la pantalla.
        var border = MakeImage(ui, "PanelBorde", MapaNiveles.Accent(3), new RectSpec
        { anchorMin = new Vector2(0f, 0f), anchorMax = new Vector2(1f, 0f), pivot = new Vector2(0.5f, 0f), pos = new Vector2(0f, 78f), size = new Vector2(-120f, 214f) });
        map.panelBorder = border;
        var panel = MakeImage(border.transform, "Panel", PanelColor, Stretch(3f)).transform;

        // Fondo: la ilustracion de la cultura cubre todo el panel; encima van el nivel, el nombre, el estado y los datos.
        var artGo = Rect(panel, "Ilustracion", Stretch(0f));
        artGo.gameObject.AddComponent<RectMask2D>();
        var art = Rect(artGo, "Imagen", Stretch(0f)).gameObject.AddComponent<RawImage>();
        art.raycastTarget = false;
        map.cultureImage = art;
        for (int i = 0; i < map.cultureArt.Length; i++)
            map.cultureArt[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(ScreensFolder + "Fondo_" + CulturePalette.CultureName(i + 1) + ".png");
        var shade = MakeImage(artGo, "Sombra", new Color(0.04f, 0.03f, 0.02f, 0.78f), Stretch(0f));
        shade.raycastTarget = false;

        map.levelLabel = MakeText(artGo, "Nivel", "NIVEL 3 · 3D", 24, Label, false, TL(32, -22, 400, 30), TextAlignmentOptions.TopLeft);
        map.cultureName = MakeText(artGo, "Cultura", "Grecia", 76, TextColor, true, TL(32, -52, 480, 96), TextAlignmentOptions.Left);
        map.stateTagBack = MakeImage(artGo, "Estado", MapaNiveles.Accent(3), TL(32, -152, 190, 34));
        map.stateTag = MakeText(map.stateTagBack.transform, "Texto", "Completado", 18, Hex("#120E0A"), false, Stretch(0f), TextAlignmentOptions.Center);
        FitOneLine(map.stateTag, 11f);
        FitOneLine(map.cultureName, 36f);

        // Centro: glifos (solo el titulo, la cuenta y los 8 rombos)
        var glyphBox = Rect(panel, "Glifos", TL(572, -20, 480, 168));
        MakeText(glyphBox, "Etiqueta", "GLIFOS", 22, Label, false, TL(20, -16, 200, 30), TextAlignmentOptions.TopLeft);
        map.glyphCount = MakeText(glyphBox, "Cuenta", "5 / 8", 44, Gold, false, Anchored(new Vector2(1f, 1f), new Vector2(-20f, -8f), new Vector2(200f, 52f), new Vector2(1f, 1f)), TextAlignmentOptions.TopRight);
        for (int i = 0; i < 8; i++)
        {
            var slot = MakeImage(glyphBox, "Glifo_" + (i + 1), Gold, Anchored(new Vector2(0f, 1f), new Vector2(53f + i * 53f, -112f), new Vector2(38f, 38f), new Vector2(0.5f, 0.5f)));
            slot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            map.glyphSlots[i] = slot;
        }

        // Datos: solo etiqueta y valor grande, centrados
        map.sealsText = StatBox(panel, "SELLOS", "2 / 3", TL(1087, -20, 300, 168), TextColor);
        map.scoreText = StatBox(panel, "MEJOR PUNTAJE", "—", TL(1422, -20, 340, 168), Gold);

        // Controles y avisos
        MakeText(ui, "Controles", "<color=#F4ECDD>A / D</color>  moverse por el camino      <color=#F4ECDD>Enter</color>  entrar al nivel      <color=#F4ECDD>Esc</color>  volver al inicio",
            22, Muted, false, Anchored(new Vector2(0f, 0f), new Vector2(60f, 36f), new Vector2(1200f, 32f), new Vector2(0f, 0f)), TextAlignmentOptions.BottomLeft);
        map.message = MakeText(ui, "Aviso", "", 32, Gold, true, Anchored(new Vector2(0.5f, 0f), new Vector2(0f, 320f), new Vector2(1000f, 50f), new Vector2(0.5f, 0f)), TextAlignmentOptions.Center);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        Type module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (module != null) es.AddComponent(module); else es.AddComponent<StandaloneInputModule>();
    }

    static TMP_Text TotalBox(Transform ui, string label, int slotFromRight, Color valueColor)
    {
        float x = -60f - slotFromRight * 206f;
        var box = MakeImage(ui, "Total_" + label, PanelColor, Anchored(new Vector2(1f, 1f), new Vector2(x, -40f), new Vector2(190f, 84f), new Vector2(1f, 1f))).transform;
        MakeText(box, "Etiqueta", label.ToUpperInvariant(), 15, Muted, false, Anchored(new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(160f, 22f), new Vector2(1f, 1f)), TextAlignmentOptions.TopRight);
        return MakeText(box, "Valor", "0 / 0", 32, valueColor, false, Anchored(new Vector2(1f, 0f), new Vector2(-16f, 10f), new Vector2(160f, 42f), new Vector2(1f, 0f)), TextAlignmentOptions.BottomRight);
    }

    static TMP_Text StatBox(Transform parent, string label, string value, RectSpec r, Color valueColor)
    {
        var box = Rect(parent, "Dato_" + label, r);
        var top = new RectSpec { anchorMin = new Vector2(0f, 1f), anchorMax = new Vector2(1f, 1f), pivot = new Vector2(0.5f, 1f), pos = new Vector2(0f, -16f), size = new Vector2(-20f, 26f) };
        MakeText(box, "Etiqueta", label, 22, Label, false, top, TextAlignmentOptions.Top);
        var body = new RectSpec { anchorMin = new Vector2(0f, 0f), anchorMax = new Vector2(1f, 0.72f), pivot = new Vector2(0.5f, 0.5f), pos = Vector2.zero, size = new Vector2(-20f, 0f) };
        var v = MakeText(box, "Valor", value, 62, valueColor, false, body, TextAlignmentOptions.Center);
        FitOneLine(v, 24f);
        return v;
    }

    // ---------- Utilidades ----------

    struct RectSpec { public Vector2 anchorMin, anchorMax, pivot, pos, size; }

    static RectSpec TL(float x, float y, float w, float h) => new RectSpec
    { anchorMin = new Vector2(0f, 1f), anchorMax = new Vector2(0f, 1f), pivot = new Vector2(0f, 1f), pos = new Vector2(x, y), size = new Vector2(w, h) };

    static RectSpec Anchored(Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot) => new RectSpec
    { anchorMin = anchor, anchorMax = anchor, pivot = pivot, pos = pos, size = size };

    static RectSpec Stretch(float inset) => new RectSpec
    { anchorMin = Vector2.zero, anchorMax = Vector2.one, pivot = new Vector2(0.5f, 0.5f), pos = Vector2.zero, size = new Vector2(-2f * inset, -2f * inset) };

    static RectTransform Rect(Transform parent, string name, RectSpec r)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = r.anchorMin;
        rt.anchorMax = r.anchorMax;
        rt.pivot = r.pivot;
        rt.anchoredPosition = r.pos;
        rt.sizeDelta = r.size;
        return rt;
    }

    static Image MakeImage(Transform parent, string name, Color color, RectSpec r)
    {
        var img = Rect(parent, name, r).gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TMP_Text MakeText(Transform parent, string name, string text, float size, Color color, bool title, RectSpec r, TextAlignmentOptions align)
    {
        var t = Rect(parent, name, r).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.richText = true;
        t.raycastTarget = false;
        var font = title ? titleFont : bodyFont;
        if (font != null) t.font = font;
        return t;
    }

    static GameObject InstantiateFbx(string pathNoExt, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pathNoExt + ".fbx");
        if (prefab == null)
        {
            Debug.LogWarning("[ConstruirMapa] No se encontro " + pathNoExt + ".fbx");
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    // Instancia el modelo, lo escala para que quepa en maxXZ x maxY y apoya su base en localPos.
    static GameObject Place(string pathNoExt, Transform parent, Vector3 localPos, float maxXZ, float maxY, float yaw)
    {
        var go = InstantiateFbx(pathNoExt, parent);
        if (go == null) return null;
        var skin = PieceMaterial(pathNoExt);
        if (skin != null) Skin(go, skin);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds b = WorldBounds(go);
        float s = Mathf.Min(maxXZ / Mathf.Max(Mathf.Max(b.size.x, b.size.z), 0.001f), maxY / Mathf.Max(b.size.y, 0.001f));
        go.transform.localScale = Vector3.one * s;
        b = WorldBounds(go);
        Vector3 target = parent.TransformPoint(localPos);
        go.transform.position += target - new Vector3(b.center.x, b.min.y, b.center.z);
        return go;
    }

    // ---------- Materiales de las piezas recicladas ----------

    // Material de la pieza tal como lo usan Integrante 3 y 4: <Cultura>/Materials|Materiales/<pieza>.mat.
    // Si no existe, uno propio en Integrante1/Materiales/Mapa/Piezas con las texturas _albedo/_normal/_emission de la pieza.
    static Material PieceMaterial(string pathNoExt)
    {
        int slash = pathNoExt.LastIndexOf('/');
        string dir = pathNoExt.Substring(0, slash + 1), name = pathNoExt.Substring(slash + 1);
        foreach (string sub in new[] { "Materials/", "Materiales/" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(dir + sub + name + ".mat");
            if (m != null) return m;
        }
        return TexturedMaterial(name, pathNoExt, Color.white);
    }

    static Material TexturedMaterial(string matName, string texPrefix, Color tint)
    {
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPrefix + "_albedo.png");
        if (albedo == null) return null;
        string folder = MatFolder + "/Piezas";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(MatFolder, "Piezas");
        string path = folder + "/" + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", albedo);
        mat.SetTexture("_MainTex", albedo);
        mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(texPrefix + "_normal.png");
        if (normal != null && AssetImporter.GetAtPath(texPrefix + "_normal.png") is TextureImporter ti && ti.textureType == TextureImporterType.NormalMap)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }
        var emission = AssetDatabase.LoadAssetAtPath<Texture2D>(texPrefix + "_emission.png");
        if (emission != null)
        {
            mat.SetTexture("_EmissionMap", emission);
            mat.SetColor("_EmissionColor", Color.white);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Skin(GameObject go, Material mat)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    // Una sola linea que se encoge si el texto es largo (la fuente Kenney Future es ancha).
    static void FitOneLine(TMP_Text t, float min)
    {
        t.enableWordWrapping = false;
        t.enableAutoSizing = true;
        t.fontSizeMin = min;
        t.fontSizeMax = t.fontSize;
        t.overflowMode = TextOverflowModes.Ellipsis;
    }

    static Material NodeMaterial(int level)
    {
        Color accent = MapaNiveles.Accent(level);
        var mat = Mat("Mapa_Nodo_" + CulturePalette.CultureName(level), false, accent, true);
        mat.SetColor("_EmissionColor", accent * 0.5f);
        return mat;
    }

    // Foco que sigue a la isla elegida (lo mueve MapaNiveles).
    static Light BuildFocus()
    {
        var light = new GameObject("Foco").AddComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = 42f;
        light.range = 18f;
        light.intensity = 7f;
        light.color = Hex("#FFE9C8");
        light.shadows = LightShadows.None;
        light.transform.position = Pos[0] + new Vector3(0f, 8f, -5f);
        light.transform.LookAt(Pos[0]);
        return light;
    }

    // Neblina: humo lento detras y debajo de las islas que tapa el vacio (sin piezas de fondo).
    static void BuildMist()
    {
        var mat = MistMaterial();
        var root = new GameObject("Neblina").transform;
        float width = Spacing * (Pos.Length + 3);
        // Banco bajo: cubre los pedestales.  Banco del fondo: cubre el espacio detras de las islas.
        MistBank(root, "Banco_Bajo", new Vector3(0f, -3.2f, -0.5f), new Vector3(width, 2.5f, 6f), 9f, 0.55f, mat, 60f);
        MistBank(root, "Banco_Fondo", new Vector3(0f, 1.5f, 9f), new Vector3(width, 9f, 4f), 13f, 0.35f, mat, 45f);
    }

    static void MistBank(Transform parent, string name, Vector3 center, Vector3 size, float particleSize, float alpha, Material mat, float rate)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;                       // ya esta lleno al abrir la escena
        main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(particleSize * 0.7f, particleSize * 1.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Color c = Hex("#4A3E34");
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(c.r, c.g, c.b, alpha * 0.6f), new Color(c.r, c.g, c.b, alpha));
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = size.x * rate / 100f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.15f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingFudge = 10f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
    }

    // Material de humo propio: textura redonda difuminada generada aqui (Integrante1/Materiales/Mapa).
    static Material MistMaterial()
    {
        string texPath = MatFolder + "/Mapa_Humo.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) == null)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            tex.SetPixels(px);
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            if (AssetImporter.GetAtPath(texPath) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
        }
        string path = MatFolder + "/Mapa_Humo.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        var smoke = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        mat.SetTexture("_BaseMap", smoke);
        mat.SetTexture("_MainTex", smoke);
        mat.SetColor("_BaseColor", Color.white);
        // Transparente con mezcla alfa, sin escribir profundidad.
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Bounds WorldBounds(params GameObject[] parts)
    {
        bool any = false;
        var b = new Bounds();
        foreach (var p in parts)
        {
            if (p == null) continue;
            if (!any) { b = WorldBounds(p); any = true; } else b.Encapsulate(WorldBounds(p));
        }
        return b;
    }

    static Bounds WorldBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static Renderer[] Renderers(params GameObject[] parts)
    {
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (var p in parts) if (p != null) list.AddRange(p.GetComponentsInChildren<Renderer>());
        return list.ToArray();
    }

    static Color Hex(string hex, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        c.a = alpha;
        return c;
    }
}
