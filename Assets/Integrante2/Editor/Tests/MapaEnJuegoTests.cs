using System.Collections;
using System.IO;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// El mapa de niveles forma parte del juego: "Continuar" lleva a el.
public class MapaEnJuegoTests
{
    const string Clave = "u404.ultimoNivel";

    [UnityTest]
    public IEnumerator Continuar_AbreElMapa()
    {
        // al salir de Play se recarga el dominio: el respaldo va en SessionState
        UnityEditor.SessionState.SetInt("respaldo.nivel", PlayerPrefs.GetInt(Clave, -1));
        PlayerPrefs.SetInt(Clave, 3);
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Inicio.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        yield return null;
        yield return null;

        var boton = GameObject.Find("BotonContinuar");
        Assert.IsNotNull(boton, "hay partida guardada");
        boton.GetComponent<Button>().onClick.Invoke();
        float limite = Time.realtimeSinceStartup + 40f;     // la pantalla de carga espera en tiempo real
        while (SceneManager.GetActiveScene().name != SceneFlow.Map && Time.realtimeSinceStartup < limite) yield return null;
        Assert.AreEqual(SceneFlow.Map, SceneManager.GetActiveScene().name);
        for (int i = 0; i < 420; i++) yield return null;     // deja terminar la animacion de desbloqueo

        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        if (!string.IsNullOrEmpty(carpeta)) Foto(Path.Combine(carpeta, "mapa.png"));

        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
        int antes = UnityEditor.SessionState.GetInt("respaldo.nivel", -1);
        if (antes < 0) PlayerPrefs.DeleteKey(Clave); else PlayerPrefs.SetInt(Clave, antes);
        PlayerPrefs.Save();
    }

    [UnityTest]
    public IEnumerator LaCamara_SeDeslizaHastaLosNivelesBloqueados()
    {
        UnityEditor.SessionState.SetInt("respaldo.nivel", PlayerPrefs.GetInt(Clave, -1));
        PlayerPrefs.SetInt(Clave, 1);
        EditorSceneManager.OpenScene("Assets/Integrante1/Scenes/Mapa.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        for (int i = 0; i < 420; i++) yield return null;     // deja terminar la animacion de desbloqueo

        var mapa = Object.FindFirstObjectByType<MapaNiveles>();
        int robot = mapa.Selected;
        float antes = Camera.main.transform.position.x;
        for (int i = 0; i < 12; i++) mapa.Move(+1);
        for (int i = 0; i < 300; i++) yield return null;
        Assert.AreEqual(robot, mapa.Selected, "el robot no entra en niveles bloqueados");
        Assert.AreEqual(8, mapa.Watching, "la camara llega al ultimo nivel");
        Assert.Greater(Camera.main.transform.position.x, antes + 10f, "la camara se deslizo");

        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        if (!string.IsNullOrEmpty(carpeta)) Foto(Path.Combine(carpeta, "mapa_bloqueados.png"));

        for (int i = 0; i < 8 - robot; i++) mapa.Move(-1);
        Assert.AreEqual(robot, mapa.Watching, "A devuelve la camara al robot");
        Assert.AreEqual(robot, mapa.Selected);

        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
        int guardado = UnityEditor.SessionState.GetInt("respaldo.nivel", -1);
        if (guardado < 0) PlayerPrefs.DeleteKey(Clave); else PlayerPrefs.SetInt(Clave, guardado);
        PlayerPrefs.Save();
    }

    // La vista de la camara del mapa con todos sus paneles encima, a 1920 x 1080.
    static void Foto(string ruta)
    {
        Camera cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = cam.nearClipPlane + 0.5f;
            }
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
    }
}
