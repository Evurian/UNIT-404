using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Selector de niveles, fases 1 y 2: guardado por nivel (SaveSystem) y logica del mapa (LevelMapRules, LevelMapCursor).
// Ejecutar: Window > General > Test Runner > EditMode > SelectorNivelesTests.
// Los tests de guardado copian las claves "u404." antes de empezar y las restauran al final: no borran tu partida.
public class SelectorNivelesTests
{
    // ---------- Fase 2: logica pura del mapa ----------

    static LevelRecord[] Records(int lastCompleted, params int[] glyphs)
    {
        var r = new LevelRecord[8];
        for (int i = 0; i < 8; i++)
        {
            int level = i + 1;
            r[i] = new LevelRecord
            {
                level = level,
                unlocked = level <= lastCompleted + 1,
                completed = level <= lastCompleted,
                glyphs = i < glyphs.Length ? glyphs[i] : 0,
                glyphTotal = 8,
            };
        }
        return r;
    }

    [Test]
    public void Estado_DeCadaNodo()
    {
        var r = Records(3, 8, 5, 0);
        Assert.AreEqual(LevelNodeState.Completo, LevelMapRules.StateOf(r[0]));
        Assert.AreEqual(LevelNodeState.Completado, LevelMapRules.StateOf(r[1]));
        Assert.AreEqual(LevelNodeState.Completado, LevelMapRules.StateOf(r[2]));
        Assert.AreEqual(LevelNodeState.Disponible, LevelMapRules.StateOf(r[3]));
        Assert.AreEqual(LevelNodeState.Bloqueado, LevelMapRules.StateOf(r[4]));
        Assert.AreEqual(3, r[1].GlyphsMissing);
    }

    [Test]
    public void Rejugar_SoloLosCompletados()
    {
        var r = Records(3);
        Assert.IsTrue(LevelMapRules.IsReplay(r[2]));
        Assert.IsFalse(LevelMapRules.IsReplay(r[3]), "el siguiente de la historia no es rejugada");
        Assert.IsTrue(LevelMapRules.CanEnter(r[3]));
        Assert.IsFalse(LevelMapRules.CanEnter(r[4]));
    }

    [TestCase(0, 1)]
    [TestCase(3, 4)]
    [TestCase(7, 8)]
    [TestCase(8, 8)]
    public void ElRobotEmpiezaEnElNivelAbiertoMasAlto(int lastCompleted, int expected)
    {
        Assert.AreEqual(expected, LevelMapRules.StartLevel(Records(lastCompleted)));
    }

    [Test]
    public void Cursor_NoPasaAUnNivelBloqueado()
    {
        var c = new LevelMapCursor(Records(3));
        Assert.AreEqual(4, c.Selected);
        Assert.IsFalse(c.MoveNext());
        Assert.AreEqual(5, c.BlockedLevel, "para el aviso 'Completa China primero'");
        Assert.AreEqual(4, c.Selected);

        Assert.IsTrue(c.MovePrevious());
        Assert.AreEqual(3, c.Selected);
        Assert.AreEqual(0, c.BlockedLevel);
        Assert.IsTrue(c.IsReplay);
    }

    [Test]
    public void Cursor_NoSaleDelCamino()
    {
        var c = new LevelMapCursor(Records(8), 1);
        Assert.IsFalse(c.MovePrevious());
        Assert.AreEqual(0, c.BlockedLevel);
        Assert.IsTrue(c.MoveTo(8));
        Assert.IsFalse(c.MoveNext());
        Assert.AreEqual(8, c.Selected);
    }

    [Test]
    public void Cursor_InicioBloqueadoVuelveAlNivelAbierto()
    {
        var c = new LevelMapCursor(Records(1), 6);
        Assert.AreEqual(2, c.Selected);
    }

    [Test]
    public void Totales()
    {
        var r = Records(3, 8, 3, 5);
        r[0].seals = Seals.All;
        r[2].seals = Seals.Score | Seals.Glyphs;
        r[0].bossDefeated = r[1].bossDefeated = true;
        Assert.AreEqual(16, LevelMapRules.TotalGlyphs(r));
        Assert.AreEqual(64, LevelMapRules.GlyphCapacity(r));
        Assert.AreEqual(5, LevelMapRules.TotalSeals(r));
        Assert.AreEqual(2, LevelMapRules.BossesDefeated(r));
    }

    [Test]
    public void RecordsDesordenados_SeRechazan()
    {
        var r = Records(2);
        (r[0], r[1]) = (r[1], r[0]);
        Assert.Throws<System.ArgumentException>(() => LevelMapRules.StartLevel(r));
    }

    // ---------- Fase 1: guardado ----------

    const string Prefix = "u404.";
    static readonly string[] IntKeys = { "ultimoNivel", "ritualesInterrumpidos", "guardianes" };
    static readonly string[] FloatKeys = { "combustibleSobrante" };
    static readonly string[] StringKeys = { "chips", "carpeta", "logros" };
    static readonly string[] IntLevelKeys = { "sellos.N", "glifos.N", "puntaje.N" };
    static readonly string[] FloatLevelKeys = { "combustibleSobrante.N" };

    readonly Dictionary<string, object> backup = new Dictionary<string, object>();

    static IEnumerable<(string key, char type)> AllKeys()
    {
        foreach (var k in IntKeys) yield return (Prefix + k, 'i');
        foreach (var k in FloatKeys) yield return (Prefix + k, 'f');
        foreach (var k in StringKeys) yield return (Prefix + k, 's');
        for (int n = 1; n <= 8; n++)
        {
            foreach (var k in IntLevelKeys) yield return (Prefix + k + n, 'i');
            foreach (var k in FloatLevelKeys) yield return (Prefix + k + n, 'f');
        }
    }

