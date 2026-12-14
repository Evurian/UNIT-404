using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Unit404.Integrante4.Core;

// Musica de fondo: cada escena del juego tiene su pista (tema del menu por cultura alcanzada, transiciones,
// niveles y creditos), las pistas existen y se importan en streaming sin normalizar, y en juego cambia con
// fundido, se calla con la musica de un jefe y vuelve despues.
public class MusicaFondoTests
{
    [Test]
    public void CadaEscenaDelJuego_TieneSuPista()
    {
        foreach (string escena in SceneFlow.BuildOrder)
        {
            string p = MusicaFondo.PistaPara(escena, 0);
            if (escena == SceneFlow.Loading) { Assert.IsNull(p, "la carga sigue con lo que sonaba"); continue; }
            Assert.IsNotEmpty(p, escena + " no tiene musica");
            Assert.IsNotNull(Resources.Load<AudioClip>(MusicaFondo.Carpeta + "/" + p), escena + ": falta " + p);
        }
    }

    [TestCase("Inicio", 0, "tema_menu_0")]
    [TestCase("Inicio", 3, "tema_menu_4")]
    [TestCase("Inicio", 8, "tema_menu_8")]
    [TestCase("Mapa", 1, "tema_menu_2")]
    [TestCase("Introduccion", 5, "tema_menu_0")]
    [TestCase("Transicion5_Mayas", 0, "tema_menu_5")]
    [TestCase("Nivel7_Incas", 0, "nivel_7")]
    [TestCase("Creditos", 0, "tema_creditos")]
    [TestCase("Cierre", 0, "tema_creditos")]
    [TestCase("Test_Integrante2", 0, "")]
    public void PistaPara_EligeSegunEscenaYProgreso(string escena, int ultimo, string esperada)
    {
        Assert.AreEqual(esperada, MusicaFondo.PistaPara(escena, ultimo));
    }

    [Test]
    public void LasDieciochoPistas_SonBuclesLargosEnStreaming()
    {
        string[] nombres = new string[18];
        for (int i = 0; i <= 8; i++) nombres[i] = "tema_menu_" + i;
        nombres[9] = "tema_creditos";
        for (int n = 1; n <= 8; n++) nombres[9 + n] = "nivel_" + n;
        foreach (string n in nombres)
        {
            string ruta = "Assets/Integrante2/Resources/" + MusicaFondo.Carpeta + "/" + n + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
            Assert.IsNotNull(clip, ruta);
            Assert.Greater(clip.length, 35f, n + ": bucle de al menos 35 s");
            Assert.AreEqual(1, clip.channels, n);
            var imp = (AudioImporter)AssetImporter.GetAtPath(ruta);
            Assert.AreEqual(AudioClipLoadType.Streaming, imp.defaultSampleSettings.loadType, n + ": streaming");
            Assert.AreEqual(AudioCompressionFormat.Vorbis, imp.defaultSampleSettings.compressionFormat, n);
            SerializedProperty norm = new SerializedObject(imp).FindProperty("m_Normalize");
            if (norm != null) Assert.IsFalse(norm.boolValue, n + ": sin normalizar, para respetar el volumen de la mezcla");
        }
    }
}

public class MusicaFondoJuegoTests
{
    [UnitySetUp]
    public IEnumerator Preparar()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
            UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        new GameObject("Oyente").AddComponent<AudioListener>();
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    static IEnumerator Segundos(float s)
    {
        float fin = Time.unscaledTime + s;
        while (Time.unscaledTime < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator SuenaCambiaConFundidoYSeCallaConElJefe()
    {
        MusicaFondo m = MusicaFondo.Asegurar();
        Assert.AreEqual("", m.Pista, "una escena de prueba no lleva musica");

        m.Poner("nivel_1");
        yield return Segundos(2.5f);
        Assert.IsTrue(m.Fuente.isPlaying);
        Assert.AreEqual(m.volumen * MusicaFondo.Volumen, m.Fuente.volume, 0.02f, "entra con fundido hasta su volumen");

        m.Poner(MusicaFondo.PistaPara("Creditos", 0));
        AudioSource sale = m.FuenteAnterior;
        yield return Segundos(0.6f);
        Assert.Greater(sale.volume, 0f, "la anterior se apaga con fundido, sin cortar");
        Assert.Greater(m.Fuente.volume, 0f);
        yield return Segundos(2f);
        Assert.IsFalse(sale.isPlaying, "la anterior se detiene al terminar el fundido");
        Assert.AreEqual("tema_creditos", m.Fuente.clip.name);

        m.Poner(null);
        Assert.AreEqual("tema_creditos", m.Pista, "null (pantalla de carga) sigue con la misma");

        MusicaJefe jefe = MusicaJefe.Crear(null, "Prueba", SonidosI2.Clip("tiamat_musica"), null, 0.4f);
        jefe.Sonar(true);
        yield return Segundos(1.5f);
        Assert.IsTrue(MusicaJefe.AlgunaSonando);
        Assert.Less(m.Fuente.volume, 0.01f, "con la musica del jefe, el fondo se calla");

        jefe.Sonar(false);
        yield return Segundos(2.5f);
        Assert.IsFalse(MusicaJefe.AlgunaSonando);
        Assert.AreEqual(m.volumen * MusicaFondo.Volumen, m.Fuente.volume, 0.02f, "al terminar la pelea vuelve");
        Object.Destroy(jefe.gameObject);
        m.Poner("");
    }
}
