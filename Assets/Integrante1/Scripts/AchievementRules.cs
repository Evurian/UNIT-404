using System.Collections.Generic;

// Sellos de un nivel (GDD 5.2): se guardan como mascara de bits.
public static class Seals
{
    public const int Score = 1;     // puntaje de 80% o mas
    public const int Glyphs = 2;    // los glifos del nivel
    public const int NoRitual = 4;  // sin que se complete ningun ritual
    public const int All = Score | Glyphs | NoRitual;
    public const int ScoreThreshold = 80;

    public static int Evaluate(int scorePercent, int glyphs, int glyphTotal, int ritualsCompleted)
    {
        int mask = 0;
        if (scorePercent >= ScoreThreshold) mask |= Score;
        if (glyphTotal > 0 && glyphs >= glyphTotal) mask |= Glyphs;
        if (ritualsCompleted == 0) mask |= NoRitual;
        return mask;
    }

    public static int Count(int mask)
    {
        int n = 0;
        for (int bit = 1; bit <= All; bit <<= 1) if ((mask & bit) != 0) n++;
        return n;
    }
}

// Logros de GDD 11.6 que se deciden al terminar un nivel. Logica pura: sin Unity, facil de probar.
// "Interruptor" (5 rituales cancelados) se otorga en el momento, desde AchievementTracker.
public static class AchievementRules
{
    public const string FirstFlight = "Primer vuelo";
    public const string Flawless = "Sin un rasguño";
    public const string Collector = "Coleccionista";
    public const string Ghost = "Fantasma";
    public const string Switch = "Interruptor";
    public const string Administrator = "Administrador";
    public const string GodHunter = "Cazador de dioses";
    public const string FullArchivist = "Archivista completo";
    public const string NextChapter = "El siguiente capítulo";

    // Todos los logros del juego (para contar cuantos faltan en la pantalla de cierre).
    public static readonly string[] All =
        { FirstFlight, Flawless, Collector, Ghost, Switch, Administrator, GodHunter, FullArchivist, NextChapter };

    public const int GlyphsPerLevel = 8;
    public const int Levels = 8;
    public const int RitualsForSwitch = 5;
    public const int GuardiansMask = (1 << 7) - 1;   // niveles 1 a 7

    public struct LevelResult
    {
        public int level, score, glyphs, glyphTotal, ritualsCompleted;
        public float fuel;
        public int bossesMask;          // guardianes vencidos hasta ahora (bit nivel-1)
        public int totalGlyphsInGame;   // glifos reunidos en todo el juego, contando este nivel
    }

    public static List<string> Evaluate(LevelResult r)
    {
        var list = new List<string>();
        if (r.level == 1) list.Add(FirstFlight);
        if (r.score >= 100) list.Add(Flawless);
        if (r.glyphTotal > 0 && r.glyphs >= r.glyphTotal) list.Add(Collector);
        if (r.ritualsCompleted == 0) list.Add(Ghost);
        if (r.fuel >= 10f) list.Add(Administrator);
        if ((r.bossesMask & GuardiansMask) == GuardiansMask) list.Add(GodHunter);
        if (r.totalGlyphsInGame >= GlyphsPerLevel * Levels) list.Add(FullArchivist);
        if (r.level >= Levels) list.Add(NextChapter);
        return list;
    }
}