    [SetUp]
    public void GuardarPartidaReal()
    {
        backup.Clear();
        foreach (var (key, type) in AllKeys())
        {
            if (!PlayerPrefs.HasKey(key)) continue;
            backup[key] = type == 'i' ? PlayerPrefs.GetInt(key) : type == 'f' ? (object)PlayerPrefs.GetFloat(key) : PlayerPrefs.GetString(key);
        }
        SaveSystem.NewGame();
    }

    [TearDown]
    public void RestaurarPartidaReal()
    {
        foreach (var (key, _) in AllKeys()) PlayerPrefs.DeleteKey(key);
        foreach (var kv in backup)
        {
            if (kv.Value is int i) PlayerPrefs.SetInt(kv.Key, i);
            else if (kv.Value is float f) PlayerPrefs.SetFloat(kv.Key, f);
            else PlayerPrefs.SetString(kv.Key, (string)kv.Value);
        }
        PlayerPrefs.Save();
    }

    [Test]
    public void Desbloqueo_SegunElUltimoCompletado()
    {
        Assert.IsTrue(SaveSystem.IsUnlocked(1), "el 1 siempre esta abierto");
        Assert.IsFalse(SaveSystem.IsUnlocked(2));
        SaveSystem.CompleteLevel(1, 5f, 4, 100);
        SaveSystem.CompleteLevel(2, 5f, 4, 100);
        Assert.IsTrue(SaveSystem.IsUnlocked(3));
        Assert.IsFalse(SaveSystem.IsUnlocked(4));
        Assert.IsTrue(SaveSystem.IsCompleted(2));
        Assert.IsFalse(SaveSystem.IsCompleted(3));
        Assert.IsFalse(SaveSystem.IsUnlocked(0));
        Assert.IsFalse(SaveSystem.IsUnlocked(9));
    }

    [Test]
    public void Rejugar_NoCambiaElSobranteDeLosDemasNiveles()
    {
        SaveSystem.CompleteLevel(1, 5f, 8, 100);
        SaveSystem.CompleteLevel(2, 7f, 3, 100);
        SaveSystem.CompleteLevel(3, 4f, 5, 100);

        SaveSystem.CompleteLevel(2, 1f, 6, 50);   // rejugada peor en combustible, mejor en glifos

        Assert.AreEqual(0f, SaveSystem.FuelCarryInto(1));
        Assert.AreEqual(5f, SaveSystem.FuelCarryInto(2));
        Assert.AreEqual(7f, SaveSystem.FuelCarryInto(3), "se conserva el mejor sobrante del nivel 2");
        Assert.AreEqual(4f, SaveSystem.FuelCarryInto(4), "el siguiente de la historia no cambia");
        Assert.AreEqual(4f, SaveSystem.FuelCarry);
        Assert.AreEqual(3, SaveSystem.LastCompletedLevel, "rejugar no retrocede el progreso");
        Assert.AreEqual(6, SaveSystem.BestGlyphs(2), "sube el record de glifos");
        Assert.AreEqual(100, SaveSystem.BestScore(2), "el puntaje record no baja");
    }

    [Test]
    public void Rejugar_ConMasCombustibleMejoraElSobrante()
    {
        SaveSystem.CompleteLevel(1, 2f, 0, 0);
        SaveSystem.CompleteLevel(2, 3f, 0, 0);
        SaveSystem.CompleteLevel(1, 6f, 0, 0);
        Assert.AreEqual(6f, SaveSystem.FuelCarryInto(2));
        Assert.AreEqual(3f, SaveSystem.FuelCarryInto(3));
        Assert.AreEqual(3f, SaveSystem.FuelCarry);
    }

    [Test]
    public void GuardadoAntiguo_UsaElSobranteGlobalSoloParaElSiguienteNivel()
    {
        PlayerPrefs.SetInt(Prefix + "ultimoNivel", 2);
        PlayerPrefs.SetFloat(Prefix + "combustibleSobrante", 6f);
        Assert.AreEqual(6f, SaveSystem.FuelCarryInto(3));
        Assert.AreEqual(0f, SaveSystem.FuelCarryInto(2));
    }

    [Test]
    public void NuevaPartida_BorraLosSobrantesPorNivel()
    {
        SaveSystem.CompleteLevel(1, 5f, 0, 0);
        SaveSystem.NewGame();
        Assert.IsFalse(PlayerPrefs.HasKey(Prefix + "combustibleSobrante.N1"));
        Assert.AreEqual(0f, SaveSystem.FuelCarryInto(2));
    }

    [Test]
    public void Records_ParaElMapa()
    {
        SaveSystem.CompleteLevel(1, 5f, 8, 900);
        SaveSystem.CompleteLevel(2, 5f, 3, 400);
        SaveSystem.MarkBossDefeated(1);
        SaveSystem.SaveSeals(1, Seals.Glyphs);

        var all = SaveSystem.GetAllRecords();
        Assert.AreEqual(8, all.Length);
        Assert.AreEqual(LevelNodeState.Completo, LevelMapRules.StateOf(all[0]));
        Assert.AreEqual(LevelNodeState.Completado, LevelMapRules.StateOf(all[1]));
        Assert.AreEqual(LevelNodeState.Disponible, LevelMapRules.StateOf(all[2]));
        Assert.AreEqual(LevelNodeState.Bloqueado, LevelMapRules.StateOf(all[3]));
        Assert.IsTrue(all[0].bossDefeated);
        Assert.IsFalse(all[1].bossDefeated);
        Assert.AreEqual(900, all[0].score);
        Assert.AreEqual(1, LevelMapRules.TotalSeals(all));
        Assert.AreEqual(5, all[1].GlyphsMissing);
        Assert.AreEqual(3, LevelMapRules.StartLevel(all));
    }
}
