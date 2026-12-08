using System.Collections;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// End-of-level summary sheet (ODD S63, T62): parchment sheet with the culture accent, Metamorphous title,
// icon rows (score, 8 tablet marks, fuel bar), achievements as medallions and a pop-in entrance.
public class SummaryCardView : MonoBehaviour
{
    public TMP_Text title;
    public TMP_Text scoreText;
    public TMP_Text glyphText;
    public Image[] glyphMarks = new Image[0];
    public TMP_Text fuelText;
    public RectTransform fuelFill;
    public GameObject[] medals = new GameObject[0];
    public TMP_Text[] medalLabels = new TMP_Text[0];
    public CanvasGroup group;
    public Color litMark = new Color(0.85f, 0.55f, 0.2f);
    public Color dimMark = new Color(0.16f, 0.11f, 0.07f, 0.25f);
    public float entranceSeconds = 0.45f;
    public float medalSpacing = 208f;

    public void Show(int level, int scorePercent, int glyphs, int glyphTotal, float fuel, string[] achievements)
    {
        if (title != null) title.text = LevelSummary.Title(level);
        if (scoreText != null) scoreText.text = HudFormatter.FormatScore(scorePercent);
        if (glyphText != null) glyphText.text = glyphs + " / " + glyphTotal;
        for (int i = 0; i < glyphMarks.Length; i++)
            if (glyphMarks[i] != null) glyphMarks[i].color = i < glyphs ? litMark : dimMark;
        if (fuelText != null) fuelText.text = HudFormatter.FormatFuel(fuel);
        if (fuelFill != null) fuelFill.anchorMax = new Vector2(HudFormatter.FuelFraction(fuel), fuelFill.anchorMax.y);
        achievements = achievements ?? new string[0];
        for (int i = 0; i < medals.Length; i++)
        {
            bool earned = i < achievements.Length;
            if (medals[i] != null) medals[i].SetActive(earned);
            if (earned && i < medalLabels.Length && medalLabels[i] != null) medalLabels[i].text = achievements[i];
        }
        CenterMedals(System.Math.Min(achievements.Length, medals.Length));
        if (isActiveAndEnabled && Application.isPlaying) StartCoroutine(Entrance());
    }

    // The earned medallions sit centred on the sheet, whatever their number.
    void CenterMedals(int count)
    {
        for (int i = 0; i < count; i++)
            if (medals[i] != null && medals[i].transform is RectTransform rt)
                rt.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * medalSpacing, rt.anchoredPosition.y);
    }

    IEnumerator Entrance()
    {
        // Unscaled time: the card may open while the game is paused.
        for (float t = 0f; t < entranceSeconds; t += Time.unscaledDeltaTime)
        {
            transform.localScale = Vector3.one * UiAnimation.PopScale(t, entranceSeconds);
            if (group != null) group.alpha = UiAnimation.FadeAlpha(t, entranceSeconds * 0.6f);
            yield return null;
        }
        transform.localScale = Vector3.one;
        if (group != null) group.alpha = 1f;
    }
}
