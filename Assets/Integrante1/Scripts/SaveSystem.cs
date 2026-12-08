using System.Collections.Generic;
using UnityEngine;

// Guardado con PlayerPrefs (GDD 12): ultimo nivel completado, chips, carpeta, glifos, puntaje
// y el combustible que pasa al siguiente nivel. Se guarda al terminar cada nivel y en los puntos de control.
public static class SaveSystem
{
    const string Prefix = "u404.";
    const string KeyLastLevel = Prefix + "ultimoNivel";
    const string KeyChips = Prefix + "chips";
    const string KeyLoadout = Prefix + "carpeta";
    const string KeyFuelCarry = Prefix + "combustibleSobrante";
    const int MaxLevels = 8;

    const string KeyAchievements = Prefix + "logros";
    const string KeyRitualsInterrupted = Prefix + "ritualesInterrumpidos";
    const string KeyBosses = Prefix + "guardianes";

    static string KeySeals(int level) => Prefix + "sellos.N" + level;
    static string KeyGlyphs(int level) => Prefix + "glifos.N" + level;
    static string KeyScore(int level) => Prefix + "puntaje.N" + level;

    // Para el boton "Continuar" del menu de inicio.
    public static bool HasProgress => PlayerPrefs.GetInt(KeyLastLevel, 0) > 0;

    public static int LastCompletedLevel => PlayerPrefs.GetInt(KeyLastLevel, 0);

    // Nivel que abre "Continuar" (1 a 8).
    public static int NextLevel => Mathf.Clamp(LastCompletedLevel + 1, 1, MaxLevels);

    public static float FuelCarry => PlayerPrefs.GetFloat(KeyFuelCarry, 0f);

    public static int BestGlyphs(int level) => PlayerPrefs.GetInt(KeyGlyphs(level), 0);

    public static int BestScore(int level) => PlayerPrefs.GetInt(KeyScore(level), 0);

    // Sellos del nivel como mascara de bits (ver Seal). Se conservan los mejores.
    public static int BestSeals(int level) => PlayerPrefs.GetInt(KeySeals(level), 0);

    public static int TotalSeals()
    {
        int total = 0;
        for (int i = 1; i <= MaxLevels; i++) total += Seals.Count(BestSeals(i));
        return total;
    }

    public static void SaveSeals(int level, int mask)
    {
        if (level < 1) return;
        PlayerPrefs.SetInt(KeySeals(level), BestSeals(level) | mask);
        PlayerPrefs.Save();
    }

    // Logros ya obtenidos (nombres separados por '|').
    public static bool HasAchievement(string name) => LoadAchievements().Contains(name);

    public static List<string> LoadAchievements()
    {
        string raw = PlayerPrefs.GetString(KeyAchievements, "");
        return string.IsNullOrEmpty(raw) ? new List<string>() : new List<string>(raw.Split('|'));
    }

    // Devuelve true si el logro era nuevo.
    public static bool UnlockAchievement(string name)
    {
        var list = LoadAchievements();
        if (list.Contains(name)) return false;
        list.Add(name);
        PlayerPrefs.SetString(KeyAchievements, string.Join("|", list));
        PlayerPrefs.Save();
        return true;
    }

    public static int RitualsInterrupted => PlayerPrefs.GetInt(KeyRitualsInterrupted, 0);

    public static int AddRitualInterrupted()
    {
        int n = RitualsInterrupted + 1;
        PlayerPrefs.SetInt(KeyRitualsInterrupted, n);
        PlayerPrefs.Save();
        return n;
    }

    // Guardianes vencidos como mascara de bits (bit nivel-1).
    public static int BossesMask => PlayerPrefs.GetInt(KeyBosses, 0);

    public static void MarkBossDefeated(int level)
    {
        if (level < 1 || level > MaxLevels) return;
        PlayerPrefs.SetInt(KeyBosses, BossesMask | (1 << (level - 1)));
        PlayerPrefs.Save();
    }

    public static int TotalGlyphs()
    {
        int total = 0;
        for (int i = 1; i <= MaxLevels; i++) total += BestGlyphs(i);
        return total;
    }

    public static List<ChipId> LoadOwnedChips()
    {
        var list = new List<ChipId>();
        foreach (int v in ParseInts(PlayerPrefs.GetString(KeyChips, "")))
        {
            var id = (ChipId)v;
            if (ChipCatalog.Exists(id) && !list.Contains(id)) list.Add(id);
        }
        return list;
    }

    public static ChipId[] LoadLoadout()
    {
        var slots = new ChipId[ChipLoadout.Slots];
        var values = ParseInts(PlayerPrefs.GetString(KeyLoadout, ""));
        for (int i = 0; i < slots.Length && i < values.Count; i++) slots[i] = (ChipId)values[i];
        return slots;
    }

    public static void SaveChips(IEnumerable<ChipId> owned, ChipId[] loadout)
    {
        PlayerPrefs.SetString(KeyChips, Join(owned));
        PlayerPrefs.SetString(KeyLoadout, Join(loadout));
        PlayerPrefs.Save();
    }

    public static void CompleteLevel(int level, float fuelLeft, int glyphs, int score)
    {
        if (level < 1) return;
        PlayerPrefs.SetInt(KeyLastLevel, Mathf.Max(LastCompletedLevel, level));
        PlayerPrefs.SetFloat(KeyFuelCarry, Mathf.Clamp(fuelLeft, 0f, FuelSystem.MaxFuel));
        PlayerPrefs.SetInt(KeyGlyphs(level), Mathf.Max(BestGlyphs(level), glyphs));
        PlayerPrefs.SetInt(KeyScore(level), Mathf.Max(BestScore(level), score));
        PlayerPrefs.Save();
    }

    // "Nueva partida": borra solo las claves del juego.
    public static void NewGame()
    {
        PlayerPrefs.DeleteKey(KeyLastLevel);
        PlayerPrefs.DeleteKey(KeyChips);
        PlayerPrefs.DeleteKey(KeyLoadout);
        PlayerPrefs.DeleteKey(KeyFuelCarry);
        PlayerPrefs.DeleteKey(KeyAchievements);
        PlayerPrefs.DeleteKey(KeyRitualsInterrupted);
        PlayerPrefs.DeleteKey(KeyBosses);
        for (int i = 1; i <= MaxLevels; i++)
        {
            PlayerPrefs.DeleteKey(KeyGlyphs(i));
            PlayerPrefs.DeleteKey(KeyScore(i));
            PlayerPrefs.DeleteKey(KeySeals(i));
        }
        PlayerPrefs.Save();
    }

    static string Join(IEnumerable<ChipId> ids)
    {
        var parts = new List<string>();
        foreach (var id in ids) parts.Add(((int)id).ToString());
        return string.Join(",", parts);
    }

    static List<int> ParseInts(string csv)
    {
        var list = new List<int>();
        if (string.IsNullOrEmpty(csv)) return list;
        foreach (string s in csv.Split(','))
            if (int.TryParse(s, out int v)) list.Add(v);
        return list;
    }
}
