using System.Collections;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Selector de niveles (escena Mapa). Dibuja lo que dicen SaveSystem y LevelMapCursor:
// A/D o flechas mueven el robot por el camino, Enter entra al nivel, Esc vuelve al inicio.
// La escena la arma UNIT-404 > Construir escena Mapa (Assets/Integrante1/Editor/ConstruirMapa.cs).
public class MapaNiveles : MonoBehaviour
{
    [System.Serializable]
    public class Isla
    {
        public Transform root;
        public Transform stop;          // donde se para el robot
        public Renderer[] renderers;    // piezas recicladas: se apagan si el nivel esta bloqueado
        public Renderer node;           // disco del nodo, con el color de la cultura
        public GameObject lockIcon;
        public TextMeshPro label;
    }

    [Header("Escena")]
    public Isla[] islands = new Isla[8];
    public LineRenderer[] segments = new LineRenderer[7];   // segments[i] une la isla i con la i+1
    public Transform robot;
    public Camera cam;
    [Tooltip("Inclinacion de la camara frontal, en grados.")]
    public float pitch = 12f;
    [Tooltip("Foco que sigue a la isla elegida.")]
    public Light focus;
    [Tooltip("Cuantas islas caben a lo ancho; la camara sigue al robot.")]
    public float visibleIslands = 3.4f;
    public float cameraSmooth = 5f;
    public float robotSpeed = 9f;
    [Tooltip("Cuanto sube la isla elegida.")]
    public float selectedLift = 0.35f;
    public Material lockedMaterial;
    public Material nodeMaterial;
    public Material litPathMaterial;
    public Material dimPathMaterial;

    [Header("Panel del nivel")]
    public Image panelBorder;
    public RawImage cultureImage;                                  // ilustracion de la cultura, a la izquierda del panel
    public Texture2D[] cultureArt = new Texture2D[8];              // una por nivel
    public TMP_Text levelLabel;
    public TMP_Text stateTag;
    public Image stateTagBack;
    public TMP_Text cultureName;
    public TMP_Text subtitle;
    public TMP_Text glyphCount;
    public Image[] glyphSlots = new Image[8];
    public TMP_Text glyphHint;
    public TMP_Text sealsText;
    public TMP_Text scoreText;
    public Button enterButton;
    public Image enterButtonBack;
    public TMP_Text enterButtonText;

    [Header("Cabecera y avisos")]
    public TMP_Text totalGlyphs;
    public TMP_Text totalSeals;
    public TMP_Text totalBosses;
    public TMP_Text message;

    static readonly Color Gold = new Color32(0xFF, 0xC2, 0x33, 0xFF);
    static readonly Color EmptySlot = new Color32(0x7A, 0x6E, 0x5C, 0xFF);
    static readonly Color Muted = new Color32(0x8A, 0x7D, 0x6C, 0xFF);
    static readonly Color TextColor = new Color32(0xF4, 0xEC, 0xDD, 0xFF);
    static readonly Color Ink = new Color32(0x12, 0x0E, 0x0A, 0xFF);

    LevelRecord[] records;
    LevelMapCursor cursor;
    Vector3[] pathPoints;
    bool busy;              // durante la animacion de desbloqueo o al cargar un nivel
    float messageUntil;
    MaterialPropertyBlock block;
    Vector3[] islandHome;   // posicion original de cada isla (la elegida sube un poco)
    Bounds framed;          // lo que la camara tiene que mostrar entero
    Vector2Int framedScreen;
    float camDistance, camShift, camX;

    public int Selected => cursor != null ? cursor.Selected : 0;

    // Islas bloqueadas que la camara se adelanta a mirar; el robot se queda en el ultimo nivel abierto.
    int peek;
    public int Watching => Selected + peek;

