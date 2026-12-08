using UnityEngine;

// Cuenta rituales, guarda sellos y otorga logros al terminar el nivel (GDD 5.2 y 11.6).
// Vive en el jugador; lo agrega PlayerController.EnsureWeek13Components si falta en el prefab.
public class AchievementTracker : MonoBehaviour
{
    public int RitualsCompleted { get; private set; }
    public int LastSeals { get; private set; }

    PlayerProgress progress;
    PlayerHealth health;
    FuelSystem fuel;
    int level;

    void Start()
    {
        progress = GetComponent<PlayerProgress>();
        health = GetComponent<PlayerHealth>();
        fuel = GetComponent<FuelSystem>();
        level = LevelSettings.CurrentLevel;
    }

    void OnEnable()
    {
        GameEvents.OnRitualCompleted += HandleRitualCompleted;
        GameEvents.OnRitualInterrupted += HandleRitualInterrupted;
        GameEvents.OnBossDefeated += HandleBossDefeated;
        GameEvents.OnLevelCompleted += HandleLevelCompleted;
    }

    void OnDisable()
    {
        GameEvents.OnRitualCompleted -= HandleRitualCompleted;
        GameEvents.OnRitualInterrupted -= HandleRitualInterrupted;
        GameEvents.OnBossDefeated -= HandleBossDefeated;
        GameEvents.OnLevelCompleted -= HandleLevelCompleted;
    }

    void HandleRitualCompleted() => RitualsCompleted++;

    void HandleRitualInterrupted()
    {
        if (SaveSystem.AddRitualInterrupted() >= AchievementRules.RitualsForSwitch)
            Unlock(AchievementRules.Switch);
    }

    void HandleBossDefeated() => SaveSystem.MarkBossDefeated(level);

    void HandleLevelCompleted()
    {
        int glyphs = progress != null ? progress.GlyphsCollected : 0;
        int glyphTotal = progress != null ? progress.GlyphsTotal : AchievementRules.GlyphsPerLevel;
        int score = health != null ? health.score : 0;

        LastSeals = Seals.Evaluate(score, glyphs, glyphTotal, RitualsCompleted);
        SaveSystem.SaveSeals(level, LastSeals);

        var result = new AchievementRules.LevelResult
        {
            level = level,
            score = score,
            glyphs = glyphs,
            glyphTotal = glyphTotal,
            ritualsCompleted = RitualsCompleted,
            fuel = fuel != null ? fuel.fuel : 0f,
            bossesMask = SaveSystem.BossesMask,
            // SaveSystem.CompleteLevel puede no haber corrido todavia: se cuenta el mejor entre lo guardado y este nivel.
            totalGlyphsInGame = SaveSystem.TotalGlyphs() - SaveSystem.BestGlyphs(level) + Mathf.Max(SaveSystem.BestGlyphs(level), glyphs),
        };
        foreach (string name in AchievementRules.Evaluate(result)) Unlock(name);
    }

    static void Unlock(string name)
    {
        if (SaveSystem.UnlockAchievement(name)) GameEvents.RaiseAchievementUnlocked(name);
    }
}
