using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Epilogo ilustrado (GDD 11.8): el Libro se reconstruye, pasan las paginas ilustradas de las siete culturas y la
// ultima queda en blanco con "El siguiente capitulo lo escribes tu".
public class EpilogoIlustradoTests
{
    [Test]
    public void CadaCulturaTieneSuIlustracionYSuLegado()
    {
        var vistos = new System.Collections.Generic.HashSet<string>();
        for (int n = 1; n <= EpiloguePages.Cultures; n++)
        {
            Sprite s = Resources.Load<Sprite>(EpiloguePages.Illustration(n));
            Assert.IsNotNull(s, "falta la ilustracion de la cultura " + n);
            Assert.AreEqual(800, (int)s.rect.width);
            Assert.AreEqual(600, (int)s.rect.height);
            Assert.IsTrue(vistos.Add(EpiloguePages.Legacy(n)), "cada pagina cuenta algo distinto");
            Assert.IsNotEmpty(EpiloguePages.Numeral(n));
            Assert.IsNotEmpty(EpiloguePages.Guardian(n));
        }
        Assert.IsTrue(EpilogueBook.Available);
    }

    [Test]
    public void LaUltimaPaginaEsLaDelGuion()
    {
        Assert.AreEqual(StoryScripts.Epilogue.Last(), EpiloguePages.LastPage);
        Assert.AreEqual(StoryScripts.Epilogue.First(), EpiloguePages.Rebuild);
    }

    [Test]
    public void SuenanLasPaginas()
    {
        Assert.IsNotNull(SonidosI2.Clip("libro_pagina"));
        Assert.IsNotNull(SonidosI2.Clip("libro_reconstruye"));
    }
}

public class EpilogoIlustradoJuegoTests
{
    [UnityTearDown]
    public IEnumerator Salir()
    {
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EnLaDespedida_ElLibroPasaLasSietePaginasYEscribeLaUltima()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Despedida.unity");
        yield return new EnterPlayMode();
        yield return null;
        var historia = Object.FindFirstObjectByType<StoryScene>();
        EpilogueBook libro = historia.Book;
        Assert.IsNotNull(libro, "la despedida abre el libro ilustrado");
        Assert.AreEqual("", historia.text.text, "sin el texto suelto de antes");
        libro.speed = 6f;
        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");

        int ultima = 0;
        float limite = Time.realtimeSinceStartup + 20f;
        while (libro.Spread <= EpiloguePages.Cultures && Time.realtimeSinceStartup < limite)
        {
            if (libro.Spread > ultima && !libro.Turning)
            {
                ultima = libro.Spread;
                Image arte = libro.LeftPage.GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == "Ilustracion");
                Assert.IsNotNull(arte, "pagina " + ultima + " con ilustracion");
                Assert.AreEqual("Pagina_" + ultima, arte.sprite.name);
                string derecha = string.Join("|", libro.RightPage.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
                StringAssert.Contains(EpiloguePages.Legacy(ultima), derecha);
                if (ultima == 3 && !string.IsNullOrEmpty(carpeta))
                {
                    libro.speed = 0f;                                   // quieto para la foto
                    Captura.Pantalla(historia.text.canvas, Path.Combine(carpeta, "epilogo.png"));
                    historia.text.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    libro.speed = 6f;
                }
            }
            yield return null;
        }
        Assert.AreEqual(EpiloguePages.Cultures, ultima, "pasaron las siete culturas");

        while (!libro.Finished && libro.LastLine != null && libro.LastLine.maxVisibleCharacters < libro.LastLine.text.Length
               && Time.realtimeSinceStartup < limite) yield return null;
        Assert.AreEqual(EpiloguePages.LastPage, libro.LastLine.text);
        Assert.AreEqual(libro.LastLine.text.Length, libro.LastLine.maxVisibleCharacters, "la ultima frase se escribe entera");
        Assert.IsNull(libro.LeftPage.Find("Ilustracion"), "la ultima pagina queda en blanco");
        historia.StopAllCoroutines();
    }
}
