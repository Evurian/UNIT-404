using UnityEngine;

// Progreso dentro del nivel: glifos, chip del guardian y guardado al aterrizar en el portal de llegada.
public class PlayerProgress : MonoBehaviour
{
    public int GlyphsCollected { get; private set; }
    public int GlyphsTotal { get; private set; }
    public bool BossDefeated { get; private set; }

    ChipLoadout loadout;
    FuelSystem fuel;
    PlayerHealth health;
    SfxPlayer sfx;
    int level;

    void Start()
    {
        loadout = GetComponent<ChipLoadout>();
        fuel = GetComponent<FuelSystem>();
        health = GetComponent<PlayerHealth>();
        sfx = GetComponent<SfxPlayer>();
        level = LevelSettings.CurrentLevel;

        GlyphsTotal = GameObject.FindGameObjectsWithTag(Tags.Glifo).Length;
        if (GlyphsTotal == 0) GlyphsTotal = 8;
        GameEvents.RaiseGlyphsChanged(GlyphsCollected, GlyphsTotal);
    }

    void OnEnable()
    {
        GameEvents.OnBossDefeated += HandleBossDefeated;
        GameEvents.OnLevelCompleted += HandleLevelCompleted;
    }

    void OnDisable()
    {
        GameEvents.OnBossDefeated -= HandleBossDefeated;
        GameEvents.OnLevelCompleted -= HandleLevelCompleted;
    }

    public void CollectGlyph(GameObject glyph)
    {
        GlyphsCollected++;
        Destroy(glyph);
        if (sfx != null) sfx.Play(sfx.glifo);
        GameEvents.RaiseGlyphsChanged(GlyphsCollected, GlyphsTotal);
    }

    void HandleBossDefeated()
    {
        if (BossDefeated) return;
        BossDefeated = true;
        if (loadout != null) loadout.Grant(ChipCatalog.BossReward(level));
    }

    void HandleLevelCompleted()
    {
        if (loadout != null) loadout.Save();
        SaveSystem.CompleteLevel(level, fuel != null ? fuel.fuel : 0f, GlyphsCollected, health != null ? health.score : 0);
    }
}
