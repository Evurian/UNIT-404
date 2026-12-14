using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Unit404.Integrante4.Core;

// Voz de Ada (Resources/Ada/Voz, generada con Ada/voz/scripts/genera.py) y su reproduccion en juego.
// Ejecutar: Window > General > Test Runner > EditMode > VozAdaTests.
public class VozAdaTests
{
    const string Hud = "Assets/Integrante4/Prefabs/HUD.prefab";

    // Todas las frases de Ada que muestra el juego (Integrante 4).
    static IEnumerable<string> FrasesDelJuego()
    {
        for (int n = 1; n <= 4; n++)
        {
            yield return AdaDialogue.Start(n);
            yield return AdaDialogue.End(n);
            yield return AdaDialogue.CheckpointHint(n, 1);
            yield return AdaDialogue.CheckpointHint(n, 2);
        }
        yield return AdaDialogue.Start(5);                              // generica
        for (int n = 1; n <= 8; n++)
            foreach (string l in CinematicScript.Subtitles(n))
                if (VozAda.EsDeAda(l)) yield return l;
        foreach (string l in StoryScripts.Intro)
            if (VozAda.EsDeAda(l)) yield return l;

        // Niveles 5-8 (Integrante 3): por reflexion, para que esta prueba compile aunque su rama no este unida.
        System.Type d = System.Type.GetType("Unit404.Integrante3.DialogosAda, Assembly-CSharp");
        if (d == null) yield break;
        for (int n = 5; n <= 8; n++)
        {
            yield return (string)d.GetMethod("Inicio").Invoke(null, new object[] { n });
            yield return (string)d.GetMethod("Derrota").Invoke(null, new object[] { n });
            yield return (string)d.GetMethod("Fin").Invoke(null, new object[] { n });
            for (int i = 1; i <= 3; i++)
            {
                yield return (string)d.GetMethod("Pista").Invoke(null, new object[] { n, i });
                yield return (string)d.GetMethod("Jefe").Invoke(null, new object[] { n, i });
            }
        }
    }

    [Test]
    public void Clave_IgualQueAlGenerar()
    {
        Assert.AreEqual("hola mundo", VozAda.Clave("Ada:  <b>Hola</b>   Mundo "));
        Assert.AreEqual("sigamos adelante, unit-404.", VozAda.Clave("Ada: Sigamos adelante, UNIT-404."));
        Assert.AreEqual("", VozAda.Clave(null));
        Assert.IsTrue(VozAda.EsDeAda("Ada: hola"));
        Assert.IsFalse(VozAda.EsDeAda("UNIT-404 despierta en un archivo vacío."));
    }

    [Test]
    public void LeerIndice_LeeDuracionYEnvolvente()
    {
        var d = VozAda.LeerIndice("# comentario\nhola\tada_voz_99\t1.50\t0369\r\n\nmala linea\n");
        Assert.AreEqual(1, d.Count);
        VozAda.Frase f = d["hola"];
        Assert.AreEqual("ada_voz_99", f.Archivo);
        Assert.AreEqual(1.5f, f.Duracion, 1e-4f);
        Assert.AreEqual(0f, f.Nivel(0f), 1e-4f);
        Assert.AreEqual(1f, f.Nivel(3.5f / VozAda.EnvolventePorSegundo), 1e-4f);
        Assert.AreEqual(0f, f.Nivel(10f), 1e-4f, "despues del final, silencio");
    }

    [Test]
    public void CadaFraseDeAdaDelJuego_TieneSuVoz()
    {
        var faltan = new List<string>();
        int n = 0;
        foreach (string l in FrasesDelJuego())
        {
            n++;
            VozAda.Frase f = VozAda.Buscar(l);
            if (f == null) { faltan.Add(l); continue; }
            var clip = Resources.Load<AudioClip>(VozAda.Carpeta + "/" + f.Archivo);
            Assert.IsNotNull(clip, "falta el audio " + f.Archivo);
            Assert.GreaterOrEqual(clip.length + 0.05f, f.Duracion, f.Archivo + ": el audio dura lo que dice el indice");
            Assert.Greater(f.Envolvente.Length, 0);
        }
        Assert.Greater(n, 60, "incluye las frases de los niveles 5-8");
        Assert.IsEmpty(faltan, "frases sin voz (regenerar con Ada/voz/scripts/genera.py):\n" + string.Join("\n", faltan));
    }