    void Start()
    {
        block = new MaterialPropertyBlock();
        records = SaveSystem.GetAllRecords();
        cursor = new LevelMapCursor(records);
        if (cam == null) cam = Camera.main;
        islandHome = new Vector3[islands.Length];
        for (int i = 0; i < islands.Length; i++)
            if (islands[i] != null && islands[i].root != null) islandHome[i] = islands[i].root.position;
        framed = FramedBounds();

        int seen = SaveSystem.MapSeenLevel, last = SaveSystem.LastCompletedLevel;
        bool animate = last > seen && last < records.Length && last >= 1;

        ApplyIslands(animate ? last + 1 : 0);
        ApplyPath(animate ? last : -1);
        ApplyTotals();
        PlaceRobot(true);
        ApplyPanel();
        if (message != null) message.text = "";
        FitCamera();
        camX = robot != null ? robot.position.x : framed.center.x;
        PlaceCamera();
        MoveFocus(true);

        if (animate) StartCoroutine(Unlock(last));
        else SaveSystem.MapSeenLevel = last;
    }

    void Update()
    {
        if (cursor == null) return;
        if (!busy)
        {
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Move(+1);
            else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Move(-1);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) EnterSelected();
            else if (Input.GetKeyDown(KeyCode.Escape)) SceneLoader.Go(SceneLoader.StartScene);
        }

