using System.Collections.Generic;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Closing screen statistics (GDD 11.8): after Ada's "Gracias por recordar", a card with the totals of the game
// (score, seals, glyphs, guardians, achievements, rituals and play time) that count up one after another.
// StoryScene builds it on the Cierre scene.
public class ClosingStatsView : MonoBehaviour
{
    public const float RowDelay = 0.18f, CountSeconds = 1.4f;
    const float RowHeight = 58f;

    static readonly Color Parchment = new Color(0.86f, 0.77f, 0.58f);
    static readonly Color Amber = new Color32(0xFF, 0x9A, 0x2E, 0xFF);

    ClosingStats.Row[] rows;
    readonly List<TMP_Text> values = new List<TMP_Text>();
    float t;

    public ClosingStats Stats { get; private set; }
    public IReadOnlyList<TMP_Text> Values => values;
    public bool Done => t >= (rows.Length - 1) * RowDelay + CountSeconds;

    public static ClosingStats FromSave()
    {
        int achievements = 0;
        var have = SaveSystem.LoadAchievements();
        foreach (string a in AchievementRules.All) if (have.Contains(a)) achievements++;
        return new ClosingStats
        {
            score = SaveSystem.TotalScore(),
            seals = SaveSystem.TotalSeals(), sealsMax = SaveSystem.LevelCount * Seals.Count(Seals.All),
            glyphs = SaveSystem.TotalGlyphs(), glyphsMax = SaveSystem.LevelCount * SaveSystem.GlyphsPerLevel,
            guardians = SaveSystem.BossesDefeated(),
            achievements = achievements, achievementsMax = AchievementRules.All.Length,
            ritualsInterrupted = SaveSystem.RitualsInterrupted,
            playSeconds = SaveSystem.PlayTime + (ContadorTiempoJuego.Instancia != null ? ContadorTiempoJuego.Instancia.Pendiente : 0f),
        };
    }

    public static ClosingStatsView Create(Transform canvas, ClosingStats stats, TMP_FontAsset titleFont, TMP_FontAsset bodyFont)
    {
        var go = new GameObject("Estadisticas", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        rt.anchoredPosition = new Vector2(0f, -70f);
        var view = go.AddComponent<ClosingStatsView>();
        view.Build(stats, titleFont, bodyFont);
        return view;
    }

    void Build(ClosingStats stats, TMP_FontAsset titleFont, TMP_FontAsset bodyFont)
    {
        Stats = stats;
        rows = stats.Rows();
        float height = rows.Length * RowHeight + 110f;
        var card = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
        var cr = (RectTransform)card.transform;
        cr.SetParent(transform, false);
        cr.sizeDelta = new Vector2(980f, height);
        var img = card.GetComponent<Image>();
        img.color = new Color(0.03f, 0.02f, 0.015f, 0.9f);
        img.raycastTarget = false;
        Color edge = new Color(Amber.r, Amber.g, Amber.b, 0.7f);    // thin amber frame (an Outline would tint the fill)
        Edge(cr, "BordeSuperior", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 2f), edge);
        Edge(cr, "BordeInferior", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), edge);
        Edge(cr, "BordeIzquierdo", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), edge);
        Edge(cr, "BordeDerecho", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(2f, 0f), edge);

        float top = height / 2f - 50f;
        var head = Text("Titulo", "ESTADÍSTICAS DE LA PARTIDA", bodyFont, 26, new Vector2(0f, top), new Vector2(900f, 40f), Amber, TextAlignmentOptions.Center);
        head.characterSpacing = 10f;
        for (int i = 0; i < rows.Length; i++)
        {
            float y = top - 62f - i * RowHeight;
            Text("Etiqueta" + i, rows[i].label, bodyFont, 30, new Vector2(-190f, y), new Vector2(520f, 50f),
                new Color(Parchment.r, Parchment.g, Parchment.b, 0.85f), TextAlignmentOptions.Left);
            values.Add(Text("Valor" + i, ClosingStats.Value(rows[i], 0), titleFont, 40, new Vector2(250f, y), new Vector2(400f, 54f),
                Parchment, TextAlignmentOptions.Right));
        }
        Refresh();
    }

    void Update()
    {
        if (Done) return;
        t += Time.unscaledDeltaTime;
        Refresh();
    }

    // Jumps to the final values (a key press while counting).
    public void Finish()
    {
        t = (rows.Length - 1) * RowDelay + CountSeconds;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            int shown = ClosingStats.Counted(rows[i].value, t, i * RowDelay, CountSeconds);
            values[i].text = ClosingStats.Value(rows[i], shown);
            bool full = rows[i].max > 0 && shown >= rows[i].max;
            values[i].color = full ? Amber : Parchment;              // a completed total shines
        }
    }

    static void Edge(RectTransform card, string name, Vector2 min, Vector2 max, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(card, false);
        rt.anchorMin = min; rt.anchorMax = max;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    TMP_Text Text(string name, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
