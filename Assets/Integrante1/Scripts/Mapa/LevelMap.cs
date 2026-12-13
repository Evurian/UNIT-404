using System;

// Logica del selector de niveles (mapa). Pura: sin Unity, se prueba en EditMode.
// Trabaja sobre los LevelRecord que da SaveSystem.GetAllRecords(); la escena del mapa solo dibuja lo que dice esto.

public enum LevelNodeState
{
    Bloqueado,   // aun no se completa el nivel anterior
    Disponible,  // abierto y sin completar: el siguiente de la historia
    Completado,  // terminado, con glifos por reunir
    Completo,    // terminado con todos los glifos
}

public static class LevelMapRules
{
    public static LevelNodeState StateOf(LevelRecord r)
    {
        if (!r.unlocked) return LevelNodeState.Bloqueado;
        if (!r.completed) return LevelNodeState.Disponible;
        return r.glyphTotal > 0 && r.glyphs >= r.glyphTotal ? LevelNodeState.Completo : LevelNodeState.Completado;
    }

    // Entrar a un nivel ya terminado es rejugarlo: al acabar se vuelve al mapa y solo se guardan mejores records.
    public static bool IsReplay(LevelRecord r) => r.completed;

    public static bool CanEnter(LevelRecord r) => r.unlocked;

    // El robot aparece en el nivel abierto mas alto (el siguiente de la historia, o el ultimo si ya se completo todo).
    public static int StartLevel(LevelRecord[] records)
    {
        Check(records);
        int start = 1;
        foreach (var r in records) if (r.unlocked && r.level > start) start = r.level;
        return start;
    }

    public static int TotalGlyphs(LevelRecord[] records)
    {
        Check(records);
        int n = 0;
        foreach (var r in records) n += Math.Min(r.glyphs, r.glyphTotal);
        return n;
    }

    public static int GlyphCapacity(LevelRecord[] records)
    {
        Check(records);
        int n = 0;
        foreach (var r in records) n += r.glyphTotal;
        return n;
    }

    public static int TotalSeals(LevelRecord[] records)
    {
        Check(records);
        int n = 0;
        foreach (var r in records) n += Seals.Count(r.seals);
        return n;
    }

    public static int BossesDefeated(LevelRecord[] records)
    {
        Check(records);
        int n = 0;
        foreach (var r in records) if (r.bossDefeated) n++;
        return n;
    }

    internal static void Check(LevelRecord[] records)
    {
        if (records == null || records.Length == 0) throw new ArgumentException("se necesita al menos un nivel", nameof(records));
        for (int i = 0; i < records.Length; i++)
            if (records[i].level != i + 1) throw new ArgumentException("records[" + i + "] debe ser el nivel " + (i + 1), nameof(records));
    }
}

// El robot sobre el camino: A/D lo mueven al nivel vecino, nunca a uno bloqueado.
public class LevelMapCursor
{
    readonly LevelRecord[] records;

    public int Selected { get; private set; }

    // Nivel bloqueado contra el que se intento avanzar en el ultimo movimiento (0 si no hubo).
    // La escena muestra el aviso "Completa <nivel - 1> primero".
    public int BlockedLevel { get; private set; }

    public LevelMapCursor(LevelRecord[] records, int startLevel = 0)
    {
        LevelMapRules.Check(records);
        this.records = records;
        int start = startLevel > 0 ? startLevel : LevelMapRules.StartLevel(records);
        if (start < 1 || start > records.Length || !records[start - 1].unlocked) start = LevelMapRules.StartLevel(records);
        Selected = start;
    }

    public LevelRecord Current => records[Selected - 1];

    public LevelNodeState CurrentState => LevelMapRules.StateOf(Current);

    public bool CanEnter => LevelMapRules.CanEnter(Current);

    public bool IsReplay => LevelMapRules.IsReplay(Current);

    public bool MoveNext() => MoveTo(Selected + 1);

    public bool MovePrevious() => MoveTo(Selected - 1);

    // Salto directo (clic en un nodo). Devuelve false si no existe o esta bloqueado.
    public bool MoveTo(int level)
    {
        BlockedLevel = 0;
        if (level < 1 || level > records.Length || level == Selected) return false;
        if (!records[level - 1].unlocked)
        {
            BlockedLevel = level;
            return false;
        }
        Selected = level;
        return true;
    }
}
