using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Pantalla de Logros: boton en el Inicio y lista con lo conseguido.
public class MenuLogrosListaTests
{
    [Test]
    public void LaLista_TieneTodosLosLogros() =>
        CollectionAssert.AreEquivalent(AchievementRules.All, MenuLogros.Lista.Select(l => l.nombre).ToArray());
}

public class MenuLogrosTests
{
    const string Clave = "u404.logros";

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // al salir de Play se recarga el dominio: el respaldo va en SessionState
        UnityEditor.SessionState.SetString("respaldo.logros", PlayerPrefs.GetString(Clave, ""));
        PlayerPrefs.SetString(Clave, AchievementRules.FirstFlight + "|" + AchievementRules.Ghost);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
        string antes = UnityEditor.SessionState.GetString("respaldo.logros", "");
        if (antes.Length == 0) PlayerPrefs.DeleteKey(Clave); else PlayerPrefs.SetString(Clave, antes);
        PlayerPrefs.Save();
    }

    [UnityTest]
    public IEnumerator EnElInicio_ElBotonAbreLaListaConLoConseguido()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Inicio.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        yield return null;
        yield return null;

        var boton = GameObject.Find(MenuLogros.NombreBoton);
        Assert.IsNotNull(boton, "boton Logros en el inicio");
        boton.GetComponent<Button>().onClick.Invoke();
        yield return null;

        MenuLogros menu = MenuLogros.Instancia;
        Assert.IsTrue(menu.Abierto);
        var textos = menu.Panel.GetComponentsInChildren<TMP_Text>();
        Assert.AreEqual(2, textos.Count(t => t.text == "Conseguido"));
        Assert.AreEqual(7, textos.Count(t => t.text == "Pendiente"));
        Assert.IsTrue(textos.Any(t => t.text == "2 de 9 conseguidos"));

        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        if (!string.IsNullOrEmpty(carpeta)) Captura.Pantalla(menu.Panel.GetComponent<Canvas>(), Path.Combine(carpeta, "logros.png"));
        menu.Cerrar();
        Assert.IsFalse(menu.Abierto);
    }

    [UnityTest]
    public IEnumerator EnLaPausa_TambienEstaElBoton()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        yield return null;
        yield return null;

        var pausa = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        Transform boton = pausa.panel.transform.Find(MenuLogros.NombreBoton);
        Assert.IsNotNull(boton, "boton Logros en la pausa");
        boton.GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(MenuLogros.Instancia.Abierto);
    }
}
