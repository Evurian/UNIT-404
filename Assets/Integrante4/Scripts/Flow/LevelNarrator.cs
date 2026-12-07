using TMPro;
using System.Linq;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Per-level storytelling: Ada's lines, the end-of-level summary card and achievements.
// Score, fuel, collected glyphs and checkpoints come from GameEvents.
public class LevelNarrator : MonoBehaviour
{
    public int level = 1;
    public int glyphTotal = 8;
    public int glyphsCollected;
    public GameObject summaryCard;
    public TMP_Text summaryText;   // plain fallback when no sheet is wired
    public SummaryCardView summary; // T62 sheet inside summaryCard
    public AchievementToast toast;
    public string nextScene;
    public CultureTransition transition;

    int score = 100;
    float fuel;
    HudExtrasView hud;

    void OnEnable()
    {
        GameEvents.OnScoreChanged += SetScore;
        GameEvents.OnFuelChanged += SetFuel;
        GameEvents.OnGlyphsChanged += SetGlyphs;
        GameEvents.OnLevelCompleted += Complete;
    }

    void OnDisable()
    {
        GameEvents.OnScoreChanged -= SetScore;
        GameEvents.OnFuelChanged -= SetFuel;
        GameEvents.OnGlyphsChanged -= SetGlyphs;
        GameEvents.OnLevelCompleted -= Complete;
    }

    void Start()
    {
        hud = FindFirstObjectByType<HudExtrasView>();
        if (summaryCard != null) summaryCard.SetActive(false);
        Say(AdaDialogue.Start(level));
    }

    // Called by AdaCheckpointMessage when the player presses T at checkpoint N: the Ada panel shows the next stretch (ODD S68).
    public void OnCheckpointHint(int checkpoint) => Say(AdaDialogue.CheckpointHint(level, checkpoint));

    void SetScore(int value) => score = value;
    void SetFuel(float value) => fuel = value;
    void SetGlyphs(int collected, int total) => glyphsCollected = collected;

    // The arrival zone (T61) and Integrante 1's landing can both raise OnLevelCompleted: only the first counts.
    public bool Completed { get; private set; }

    void Complete()
    {
        if (Completed) return;
        Completed = true;
        Say(AdaDialogue.End(level));
        string[] earned = Achievements.Evaluate(level, score, glyphsCollected, glyphTotal, fuel).ToArray();
        if (summaryCard != null) summaryCard.SetActive(true);
        if (summary != null) summary.Show(level, score, glyphsCollected, glyphTotal, fuel, earned);
        if (summaryText != null) summaryText.text = LevelSummary.Format(score, glyphsCollected, glyphTotal, fuel, earned);
        if (toast != null && earned.Length > 0) toast.Show(earned[0]);
    }

    // Wired to the summary card's Continue button.
    public void Continue()
    {
        if (string.IsNullOrEmpty(nextScene)) return;
        if (transition != null) transition.Play(level, () => SceneLoader.Go(nextScene));
        else SceneLoader.Go(nextScene);
    }

    void Say(string line)
    {
        if (hud != null) hud.SetAdaMessage(line);
    }
}
