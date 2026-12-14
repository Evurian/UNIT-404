using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Pantalla de cierre (GDD 11.8): Ada se despide con "Gracias por recordar" y se muestran las estadisticas de la
// partida (puntaje total, sellos, logros y tiempo, ademas de glifos, guardianes y rituales). El tiempo de juego lo
// cuenta ContadorTiempoJuego dentro de los niveles.
public static class PartidaDePrueba
{
    // Claves de PlayerPrefs que tocan estas pruebas: se respaldan en SessionState (sobrevive a la recarga del dominio).
    const string Respaldo = "u404.pruebas.cierre";
    static readonly string[] Enteros = Claves(new[] { "ultimoNivel", "guardianes", "ritualesInterrumpidos" }, "puntaje.N", "sellos.N", "glifos.N");

    static string[] Claves(string[] sueltas, params string[] porNivel)
    {
        var l = new List<string>();
        foreach (string s in sueltas) l.Add("u404." + s);
        foreach (string p in porNivel) for (int n = 1; n <= 8; n++) l.Add("u404." + p + n);
        return l.ToArray();
    }

    public static void Guardar()
    {
        var partes = new List<string>();
        foreach (string k in Enteros) partes.Add(PlayerPrefs.HasKey(k) ? k + "=" + PlayerPrefs.GetInt(k) : k + "=");
        partes.Add("u404.tiempoJuego=" + (PlayerPrefs.HasKey("u404.tiempoJuego") ? PlayerPrefs.GetFloat("u404.tiempoJuego").ToString("R") : ""));
        partes.Add("u404.logros=" + (PlayerPrefs.HasKey("u404.logros") ? "1" + PlayerPrefs.GetString("u404.logros") : ""));
        SessionState.SetString(Respaldo, string.Join("\n", partes));
    }

    public static void Restaurar()
    {
        string r = SessionState.GetString(Respaldo, null);
        if (r == null) return;
        foreach (string linea in r.Split('\n'))
        {
            int i = linea.IndexOf('=');
            string k = linea.Substring(0, i), v = linea.Substring(i + 1);
            if (v.Length == 0) PlayerPrefs.DeleteKey(k);
            else if (k == "u404.tiempoJuego") PlayerPrefs.SetFloat(k, float.Parse(v));
            else if (k == "u404.logros") PlayerPrefs.SetString(k, v.Substring(1));
            else PlayerPrefs.SetInt(k, int.Parse(v));
        }
        PlayerPrefs.Save();
        SessionState.EraseString(Respaldo);
    }

    // Una partida terminada: 8 niveles, 640 de puntaje, 20 sellos, 60 glifos, 8 guardianes, 5 logros, 1 h 02 min 05 s.
    public static void Poner()
    {
        for (int n = 1; n <= 8; n++)
        {
            PlayerPrefs.SetInt("u404.puntaje.N" + n, 80);
            PlayerPrefs.SetInt("u404.sellos.N" + n, n <= 4 ? Seals.All : Seals.Score | Seals.Glyphs);
            PlayerPrefs.SetInt("u404.glifos.N" + n, n == 8 ? 4 : 8);
        }
        PlayerPrefs.SetInt("u404.ultimoNivel", 8);
        PlayerPrefs.SetInt("u404.guardianes", 0xFF);
        PlayerPrefs.SetInt("u404.ritualesInterrumpidos", 6);
        PlayerPrefs.SetString("u404.logros", string.Join("|", AchievementRules.FirstFlight, AchievementRules.Ghost,
            AchievementRules.Switch, AchievementRules.GodHunter, AchievementRules.NextChapter, "logro viejo"));
        PlayerPrefs.SetFloat("u404.tiempoJuego", 3725f);
    }
}

public class CierreEstadisticasTests
{
    [TestCase(0f, "0 s")]
    [TestCase(45.4f, "45 s")]
    [TestCase(725f, "12 min 05 s")]
    [TestCase(4020f, "1 h 07 min")]
    public void TiempoLegible(float s, string texto) => Assert.AreEqual(texto, ClosingStats.FormatTime(s));

    [Test]
    public void ElConteoSubeHastaElValor()
    {
        Assert.AreEqual(0, ClosingStats.Counted(640, 0.1f, 0.2f, 1f), "aun no empieza esa fila");
        int medio = ClosingStats.Counted(640, 0.7f, 0.2f, 1f);
        Assert.That(medio, Is.GreaterThan(0).And.LessThan(640));
        Assert.AreEqual(640, ClosingStats.Counted(640, 5f, 0.2f, 1f));
    }

