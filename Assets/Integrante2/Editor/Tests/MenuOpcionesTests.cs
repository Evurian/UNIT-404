using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Menu de Opciones: los volumenes se guardan y se aplican por separado (efectos = volumen general; la musica
// y la voz de Ada lo ignoran), y el boton "Opciones" aparece en el Inicio y en la Pausa sin cambiar sus escenas.
public class MenuOpcionesTests
{
    static readonly string[] Claves = { Volumenes.ClaveMusica, Volumenes.ClaveEfectos, Volumenes.ClaveVoz };
    float[] respaldo;
    bool[] habia;

    [SetUp]
    public void Guardar()
    {
        respaldo = new float[3]; habia = new bool[3];
        for (int i = 0; i < 3; i++) { habia[i] = PlayerPrefs.HasKey(Claves[i]); respaldo[i] = PlayerPrefs.GetFloat(Claves[i], 1f); }
    }

    [TearDown]
    public void Restaurar()
    {
        for (int i = 0; i < 3; i++)
            if (habia[i]) PlayerPrefs.SetFloat(Claves[i], respaldo[i]); else PlayerPrefs.DeleteKey(Claves[i]);
        PlayerPrefs.Save();
        Volumenes.Cargar();
    }

    [Test]
    public void LosVolumenes_SeAplicanYSeGuardan()
    {
        Volumenes.Poner(0.3f, 0.6f, 0.8f);
        Assert.AreEqual(0.6f, AudioListener.volume, 1e-4f, "efectos = volumen general");
        Assert.AreEqual(0.3f, MusicaFondo.Volumen, 1e-4f);
        Assert.AreEqual(0.8f, VozAda.Volumen, 1e-4f);
        Assert.AreEqual(0.3f, PlayerPrefs.GetFloat(Volumenes.ClaveMusica), 1e-4f);

        Volumenes.Poner(2f, -1f, 0.5f);
        Assert.AreEqual(1f, Volumenes.Musica); Assert.AreEqual(0f, Volumenes.Efectos);

        PlayerPrefs.SetFloat(Volumenes.ClaveVoz, 0.25f);
        Volumenes.Cargar();
        Assert.AreEqual(0.25f, VozAda.Volumen, 1e-4f, "al arrancar se lee lo guardado");
    }
}

public class MenuOpcionesJuegoTests
{
    // El respaldo va en SessionState: al salir de Play se recarga el dominio y los campos de la prueba se pierden.
    static readonly string[] Claves = { Volumenes.ClaveMusica, Volumenes.ClaveEfectos, Volumenes.ClaveVoz };

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        foreach (string c in Claves)
            UnityEditor.SessionState.SetString("respaldo." + c, PlayerPrefs.HasKey(c) ? PlayerPrefs.GetFloat(c).ToString("R") : "");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
        foreach (string c in Claves)
        {
            string v = UnityEditor.SessionState.GetString("respaldo." + c, "");
            if (v.Length == 0) PlayerPrefs.DeleteKey(c); else PlayerPrefs.SetFloat(c, float.Parse(v));
            UnityEditor.SessionState.EraseString("respaldo." + c);
        }
        PlayerPrefs.Save();
        Volumenes.Cargar();
    }

    static Slider Deslizador(GameObject panel, string nombre) => panel.transform.Find("Fondo/Tarjeta/" + nombre + "/Barra").GetComponent<Slider>();

    [UnityTest]
    public IEnumerator EnElInicio_OpcionesVaEntreCreditosYSalirYCambiaLosVolumenes()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Inicio.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        yield return null;

        var creditos = (RectTransform)GameObject.Find("BotonCreditos").transform;
        var opciones = (RectTransform)GameObject.Find(MenuOpciones.NombreBoton).transform;
        var salirAbajo = (RectTransform)GameObject.Find("BotonSalir").transform;
        var rotulo = (RectTransform)GameObject.Find("CulturaActual").transform;
        Assert.Less(rotulo.anchoredPosition.y + rotulo.rect.height / 2f,
            salirAbajo.anchoredPosition.y - salirAbajo.rect.height / 2f + 1f, "Salir no tapa el rotulo de la cultura");
        var salir = (RectTransform)GameObject.Find("BotonSalir").transform;
        Assert.AreEqual("Opciones", opciones.GetComponentInChildren<TMP_Text>().text);
        Assert.Less(opciones.anchoredPosition.y, creditos.anchoredPosition.y);
        Assert.Less(salir.anchoredPosition.y, opciones.anchoredPosition.y, "Salir baja un lugar");

        opciones.GetComponent<Button>().onClick.Invoke();
        MenuOpciones m = MenuOpciones.Instancia;
        Assert.IsTrue(m.Abierto);
        Deslizador(m.Panel, "Efectos").value = 0.4f;
        Deslizador(m.Panel, "Musica").value = 0.7f;
        Assert.AreEqual(0.4f, AudioListener.volume, 1e-3f);
        Assert.AreEqual(0.7f, MusicaFondo.Volumen, 1e-3f);

        yield return null;
        MusicaFondo musica = MusicaFondo.Instancia;
        Assert.IsNotNull(musica);
        Assert.IsTrue(musica.Fuente.ignoreListenerVolume, "la musica no depende del volumen de efectos");
        Assert.AreEqual("tema_menu", musica.Pista.Substring(0, 9), "en el Inicio suena el tema principal");

        m.Panel.transform.Find("Fondo/Tarjeta/BotonVolver").GetComponent<Button>().onClick.Invoke();
        Assert.IsFalse(m.Abierto);
    }

    [UnityTest]
    public IEnumerator EnLaPausa_OpcionesSeAgregaYSeCierraConLaPausa()
    {
        EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity");
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        yield return null;

        PauseMenu pausa = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        Assert.IsNotNull(pausa);
        Transform p = pausa.panel.transform;
        Transform opciones = p.Find(MenuOpciones.NombreBoton);
        Assert.IsNotNull(opciones, "el boton Opciones esta en el panel de pausa");
        float yReiniciar = ((RectTransform)p.Find("BotonReiniciar")).anchoredPosition.y;
        float yOpciones = ((RectTransform)opciones).anchoredPosition.y;
        float yInicio = ((RectTransform)p.Find("BotonInicio")).anchoredPosition.y;
        Assert.Less(yOpciones, yReiniciar);
        Assert.Less(yInicio, yOpciones);

        pausa.panel.SetActive(true);
        opciones.GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(MenuOpciones.Instancia.Abierto);
        pausa.Resume();                                   // Esc: se cierra la pausa
        yield return null;
        Assert.IsFalse(MenuOpciones.Instancia.Abierto, "al cerrar la pausa tambien se cierran las opciones");
    }
}