    [Test]
    public void LasFrasesDeCinematica_CabenEnSuSubtitulo()
    {
        float porLinea = (CinematicScript.Duration - 3f) / 3f;           // como CinematicScript.SubtitleIndex
        for (int n = 1; n <= 8; n++)
        {
            string[] ls = CinematicScript.Subtitles(n);
            for (int i = 0; i < ls.Length - 1; i++)                         // la ultima puede seguir hasta el final
            {
                VozAda.Frase f = VozAda.Buscar(ls[i]);
                if (f != null) Assert.LessOrEqual(f.Duracion, porLinea, "nivel " + n + ": " + ls[i]);
            }
        }
    }

    // En juego: cuando un texto (el panel del HUD o un subtitulo) pasa a una frase de Ada, suena su voz y la
    // boca del retrato sigue el volumen.
    [UnityTest]
    public IEnumerator EnJuego_ElTextoDeAdaSuenaYLaBocaSigueLaVoz()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Hud);
        if (prefab == null) Assert.Ignore("Falta " + Hud);
        PrefabUtility.InstantiatePrefab(prefab);
        yield return new EnterPlayMode();
        yield return null;

        VozAda voz = VozAda.Instancia;
        Assert.IsNotNull(voz, "VozAda se crea sola al cargar");
        voz.enabled = false;
        var ada = Object.FindAnyObjectByType<AnimacionAda>();
        Assert.IsNotNull(ada);
        ada.enabled = false;

        // HUD: la linea de una terminal.
        string pista = AdaDialogue.CheckpointHint(1, 2);
        ada.Mensaje.text = pista;
        voz.Revisar();
        Assert.IsNotNull(voz.Actual, "dice la pista");
        Assert.AreEqual(VozAda.Buscar(pista).Archivo, voz.Actual.Archivo);
        Assert.AreEqual(voz.Actual.Archivo, voz.Fuente.clip.name);

        ada.Avanzar(0.02f);
        Assert.IsTrue(ada.ConVoz);
        bool boca = false;
        for (float t = 0; t < voz.Actual.Duracion; t += 0.05f)
        {
            ada.Avanzar(0.05f);
            if (ada.EstadoActual == AnimacionAda.Estado.BocaA || ada.EstadoActual == AnimacionAda.Estado.BocaB) boca = true;
        }
        Assert.IsTrue(boca, "mueve la boca con la voz");
        for (int i = 0; i < 10; i++) ada.Avanzar(0.05f);
        Assert.IsFalse(ada.Hablando, "se calla cuando termina el audio");

        // Subtitulo de una cinematica creado despues de cargar la escena.
        var go = new GameObject("Subtitulo", typeof(RectTransform));
        go.transform.SetParent(ada.GetComponentInParent<Canvas>().transform, false);
        var sub = go.AddComponent<TextMeshProUGUI>();
        voz.BuscarTextos();
        string linea = CinematicScript.Subtitles(2)[2];
        sub.text = linea;
        voz.Revisar();
        Assert.AreEqual(VozAda.Buscar(linea).Archivo, voz.Actual.Archivo, "dice el subtitulo");

        // Un texto que no es de Ada no cambia la voz.
        sub.text = "UNIT-404 despierta en un archivo vacío.";
        voz.Revisar();
        Assert.AreEqual(VozAda.Buscar(linea).Archivo, voz.Actual.Archivo);

        yield return new ExitPlayMode();
    }
}
