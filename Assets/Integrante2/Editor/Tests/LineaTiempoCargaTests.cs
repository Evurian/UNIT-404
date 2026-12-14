using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Pantalla de carga con linea de tiempo (GDD 11.3): cultura y epoca, 8 puntos, UNIT-404 que avanza mientras carga
// y un consejo o dato cultural que cambia en cada carga.
public class LineaTiempoCargaTests
{
    [TestCase("Nivel2_Egipto", "Antiguo Egipto · hacia 1300 a. C.")]
    [TestCase("Transicion1_Mesopotamia", "Mesopotamia · hacia 1800 a. C.")]
    [TestCase("Nivel8_Archivo", "El Archivo · la memoria borrada")]
    [TestCase("Creditos", "")]
    public void Subtitulo_ConCulturaYEpoca(string escena, string subtitulo) => Assert.AreEqual(subtitulo, LoadingTimeline.Subtitle(escena));

    [TestCase("Nivel3_Grecia", 5, 2, 3)]
    [TestCase("Transicion1_Mesopotamia", 0, 0, 1)]
    [TestCase("Introduccion", 0, 0, 0)]
    [TestCase("Inicio", 4, 4, 4)]
    [TestCase("Creditos", 8, 8, 8)]
    public void UNIT404_VaDelPuntoAnteriorAlQueCarga(string escena, int ultimo, int desde, int hasta)
    {
        Assert.AreEqual(desde, LoadingTimeline.Origin(escena, ultimo));
        Assert.AreEqual(hasta, LoadingTimeline.Destination(escena, ultimo));
    }

    [Test]
    public void ElRobotAvanzaConLaCarga()
    {
        Assert.AreEqual(LoadingTimeline.PointX(2), LoadingTimeline.RobotX(2, 3, 0f), 1e-5f);
        Assert.AreEqual(LoadingTimeline.PointX(3), LoadingTimeline.RobotX(2, 3, 1f), 1e-5f);
        Assert.AreEqual(LoadingTimeline.PointX(3), LoadingTimeline.RobotX(2, 3, 7f), 1e-5f, "no pasa del punto");
        float antes = -1f;
        for (int i = 0; i <= 8; i++)
        {
            Assert.Greater(LoadingTimeline.PointX(i), antes, "los 8 puntos en orden");
            antes = LoadingTimeline.PointX(i);
        }
        Assert.AreEqual(1f, LoadingTimeline.PointX(8), 1e-5f);
    }

    [Test]
    public void CadaCulturaTieneEpocaYDatos_YElConsejoCambiaEnCadaCarga()
    {
        for (int n = 0; n <= 8; n++)
        {
            if (n > 0) Assert.IsNotEmpty(LoadingTimeline.ShortEra(n));
            var vistos = new HashSet<string>();
            for (int t = 0; t < LoadingTimeline.TipCount(n); t++)
            {
                string a = LoadingTimeline.Tip(n, t), b = LoadingTimeline.Tip(n, t + 1);
                Assert.IsNotEmpty(a);
                Assert.AreNotEqual(a, b, "dos cargas seguidas no repiten el consejo (nivel " + n + ")");
                vistos.Add(a);
            }
            Assert.GreaterOrEqual(vistos.Count, 6, "variedad de consejos (nivel " + n + ")");
        }
    }
}

public class LineaTiempoCargaJuegoTests
{
    [UnityTearDown]
    public IEnumerator Salir()
    {
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LaVistaPoneOchoPuntosYMueveAlRobot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        var v = LoadingTimelineView.Create(canvas.transform, "Nivel3_Grecia", 2, null, null, Color.cyan);
        yield return null;

        Assert.AreEqual(8, v.PointImages.Count);
        Assert.AreEqual("Antigua Grecia · siglo V a. C.", v.Subtitle.text);
        Assert.IsNotEmpty(v.Tip.text);
        v.SetProgress(0f);
        Assert.AreEqual(LoadingTimelineView.CanvasX(LoadingTimeline.PointX(2)), v.Robot.anchoredPosition.x, 0.5f, "empieza en Egipto");
        v.SetProgress(0.5f);
        float medio = v.Robot.anchoredPosition.x;
        v.SetProgress(1f);
        Assert.AreEqual(LoadingTimelineView.CanvasX(LoadingTimeline.PointX(3)), v.Robot.anchoredPosition.x, 0.5f, "llega a Grecia");
        Assert.Less(medio, v.Robot.anchoredPosition.x);
        Assert.AreNotEqual(v.PointImages[1].color, v.PointImages[4].color, "lo recorrido se ve distinto de lo que falta");
    }

    [UnityTest]
    public IEnumerator LaEscenaDeCarga_MuestraLaLineaDeTiempoEnVezDeLaBarra()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Carga.unity");
        yield return new EnterPlayMode();
        yield return null;
        var carga = Object.FindFirstObjectByType<LoadingScreen>();
        Assert.IsNotNull(carga);
        carga.StopAllCoroutines();                                    // que no cambie de escena durante la prueba
        Assert.IsNotNull(carga.Timeline, "la pantalla de carga arma la linea de tiempo");
        Assert.IsFalse(carga.barFill.parent.gameObject.activeInHierarchy, "la barra simple se oculta");
        Assert.AreEqual(8, carga.Timeline.PointImages.Count);
        Assert.IsNotEmpty(carga.Timeline.Tip.text);
        Assert.AreEqual(carga.percentText.font, carga.Timeline.Tip.font, "con la tipografia de la pantalla");

        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        if (string.IsNullOrEmpty(carpeta)) yield break;
        // Como se veria cargando Grecia a mitad de camino (solo para revisar el aspecto a mano).
        Transform canvas = carga.Timeline.transform.parent;
        int lugar = carga.Timeline.transform.GetSiblingIndex();
        Object.Destroy(carga.Timeline.gameObject);
        carga.background.sprite = carga.cultureBackgrounds[3];
        carga.titleText.text = ScreenArt.LoadingTitle("Nivel3_Grecia");
        var v = LoadingTimelineView.Create(canvas, "Nivel3_Grecia", 2, carga.titleText.font, carga.percentText.font, new Color32(0x3D, 0xA5, 0xFF, 0xFF));
        v.transform.SetSiblingIndex(lugar);
        v.SetProgress(0.55f);
        carga.percentText.text = "55%";
        yield return null;
        Capturar(canvas.GetComponent<Canvas>(), Path.Combine(carpeta, "carga_grecia.png"));
    }

    static void Capturar(Canvas canvas, string ruta)
    {
        var rt = new RenderTexture(1920, 1080, 24);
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
