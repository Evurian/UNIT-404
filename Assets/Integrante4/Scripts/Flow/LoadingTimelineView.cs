using System.Collections.Generic;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Loading screen timeline (GDD 11.3): replaces the plain bar with a line of eight points (one per culture, with its
// era), UNIT-404 walking from the previous point to the one being loaded as the scene loads, the culture and era
// under the title, and a game tip or cultural fact that changes on every load. LoadingScreen builds it at Start.
public class LoadingTimelineView : MonoBehaviour
{
    public const float Width = 1400f;
    const float LineY = -385f;

    static readonly Color Parchment = new Color(0.86f, 0.77f, 0.58f);
    static readonly Color Ink = new Color(0.16f, 0.11f, 0.07f, 0.85f);
    static int turn = System.Environment.TickCount & 0xFFFF;
    static Sprite dot;

    RectTransform line, fill, robot, pulse;
    readonly List<Image> points = new List<Image>();
    int from, to;
    float progress;

    public int From => from;
    public int To => to;
    public float Progress => progress;
    public RectTransform Robot => robot;
    public IReadOnlyList<Image> PointImages => points;
    public TMP_Text Subtitle { get; private set; }
    public TMP_Text Tip { get; private set; }

    // x of a point (0 = start, 1-8 = cultures) in the canvas.
    public static float CanvasX(float normalized) => -Width / 2f + normalized * Width;

    public static LoadingTimelineView Create(Transform canvas, string target, int lastCompleted,
        TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Color accent)
    {
        var view = new GameObject("LineaDeTiempo", typeof(RectTransform)).AddComponent<LoadingTimelineView>();
        var rt = (RectTransform)view.transform;
        rt.SetParent(canvas, false);
        rt.anchorMin = Vector2.zero;                              // full canvas; children stay centred on it
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        view.Build(target, lastCompleted, titleFont, bodyFont, accent);
        return view;
    }

    void Build(string target, int lastCompleted, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Color accent)
    {
        from = LoadingTimeline.Origin(target, lastCompleted);
        to = LoadingTimeline.Destination(target, lastCompleted);
        int level = ScreenArt.CultureOf(target);

        // Dark band from the bottom edge so the line and the tip read over any background.
        var band = Box("Sombra", transform, Vector2.zero, new Vector2(0f, 520f), Color.black);
        band.anchorMin = Vector2.zero; band.anchorMax = new Vector2(1f, 0f); band.pivot = new Vector2(0.5f, 0f);
        band.GetComponent<Image>().sprite = Ramp();

        Subtitle = Text("Epoca", LoadingTimeline.Subtitle(target), bodyFont, 34, new Vector2(0f, -292f), new Vector2(1400f, 48f), accent);

        line = Box("Linea", transform, new Vector2(0f, LineY), new Vector2(Width, 6f), new Color(Parchment.r, Parchment.g, Parchment.b, 0.3f));
        fill = Box("Avance", line, Vector2.zero, new Vector2(0f, 6f), accent);
        fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, 0.5f);

        Box("Partida", transform, new Vector2(CanvasX(0f), LineY), new Vector2(4f, 22f), new Color(Parchment.r, Parchment.g, Parchment.b, 0.6f));
        for (int i = 1; i <= LoadingTimeline.Points; i++)
        {
            float x = CanvasX(LoadingTimeline.PointX(i));
            bool reached = i <= lastCompleted, here = i == to;
            Color c = reached || here ? Hex(CulturePalette.AccentHex(i)) : new Color(Parchment.r, Parchment.g, Parchment.b, 0.35f);
            if (here)
            {
                pulse = Box("Pulso" + i, transform, new Vector2(x, LineY), new Vector2(40f, 40f), new Color(c.r, c.g, c.b, 0.35f));
                pulse.GetComponent<Image>().sprite = Dot();
            }
            var p = Box("Punto" + i, transform, new Vector2(x, LineY), new Vector2(here ? 26f : 18f, here ? 26f : 18f), c);
            var img = p.GetComponent<Image>();
            img.sprite = Dot();
            points.Add(img);
            Color label = here ? Parchment : new Color(Parchment.r, Parchment.g, Parchment.b, reached ? 0.85f : 0.5f);
            Fit(Text("Cultura" + i, CulturePalette.CultureName(i), bodyFont, here ? 21 : 18, new Vector2(x, LineY - 36f), new Vector2(168f, 28f), label));
            Fit(Text("Era" + i, LoadingTimeline.ShortEra(i), bodyFont, 15, new Vector2(x, LineY - 60f), new Vector2(168f, 24f),
                new Color(label.r, label.g, label.b, label.a * 0.75f)));
        }

        robot = BuildRobot(accent);
        Tip = Text("Consejo", LoadingTimeline.Tip(level, turn++), bodyFont, 24, new Vector2(0f, -503f), new Vector2(1500f, 66f),
            new Color(Parchment.r, Parchment.g, Parchment.b, 0.9f));
        Tip.fontStyle = FontStyles.Italic;
        SetProgress(0f);
    }

    public void SetProgress(float p)
    {
        progress = Mathf.Clamp01(p);
        float x = LoadingTimeline.RobotX(from, to, progress);
        fill.sizeDelta = new Vector2(x * Width, 6f);
        robot.anchoredPosition = new Vector2(CanvasX(x), LineY + 50f + Mathf.Sin(Time.unscaledTime * 5f) * 3f);
    }

    void Update()
    {
        SetProgress(progress);                                   // keeps the robot hovering
        if (pulse != null) pulse.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f));
    }

    // A small UNIT-404: head with a glowing visor, antenna and a thruster flame.
    RectTransform BuildRobot(Color accent)
    {
        var r = Box("UNIT-404", transform, Vector2.zero, new Vector2(40f, 50f), Color.clear);
        Box("Llama", r, new Vector2(0f, -24f), new Vector2(10f, 12f), new Color(1f, 0.6f, 0.18f, 0.9f)).GetComponent<Image>().sprite = Dot();
        Box("Cuerpo", r, new Vector2(0f, -10f), new Vector2(30f, 20f), new Color(0.42f, 0.33f, 0.24f));
        Box("Cabeza", r, new Vector2(0f, 10f), new Vector2(26f, 20f), new Color(0.55f, 0.45f, 0.33f));
        Box("Visor", r, new Vector2(0f, 11f), new Vector2(18f, 6f), accent);
        Box("Antena", r, new Vector2(0f, 24f), new Vector2(3f, 9f), new Color(0.42f, 0.33f, 0.24f));
        Box("Luz", r, new Vector2(0f, 29f), new Vector2(7f, 7f), accent).GetComponent<Image>().sprite = Dot();
        foreach (Image i in r.GetComponentsInChildren<Image>()) i.raycastTarget = false;
        r.localScale = Vector3.one * 1.5f;
        var shadow = r.gameObject.AddComponent<Shadow>();
        shadow.effectColor = Ink;
        return r;
    }

    static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    TMP_Text Text(string name, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 box, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    // One line, shrinking a little if a name does not fit under its point.
    static void Fit(TMP_Text t)
    {
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = 11f;
    }

    // Vertical fade: 0.8 black at the bottom to clear at the top.
    static Sprite Ramp()
    {
        var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "SombraCarga", wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) tex.SetPixel(0, y, new Color(1f, 1f, 1f, 0.8f * Mathf.SmoothStep(1f, 0f, y / 63f)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
    }

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;

    // Soft round dot, made once.
    static Sprite Dot()
    {
        if (dot != null) return dot;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "PuntoLineaTiempo", wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(n / 2f - 1f - d) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        dot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        dot.name = "PuntoLineaTiempo";
        return dot;
    }
}
