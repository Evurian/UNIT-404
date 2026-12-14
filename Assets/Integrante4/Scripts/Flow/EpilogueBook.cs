using System;
using System.Collections;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Illustrated epilogue (GDD 11.8) on the Despedida scene: the Book of Humanity rebuilds itself (loose pages fly in),
// the seven restored cultures pass page by page (ink-and-wash illustration on the left, what each culture left us on
// the right) and the last spread stays blank while "El siguiente capítulo lo escribes tú" writes itself in gold ink.
// StoryScene plays it instead of the plain epilogue lines when the illustrations are in Resources/Epilogo.
public class EpilogueBook : MonoBehaviour
{
    public const float RebuildSeconds = 3.2f, PageSeconds = 3.6f, TurnSeconds = 0.9f, WriteSeconds = 2.6f, EndSeconds = 3.5f;
    const float PageW = 740f, PageH = 780f;

    static readonly Color InkColor = new Color(0.22f, 0.13f, 0.07f);
    static readonly Color GoldInk = new Color(0.72f, 0.48f, 0.12f);
    static Sprite parchment;

    TMP_FontAsset font;
    RectTransform book, left, right;
    CanvasGroup group;

    public float speed = 1f;                              // > 1 plays it faster (tests)
    float Dt => Time.unscaledDeltaTime * speed;

    public int Spread { get; private set; } = -1;        // 0 = rebuilding, 1-7 = cultures, 8 = the blank last page
    public bool Turning { get; private set; }
    public bool Finished { get; private set; }
    public TMP_Text LastLine { get; private set; }
    public RectTransform LeftPage => left;
    public RectTransform RightPage => right;

    public static bool Available => Resources.Load<Sprite>(EpiloguePages.Illustration(1)) != null;

    public static EpilogueBook Create(Transform canvas, TMP_FontAsset font)
    {
        var go = new GameObject("LibroDeLaHumanidad", typeof(RectTransform), typeof(CanvasGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        rt.anchoredPosition = new Vector2(0f, -10f);
        var b = go.AddComponent<EpilogueBook>();
        b.font = font;
        b.book = rt;
        b.group = go.GetComponent<CanvasGroup>();
        b.Build();
        return b;
    }

    void Build()
    {
        Box("Tapa", book, Vector2.zero, new Vector2(PageW * 2f + 70f, PageH + 44f), new Color(0.24f, 0.11f, 0.06f));
        Box("Canto", book, Vector2.zero, new Vector2(PageW * 2f + 46f, PageH + 22f), new Color(0.78f, 0.69f, 0.52f));
        left = Page("PaginaIzquierda", book, false);
        right = Page("PaginaDerecha", book, true);
        var spine = Box("Lomo", book, Vector2.zero, new Vector2(34f, PageH), new Color(0.25f, 0.15f, 0.08f, 0.35f));
        spine.SetAsLastSibling();
    }

    // Plays the whole epilogue; `skip` is checked every frame.
    public IEnumerator Play(Func<bool> skip)
    {
        Spread = 0;
        Fill(right, true, 0);
        PlaySound("libro_reconstruye");
        yield return Rebuild(skip);
        if (Finished) yield break;
        for (int n = 1; n <= EpiloguePages.Cultures + 1; n++)
        {
            yield return Wait(n == 1 ? 0.6f : PageSeconds, skip);
            if (Finished) yield break;
            yield return Turn(n, skip);
            if (Finished) yield break;
        }
        // the blank last page writes itself
        float t = 0f;
        int total = LastLine.text.Length;
        while (t < WriteSeconds)
        {
            if (skip()) { Finished = true; yield break; }
            t += Dt;
            LastLine.maxVisibleCharacters = Mathf.CeilToInt(total * Mathf.Clamp01(t / WriteSeconds));
            yield return null;
        }
        LastLine.maxVisibleCharacters = total;
        yield return Wait(EndSeconds, skip);
        Finished = true;
    }

    IEnumerator Wait(float seconds, Func<bool> skip)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (skip()) { Finished = true; yield break; }
            t += Dt;
            yield return null;
        }
    }