        if (framedScreen.x != Screen.width || framedScreen.y != Screen.height) FitCamera();
        LiftSelected();
        PlaceRobot(false);
        FollowRobot();
        MoveFocus(false);
        PulseAvailableNode();
        if (message != null && message.text.Length > 0 && Time.time > messageUntil) message.text = "";
    }

    public void Move(int dir)
    {
        if (cursor == null || busy) return;
        if (dir < 0 && peek > 0) { peek--; return; }      // primero vuelve la camara
        if (dir > 0 && peek > 0) { peek = Mathf.Min(peek + 1, records.Length - cursor.Selected); return; }
        bool moved = dir > 0 ? cursor.MoveNext() : cursor.MovePrevious();
        if (moved) { ApplyPanel(); return; }
        if (cursor.BlockedLevel > 0)
        {
            peek = 1;                                     // adelante solo hay bloqueados: se pueden mirar
            ShowMessage("Completa " + CulturePalette.CultureName(cursor.BlockedLevel - 1) + " primero");
        }
    }

    // Boton del panel y tecla Enter.
    public void EnterSelected()
    {
        if (busy || cursor == null || !cursor.CanEnter) return;
        int level = cursor.Selected;
        busy = true;
        // Primera vez: transicion de cultura y nivel, y al terminar sigue la historia.
        // Rejugar: directo al nivel, y al terminar vuelve al Mapa (PuenteMapa).
        bool replay = cursor.IsReplay;
        PuenteMapa.EnterFromMap(level, replay);
        string scene = replay ? SceneFlow.ContinueScene(level) : CinematicScript.SceneName(level);
        SceneLoader.Go(scene);
    }

    // ---------- Visual ----------

    void ApplyIslands(int hiddenUntilAnimated)
    {
        for (int i = 0; i < islands.Length && i < records.Length; i++)
        {
            var isla = islands[i];
            if (isla == null || isla.root == null) continue;
            var r = records[i];
            bool unlocked = r.unlocked && (i + 1) != hiddenUntilAnimated;
            // El nivel que se va a desbloquear con animacion conserva sus materiales: solo muestra el candado.
            if (!r.unlocked && lockedMaterial != null && isla.renderers != null)
                foreach (var rend in isla.renderers)
                {
                    if (rend == null) continue;
                    var mats = new Material[rend.sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = lockedMaterial;
                    rend.sharedMaterials = mats;
                }
            if (isla.lockIcon != null) isla.lockIcon.SetActive(!unlocked);
            SetNodeColor(isla, unlocked ? Accent(i + 1) : new Color32(0x3A, 0x30, 0x27, 0xFF), unlocked ? 0.5f : 0f);
            if (isla.label != null)
            {
                isla.label.text = LabelText(i + 1, CulturePalette.CultureName(i + 1), r.glyphs, r.glyphTotal, unlocked);
                isla.label.color = unlocked ? TextColor : Muted;
            }
        }
    }

    void SetNodeColor(Isla isla, Color c, float emission)
    {
        if (isla.node == null) return;
        isla.node.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        block.SetColor("_EmissionColor", c * emission);
        isla.node.SetPropertyBlock(block);
    }

    void ApplyPath(int animateSegment)
    {
        int last = SaveSystem.LastCompletedLevel;
        pathPoints = new Vector3[segments.Length];
        for (int i = 0; i < segments.Length; i++)
        {
            var seg = segments[i];
            if (seg == null) continue;
            // El tramo i (isla i+1 -> i+2) se enciende al completar el nivel i+1.
            bool lit = (i + 1) <= last && i != animateSegment - 1;
            seg.sharedMaterial = lit ? litPathMaterial : dimPathMaterial;
            seg.widthMultiplier = lit ? 0.35f : 0.18f;
        }
    }

    void ApplyTotals()
    {
        if (totalGlyphs != null) totalGlyphs.text = LevelMapRules.TotalGlyphs(records) + " / " + LevelMapRules.GlyphCapacity(records);
        if (totalSeals != null) totalSeals.text = LevelMapRules.TotalSeals(records) + " / " + records.Length * 3;
        if (totalBosses != null) totalBosses.text = LevelMapRules.BossesDefeated(records) + " / " + records.Length;
    }

    void ApplyPanel()
    {
        var r = cursor.Current;
        int n = r.level;
        Color accent = Accent(n);
        LevelNodeState state = cursor.CurrentState;

        if (panelBorder != null) panelBorder.color = accent;
        ApplyCultureArt(n, state);
        if (levelLabel != null) levelLabel.text = "NIVEL " + n + (LevelUses3D(n) ? " · 3D" : " · 2.5D");
        if (cultureName != null) cultureName.text = CulturePalette.CultureName(n);
        if (stateTag != null) stateTag.text = StateLabel(state);
        if (stateTagBack != null) stateTagBack.color = state == LevelNodeState.Completo ? Gold : accent;
        if (subtitle != null)
            subtitle.text = r.completed
                ? (r.bossDefeated ? "Guardián vencido · récord guardado" : "Récord guardado")
                : "Aún no completado";

        if (glyphCount != null) glyphCount.text = r.glyphs + " / " + r.glyphTotal;
        for (int i = 0; i < glyphSlots.Length; i++)
            if (glyphSlots[i] != null) glyphSlots[i].color = i < r.glyphs ? Gold : EmptySlot;
        if (glyphHint != null)
            glyphHint.text = !r.completed ? "Reúne los 8 glifos del nivel"
                : r.GlyphsMissing == 0 ? "Todos los glifos reunidos"
                : "Faltan " + r.GlyphsMissing + (r.GlyphsMissing == 1 ? " glifo" : " glifos") + " para el sello Coleccionista";

        if (sealsText != null) sealsText.text = Seals.Count(r.seals) + " / 3";
        if (scoreText != null) scoreText.text = r.completed ? r.score.ToString() : "—";
        if (enterButtonText != null) enterButtonText.text = (cursor.IsReplay ? "Rejugar nivel" : "Jugar nivel") + "  ·  Enter";
        if (enterButtonBack != null) enterButtonBack.color = accent;
        if (enterButtonText != null) enterButtonText.color = Ink;
    }

    // Ilustracion de la cultura recortada (centrada) a la proporcion de su recuadro; apagada si el nivel esta bloqueado.
    void ApplyCultureArt(int level, LevelNodeState state)
    {
        if (cultureImage == null) return;
        var tex = cultureArt != null && level - 1 < cultureArt.Length ? cultureArt[level - 1] : null;
        cultureImage.texture = tex;
        cultureImage.enabled = tex != null;
        if (tex == null) return;
        Rect box = cultureImage.rectTransform.rect;
        float boxAspect = box.height > 1f ? box.width / box.height : 2.5f;
        float texAspect = (float)tex.width / Mathf.Max(1, tex.height);
        float w = Mathf.Min(1f, boxAspect / texAspect), h = Mathf.Min(1f, texAspect / boxAspect);
        cultureImage.uvRect = new Rect((1f - w) * 0.5f, (1f - h) * 0.5f, w, h);
        cultureImage.color = state == LevelNodeState.Bloqueado ? new Color(0.3f, 0.3f, 0.3f, 1f) : Color.white;
    }

    void PlaceRobot(bool snap)
    {
        if (robot == null || cursor == null) return;
        var stop = islands[cursor.Selected - 1]?.stop;
        if (stop == null) return;
        Vector3 goal = stop.position;
        robot.position = snap ? goal : Vector3.MoveTowards(robot.position, goal, robotSpeed * Time.deltaTime);
        Vector3 flat = goal - robot.position; flat.y = 0f;
        // Camina mirando hacia donde va; parado, mira a la camara.
        Vector3 look = flat.sqrMagnitude > 0.01f ? flat : (cam != null ? Vector3.ProjectOnPlane(cam.transform.position - robot.position, Vector3.up) : Vector3.back);
        if (look.sqrMagnitude < 0.0001f) return;
        Quaternion want = Quaternion.LookRotation(look);
        robot.rotation = snap ? want : Quaternion.Slerp(robot.rotation, want, 1f - Mathf.Exp(-10f * Time.deltaTime));
    }

    // ---------- Camara frontal fija ----------

    // La camara y el robot se mueven juntos: el robot (y la isla a la que va) queda en el centro.
    void FollowRobot()
    {
        if (robot == null) return;
        float goal = robot.position.x;
        if (peek > 0 && Watching <= islandHome.Length) goal = islandHome[Watching - 1].x;
        camX = Mathf.Lerp(camX, goal, 1f - Mathf.Exp(-cameraSmooth * Time.deltaTime));
        PlaceCamera();
    }

    void PlaceCamera()
    {
        if (cam == null) return;
        Quaternion rot = Quaternion.Euler(pitch, 0f, 0f);
        Vector3 aim = new Vector3(camX, framed.center.y, framed.center.z) - (rot * Vector3.up) * camShift;
        cam.transform.rotation = rot;
        cam.transform.position = aim - (rot * Vector3.forward) * camDistance;
    }

    float IslandSpacing()
    {
        if (islandHome == null || islandHome.Length < 2) return 6.6f;
        return Mathf.Max(1f, Mathf.Abs(islandHome[1].x - islandHome[0].x));
    }

    // Todas las islas con sus nombres, con un margen.
    Bounds FramedBounds()
    {
        bool any = false;
        var b = new Bounds();
        foreach (var isla in islands)
        {
            if (isla == null) continue;
            if (isla.renderers != null)
                foreach (var r in isla.renderers)
                    if (r != null) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (isla.label != null)
            {
                Vector3 top = isla.label.transform.position + isla.label.transform.up * 1.4f;
                if (!any) { b = new Bounds(top, Vector3.zero); any = true; } else b.Encapsulate(top);
            }
        }
        b.Expand(new Vector3(1.6f, 0.8f, 0f));
        return b;
    }

    // Coloca la camara para que todo quepa en la franja libre entre la cabecera y el panel de abajo.
    void FitCamera()
    {
        if (cam == null) return;
        framedScreen = new Vector2Int(Screen.width, Screen.height);
        Canvas.ForceUpdateCanvases();
        float top = ScreenEdge(totalGlyphs != null ? totalGlyphs.transform.parent as RectTransform : null, false, 0.86f);
        float bottom = ScreenEdge(panelBorder != null ? panelBorder.rectTransform : null, true, 0.28f);
        if (top - bottom < 0.25f) { top = 0.86f; bottom = 0.28f; }

        float vt = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float ht = vt * cam.aspect;
        float band = top - bottom;
        // A lo ancho entran unas pocas islas (la camara sigue al robot); a lo alto, la isla mas alta con su nombre.
        float halfWidth = visibleIslands * 0.5f * IslandSpacing();
        float d = Mathf.Max(halfWidth / ht, framed.extents.y / (vt * band)) + framed.extents.z;
        // La franja libre no esta centrada: se apunta un poco por debajo para que las islas suban a su centro.
        camDistance = d;
        camShift = (top + bottom - 1f) * d * vt;
        PlaceCamera();

        // Neblina: lo que esta detras de las islas se pierde en el color del fondo.
        RenderSettings.fogStartDistance = d + 1f;
        RenderSettings.fogEndDistance = d + 20f;
    }

    // Borde de un panel de la interfaz en fraccion de pantalla (0 abajo, 1 arriba).
    static float ScreenEdge(RectTransform rt, bool topEdge, float fallback)
    {
        if (rt == null || Screen.height <= 0) return fallback;
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);   // Canvas en Screen Space Overlay: esquinas en pixeles
        float y = topEdge ? corners[1].y : corners[0].y;
        return Mathf.Clamp01(y / Screen.height);
    }

    void LiftSelected()
    {
        if (islandHome == null || cursor == null) return;
        float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
        for (int i = 0; i < islands.Length; i++)
        {
            var root = islands[i]?.root;
            if (root == null) continue;
            Vector3 goal = islandHome[i] + Vector3.up * (i == cursor.Selected - 1 ? selectedLift : 0f);
            root.position = Vector3.Lerp(root.position, goal, k);
        }
    }

    void MoveFocus(bool snap)
    {
        if (focus == null || cursor == null) return;
        var stop = islands[cursor.Selected - 1]?.stop;
        if (stop == null) return;
        Vector3 goal = stop.position + new Vector3(0f, 8f, -5f);
        focus.transform.position = snap ? goal : Vector3.Lerp(focus.transform.position, goal, 1f - Mathf.Exp(-8f * Time.deltaTime));
        focus.transform.LookAt(stop.position + Vector3.up * 1.2f);
        focus.color = Color.Lerp(new Color(1f, 0.92f, 0.8f), Accent(cursor.Selected), 0.25f);
    }

    void PulseAvailableNode()
    {
        int next = SaveSystem.LastCompletedLevel + 1;
        if (busy || next < 1 || next > islands.Length || islands[next - 1] == null) return;
        float k = 0.6f + 0.45f * Mathf.Sin(Time.time * 4f);   // poco brillo: que no se vuelva blanco
        SetNodeColor(islands[next - 1], Accent(next), k);
    }

    // Desbloqueo (boceto 5): el tramo hacia el nivel nuevo se enciende y el nodo pierde el candado.
    IEnumerator Unlock(int completed)
    {
        busy = true;
        yield return new WaitForSeconds(0.6f);
        var seg = segments[completed - 1];
        if (seg != null && seg.positionCount >= 2)
        {
            Vector3 a = seg.GetPosition(0), b = seg.GetPosition(seg.positionCount - 1);
            seg.sharedMaterial = litPathMaterial;
            seg.widthMultiplier = 0.35f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                seg.SetPosition(seg.positionCount - 1, Vector3.Lerp(a, b, t));
                if (Input.anyKeyDown) break;   // se puede saltar
                yield return null;
            }
            seg.SetPosition(seg.positionCount - 1, b);
        }
        var isla = islands[completed];
        if (isla != null)
        {
            if (isla.lockIcon != null) isla.lockIcon.SetActive(false);
            if (isla.label != null) { isla.label.text = LabelText(completed + 1, CulturePalette.CultureName(completed + 1), 0, SaveSystem.GlyphsPerLevel, true); isla.label.color = TextColor; }
            if (isla.root != null)
            {
                Vector3 s = isla.root.localScale;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
                {
                    isla.root.localScale = s * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
                    yield return null;
                }
                isla.root.localScale = s;
            }
        }
        ShowMessage("¡" + CulturePalette.CultureName(completed + 1) + " desbloqueado!");
        SaveSystem.MapSeenLevel = completed;
        busy = false;
    }

    void ShowMessage(string text)
    {
        if (message == null) return;
        message.text = text;
        messageUntil = Time.time + 2.2f;
    }

    // ---------- Datos ----------

    static string StateLabel(LevelNodeState s)
    {
        switch (s)
        {
            case LevelNodeState.Completo: return "Completo 8/8";
            case LevelNodeState.Completado: return "Completado";
            case LevelNodeState.Disponible: return "Nuevo";
            default: return "Bloqueado";
        }
    }

    // Texto sobre cada isla: "NIVEL n · g/8" pequeno y el nombre de la cultura debajo.
    public static string LabelText(int level, string culture, int glyphs, int glyphTotal, bool unlocked)
    {
        string head = "<size=55%>NIVEL " + level + (unlocked ? "  <color=#FFC233>" + glyphs + "/" + glyphTotal + "</color>" : "  BLOQUEADO") + "</size>";
        return head + "\n" + culture.ToUpperInvariant();
    }

    // Modo de cada nivel segun su LevelSettings: 1 y 2 son 2.5D, del 3 al 8 son 3D.
    static bool LevelUses3D(int level) => level >= 3;

    public static Color Accent(int level)
    {
        ColorUtility.TryParseHtmlString(CulturePalette.AccentHex(level), out Color c);
        return c;
    }
}