    [Test]
    public void SoloSeCuentaElTiempoDentroDeLosNiveles()
    {
        Assert.IsTrue(ContadorTiempoJuego.Cuenta("Nivel1_Mesopotamia"));
        Assert.IsTrue(ContadorTiempoJuego.Cuenta("Nivel8_Archivo"));
        foreach (string e in new[] { "Inicio", "Carga", "Transicion3_Grecia", "Cierre", "Mapa" })
            Assert.IsFalse(ContadorTiempoJuego.Cuenta(e), e);
    }

    [Test]
    public void LasEstadisticasSalenDelGuardado()
    {
        PartidaDePrueba.Guardar();
        try
        {
            PartidaDePrueba.Poner();
            ClosingStats s = ClosingStatsView.FromSave();
            Assert.AreEqual(640, s.score);
            Assert.AreEqual(4 * 3 + 4 * 2, s.seals);
            Assert.AreEqual(24, s.sealsMax);
            Assert.AreEqual(60, s.glyphs);
            Assert.AreEqual(64, s.glyphsMax);
            Assert.AreEqual(8, s.guardians);
            Assert.AreEqual(5, s.achievements, "solo los logros que existen");
            Assert.AreEqual(9, s.achievementsMax);
            Assert.AreEqual(6, s.ritualsInterrupted);
            Assert.AreEqual(3725f, s.playSeconds, 0.01f);

            SaveSystem.AddPlayTime(5f);
            Assert.AreEqual(3730f, SaveSystem.PlayTime, 0.01f);
            StringAssert.Contains("DeleteKey(KeyPlayTime)", File.ReadAllText("Assets/Integrante1/Scripts/SaveSystem.cs"),
                "nueva partida empieza el tiempo de cero");   // sin llamar a NewGame: borraria el resto del guardado
        }
        finally { PartidaDePrueba.Restaurar(); }
    }

    [Test]
    public void AdaSeDespideConVoz()
    {
        Assert.Contains("Ada: Gracias por recordar.", StoryScripts.Farewell);
        Assert.IsNotNull(VozAda.Buscar("Ada: Gracias por recordar."), "la despedida tiene su audio");
    }
}

public class CierreEstadisticasJuegoTests
{
    [UnityTearDown]
    public IEnumerator Salir()
    {
        yield return new ExitPlayMode();
        PartidaDePrueba.Restaurar();
    }

    [UnityTest]
    public IEnumerator EnElCierre_AdaSeDespideYLuegoCuentaLasEstadisticas()
    {
        PartidaDePrueba.Guardar();
        PartidaDePrueba.Poner();
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Cierre.unity");
        yield return new EnterPlayMode();
        yield return null;

        var historia = Object.FindFirstObjectByType<StoryScene>();
        Assert.IsNotNull(historia);
        Assert.AreEqual("Ada: Gracias por recordar.", historia.text.text);
        Assert.IsNull(historia.Stats, "primero la despedida");
        Assert.IsFalse(ContadorTiempoJuego.Instancia.Contando, "en el cierre no corre el tiempo de juego");

        float fin = Time.realtimeSinceStartup + historia.secondsPerLine + 1f;
        while (historia.Stats == null && Time.realtimeSinceStartup < fin) yield return null;
        Assert.IsNotNull(historia.Stats, "despues de la despedida aparecen las estadisticas");
        Assert.AreEqual(1f, historia.text.alpha, 0.01f, "la despedida se queda arriba");
        Assert.AreEqual(7, historia.Stats.Values.Count);

        historia.Stats.Finish();
        yield return null;
        Assert.AreEqual("640 / 800", historia.Stats.Values[0].text);
        Assert.AreEqual("20 / 24", historia.Stats.Values[1].text);
        Assert.AreEqual("8 / 8", historia.Stats.Values[3].text);
        Assert.AreEqual("1 h 02 min", historia.Stats.Values[6].text);
        Assert.AreEqual("Cierre", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "espera al jugador antes de volver al inicio");

        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        if (!string.IsNullOrEmpty(carpeta)) Captura.Pantalla(historia.text.canvas, Path.Combine(carpeta, "cierre.png"));
        historia.StopAllCoroutines();
    }
}

public static class Captura
{
    // Dibuja un canvas de pantalla en una imagen de 1920x1080 (para revisar el aspecto a mano).
    public static void Pantalla(Canvas canvas, string ruta)
    {
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var cam = new GameObject("CamCaptura").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        cam.targetTexture = rt;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
    }
}