    // Loose pages fly in from outside and settle into the book while it fades in.
    IEnumerator Rebuild(Func<bool> skip)
    {
        var rnd = new System.Random(404);
        const int count = 18;
        var scraps = new RectTransform[count];
        var from = new Vector2[count];
        var to = new Vector2[count];
        var spin = new float[count];
        for (int i = 0; i < count; i++)
        {
            float a = (float)(rnd.NextDouble() * Math.PI * 2);
            from[i] = new Vector2(Mathf.Cos(a) * 1300f, Mathf.Sin(a) * 800f);
            to[i] = new Vector2((float)(rnd.NextDouble() - 0.5) * PageW * 1.8f, (float)(rnd.NextDouble() - 0.5) * PageH * 0.8f);
            spin[i] = (float)(rnd.NextDouble() - 0.5) * 720f;
            scraps[i] = Box("Hoja" + i, transform.parent, from[i], new Vector2(90f, 120f), Color.white);
            scraps[i].GetComponent<Image>().sprite = Parchment();
        }
        float t = 0f;
        while (t < RebuildSeconds)
        {
            if (skip()) { Finished = true; break; }
            t += Dt;
            group.alpha = Mathf.Clamp01(t / (RebuildSeconds * 0.6f));
            for (int i = 0; i < count; i++)
            {
                float p = Mathf.Clamp01((t - i * 0.06f) / (RebuildSeconds * 0.7f));
                float e = 1f - (1f - p) * (1f - p);
                scraps[i].anchoredPosition = Vector2.Lerp(from[i], to[i] + (Vector2)book.anchoredPosition, e);
                scraps[i].localRotation = Quaternion.Euler(0f, 0f, spin[i] * (1f - e));
                scraps[i].localScale = Vector3.one * Mathf.Lerp(1.3f, 0.6f, e);
                scraps[i].GetComponent<Image>().color = new Color(1f, 1f, 1f, p < 0.8f ? 1f : (1f - p) / 0.2f);
            }
            yield return null;
        }
        group.alpha = 1f;
        foreach (var s in scraps) Destroy(s.gameObject);
    }

    // Turns the right page over: the next right page is already underneath, the back of the sheet becomes the new left page.
    IEnumerator Turn(int next, Func<bool> skip)
    {
        Turning = true;
        PlaySound("libro_pagina");
        var sheet = Page("Hoja", book, true);
        Fill(sheet, true, next - 1);
        Fill(right, true, next);
        Image shadeImg = Shade(sheet);
        bool flipped = false;
        float t = 0f;
        while (t < TurnSeconds)
        {
            if (skip()) { Finished = true; break; }
            t += Dt;
            float p = Mathf.Clamp01(t / TurnSeconds);
            if (p >= 0.5f && !flipped)
            {
                flipped = true;
                SetSide(sheet, false);
                Fill(sheet, false, next);
                shadeImg = Shade(sheet);
            }
            float half = p < 0.5f ? p / 0.5f : (p - 0.5f) / 0.5f;
            sheet.localScale = new Vector3(p < 0.5f ? Mathf.Cos(half * Mathf.PI / 2f) : Mathf.Sin(half * Mathf.PI / 2f), 1f, 1f);
            shadeImg.color = new Color(0f, 0f, 0f, 0.35f * (1f - Mathf.Abs(p - 0.5f) * 2f));
            yield return null;
        }
        Fill(left, false, next);
        Destroy(sheet.gameObject);
        Spread = next;
        Turning = false;
    }

