using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Selector de niveles: guardado por nivel (fase 1), logica del mapa (fase 2), puente con el flujo (fase 4)
// y el recorrido completo de una partida con rejugada (fase 5).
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
    static readonly string[] IntKeys = { "ultimoNivel", "ritualesInterrumpidos", "guardianes", "mapaVisto" };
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

    // ---------- Fase 4: puente con el flujo de Integrante 4 ----------

    [Test]
    public void Puente_ReconoceLaEscenaDelNivelRejugado()
    {
        Assert.IsTrue(PuenteMapa.IsReplayScene("Nivel1_Mesopotamia", 1));
        Assert.IsTrue(PuenteMapa.IsReplayScene("Nivel6_Aztecas", 6));
        Assert.IsFalse(PuenteMapa.IsReplayScene("Nivel2_Egipto", 1), "otro nivel no es la rejugada");
        Assert.IsFalse(PuenteMapa.IsReplayScene("Nivel1_Mesopotamia", 0), "sin rejugada no hay nada que redirigir");
    }

    [Test]
    public void Puente_LaRejugadaSigueEnCargaYAlReiniciar_YTerminaEnLoDemas()
    {
        Assert.AreEqual(2, PuenteMapa.NextReplayState("Carga", 2), "pantalla de carga camino al nivel");
        Assert.AreEqual(2, PuenteMapa.NextReplayState("Nivel2_Egipto", 2), "el nivel, tambien al reiniciar desde pausa");
        Assert.AreEqual(0, PuenteMapa.NextReplayState("Inicio", 2), "salir al inicio desde pausa");
        Assert.AreEqual(0, PuenteMapa.NextReplayState("Mapa", 2), "de vuelta en el mapa");
        Assert.AreEqual(0, PuenteMapa.NextReplayState("Transicion_3", 2));
        Assert.AreEqual(0, PuenteMapa.NextReplayState("Nivel2_Egipto", 0));
    }

    // ---------- Fase 5: recorrido completo ----------

    // Partida nueva -> completar el 1 -> el mapa abre el 2 -> rejugar el 1 con mas glifos
    // -> sube el record del 1 y el combustible con el que empieza el 2 no cambia.
    [Test]
    public void Recorrido_PartidaNuevaCompletarRejugarYVolverAlMapa()
    {
        SaveSystem.NewGame();
        var cursor = new LevelMapCursor(SaveSystem.GetAllRecords());
        Assert.AreEqual(1, cursor.Selected, "partida nueva: el robot empieza en el 1");
        Assert.IsFalse(cursor.IsReplay);
        Assert.IsFalse(cursor.MoveNext(), "el 2 sigue bloqueado");

        SaveSystem.CompleteLevel(1, 40f, 3, 500);   // primera vez: 3 de 8 glifos
        var records = SaveSystem.GetAllRecords();
        cursor = new LevelMapCursor(records);
        Assert.AreEqual(2, cursor.Selected, "al volver, el robot espera en el nivel nuevo");
        Assert.AreEqual(LevelNodeState.Disponible, LevelMapRules.StateOf(records[1]));
        Assert.AreEqual(5, records[0].GlyphsMissing, "el mapa dice cuantos glifos faltan en el 1");
        Assert.AreEqual(40f, SaveSystem.FuelCarryInto(2));

        Assert.IsTrue(cursor.MovePrevious());
        Assert.IsTrue(cursor.IsReplay, "el 1 ya completado se rejuega");
        PuenteMapa.EnterFromMap(cursor.Selected, cursor.IsReplay);
        Assert.AreEqual(1, PuenteMapa.ReplayLevel);
        Assert.IsTrue(PuenteMapa.IsReplayScene("Nivel1_Mesopotamia", PuenteMapa.ReplayLevel), "al terminar vuelve al mapa");

        SaveSystem.CompleteLevel(1, 10f, 7, 450);   // rejugada: mas glifos, menos combustible y puntaje
        records = SaveSystem.GetAllRecords();
        Assert.AreEqual(7, records[0].glyphs, "sube el record de glifos");
        Assert.AreEqual(500, records[0].score, "el mejor puntaje se mantiene");
        Assert.AreEqual(40f, SaveSystem.FuelCarryInto(2), "el combustible del 2 no cambia");
        Assert.AreEqual(1, SaveSystem.LastCompletedLevel, "rejugar no adelanta ni atrasa la historia");
        Assert.AreEqual(2, LevelMapRules.StartLevel(records));

        PuenteMapa.EnterFromMap(2, false);   // el 2 por primera vez: sigue la historia
        Assert.AreEqual(0, PuenteMapa.ReplayLevel);
    }
}
