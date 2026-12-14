using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Logo del inicio con efecto de error (GDD 11.1).
public class LogoGlitchTests
{
    static string SinEtiquetas(string s) => Regex.Replace(s, "<[^>]*>", "");

    [Test]
    public void Desarmar_CambiaLetrasYCeroDejaElTextoIgual()
    {
        Assert.AreEqual("UNIT-404", LogoGlitch.Desarmar("UNIT-404", 0f, 7));
        string roto = LogoGlitch.Desarmar("UNIT-404", 1f, 7);
        Assert.AreNotEqual("UNIT-404", roto);
        Assert.AreEqual(8, SinEtiquetas(roto).Length, "mismo numero de letras");
    }

    [Test]
    public void Intensidad_SeCorrigeYVuelveAFallarDeVezEnCuando()
    {
        Assert.AreEqual(1f, LogoGlitch.Intensidad(0f));
        Assert.AreEqual(0f, LogoGlitch.Intensidad(LogoGlitch.Entrada + 0.1f));
        Assert.Greater(LogoGlitch.Intensidad(LogoGlitch.Entrada + LogoGlitch.Periodo - 0.1f), 0f);
    }

    [UnityTest]
    public IEnumerator Inicio_ElTituloAparaceDesarmadoYSeCorrige()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Inicio.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        int limite = Time.frameCount + 30;
        while (Object.FindFirstObjectByType<LogoGlitch>() == null && Time.frameCount < limite) yield return null;

        var logo = Object.FindFirstObjectByType<LogoGlitch>();
        Assert.IsNotNull(logo, "StartMenu agrega el efecto al titulo");
        var titulo = logo.GetComponent<TMP_Text>();
        logo.enabled = false;       // para mostrar instantes fijos

        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        logo.Mostrar(0.25f);
        Assert.AreNotEqual("UNIT-404", titulo.text);
        Canvas.ForceUpdateCanvases();
        if (!string.IsNullOrEmpty(carpeta)) Captura.Pantalla(titulo.canvas, Path.Combine(carpeta, "logo_error.png"));
        logo.Mostrar(LogoGlitch.Entrada + 0.5f);
        Assert.AreEqual("UNIT-404", titulo.text);
        if (!string.IsNullOrEmpty(carpeta)) Captura.Pantalla(titulo.canvas, Path.Combine(carpeta, "logo_bien.png"));

        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }
}