    // Page content. Left: illustration, name and era. Right: what the culture left us. 0 and 8 are the blank pages.
    void Fill(RectTransform page, bool isRight, int n)
    {
        Clear(page);
        if (n >= 1 && n <= EpiloguePages.Cultures)
        {
            if (!isRight)
            {
                var art = Box("Ilustracion", page, new Vector2(0f, 70f), new Vector2(640f, 480f), Color.white);
                art.GetComponent<Image>().sprite = Resources.Load<Sprite>(EpiloguePages.Illustration(n));
                Text(page, "Guardian", "Guardián vencido: " + EpiloguePages.Guardian(n), 34, new Vector2(0f, -232f), new Vector2(640f, 50f), InkColor);
                Text(page, "Epoca", LoadingTimeline.Era(n), 26, new Vector2(0f, -280f), new Vector2(640f, 40f), Fade(InkColor, 0.7f));
            }
            else
            {
                var head = Text(page, "Encabezado", "ESCRITO RECUPERADO", 22, new Vector2(0f, 270f), new Vector2(600f, 36f), Fade(InkColor, 0.6f));
                head.characterSpacing = 12f;
                Text(page, "Cultura", LoadingTimeline.LongName(n), 58, new Vector2(0f, 190f), new Vector2(640f, 80f), InkColor);
                Box("Regla", page, new Vector2(0f, 130f), new Vector2(380f, 3f), Fade(GoldInk, 0.8f));
                var body = Text(page, "Legado", EpiloguePages.Legacy(n), 38, new Vector2(0f, -40f), new Vector2(600f, 300f), InkColor);
                body.lineSpacing = 8f;
                Text(page, "Folio", EpiloguePages.Numeral(n), 26, new Vector2(300f, -350f), new Vector2(80f, 40f), Fade(InkColor, 0.6f));
            }
        }
        else if (isRight && n == 0)
            Text(page, "Reconstruye", EpiloguePages.Rebuild, 42, Vector2.zero, new Vector2(600f, 200f), InkColor);
        else if (isRight && n == EpiloguePages.Cultures + 1)
        {
            LastLine = Text(page, "UltimaPagina", EpiloguePages.LastPage, 52, Vector2.zero, new Vector2(600f, 240f), GoldInk);
            LastLine.maxVisibleCharacters = 0;
        }
    }

    static void Clear(RectTransform page)
    {
        for (int i = page.childCount - 1; i >= 0; i--)
        {
            Transform c = page.GetChild(i);
            c.gameObject.SetActive(false);
            c.SetParent(null, false);
            Destroy(c.gameObject);
        }
    }

    // Darkening over the turning sheet, on top of its content.
    static Image Shade(RectTransform sheet)
    {
        var shade = Box("Sombra", sheet, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;
        return shade.GetComponent<Image>();
    }

    RectTransform Page(string name, RectTransform parent, bool isRight)
    {
        var p = Box(name, parent, Vector2.zero, new Vector2(PageW, PageH), Color.white);
        p.GetComponent<Image>().sprite = Parchment();
        SetSide(p, isRight);
        return p;
    }

    static void SetSide(RectTransform p, bool isRight)
    {
        p.pivot = new Vector2(isRight ? 0f : 1f, 0.5f);
        p.anchoredPosition = new Vector2(isRight ? 2f : -2f, 0f);
    }

    TMP_Text Text(RectTransform parent, string name, string text, float size, Vector2 pos, Vector2 box, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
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

    static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, a);

    static void PlaySound(string clip)
    {
        AudioClip c = SonidosI2.Clip(clip);
        if (c != null) SonidosI2.Reproducir(c, Vector3.zero, 1f, 0.06f);
    }

    // Warm parchment with soft blotches and darker edges, made once.
    static Sprite Parchment()
    {
        if (parchment != null) return parchment;
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Pergamino", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float blot = Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.6f + Mathf.PerlinNoise(x * 0.11f + 7f, y * 0.11f) * 0.4f;
                float ex = Mathf.Min(x, n - 1 - x) / (float)n, ey = Mathf.Min(y, n - 1 - y) / (float)n;
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(ex, ey) / 0.12f));
                float v = (0.9f + 0.1f * blot) * Mathf.Lerp(0.8f, 1f, edge);
                px[y * n + x] = new Color(0.95f * v, 0.88f * v, 0.72f * v, 1f);
            }
        tex.SetPixels(px);
        tex.Apply();
        parchment = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        parchment.name = "Pergamino";
        return parchment;
    }
}
