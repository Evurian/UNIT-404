using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Musica de jefe: cada jefe de los niveles 1-4 tiene sus dos pistas en bucle (fase 1 y fase 2)
// del mismo largo; en la pelea entra con fundido, cruza a la fase 2 sin desincronizarse
// y se va al vencerlo o al reaparecer el jugador.
public class MusicaJefeTests
{
    static readonly string[] Jefes = { "tiamat", "apofis", "cronos", "chiyou" };

    [Test]
    public void CadaJefe_TieneSusDosPistasDelMismoLargo()
    {
        foreach (string j in Jefes)
        {
            AudioClip a = SonidosI2.Clip(j + "_musica");
            AudioClip b = SonidosI2.Clip(j + "_musica_fase2");
            Assert.IsNotNull(a, j + "_musica");
            Assert.IsNotNull(b, j + "_musica_fase2");
            Assert.AreEqual(a.samples, b.samples, j + ": las dos fases deben durar lo mismo para ir sincronizadas");
            Assert.AreEqual(a.frequency, b.frequency);
            Assert.Greater(a.length, 30f, j + ": bucle de al menos 30 s");
        }
    }
}

public class MusicaJefeJuegoTests
{
    GameObject jugador;
    GameObject objeto;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-12f, 1f, 0f);
        new GameObject("Oyente").AddComponent<AudioListener>();
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (objeto != null) Object.Destroy(objeto);
        Object.Destroy(jugador);
        yield return null;
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    T Crear<T>() where T : JefeBase
    {
        objeto = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objeto.name = typeof(T).Name + "Prueba";
        objeto.transform.position = new Vector3(0f, 3.5f, 0f);
        objeto.transform.localScale = new Vector3(3f, 3.5f, 3f);
        objeto.AddComponent<AudioSource>();
        T j = objeto.AddComponent<T>();
        j.pausaAlActivarse = 0f;
        foreach (AtaqueBase a in objeto.GetComponents<AtaqueBase>()) a.enabled = false;
        return j;
    }

    static IEnumerator Segundos(float s)
    {
        float fin = Time.time + s;
        while (Time.time < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator EnLaPelea_EntraCruzaALaFase2YSeVaAlVencerlo()
    {
        Chiyou c = Crear<Chiyou>();
        yield return null;
        MusicaJefe m = c.Musica;
        Assert.IsNotNull(m, "el jefe crea su musica");
        Assert.AreEqual("chiyou_musica", m.FuenteFase1.clip.name);
        Assert.AreEqual("chiyou_musica_fase2", m.FuenteFase2.clip.name);
        Assert.IsNull(m.transform.parent, "vive fuera del jefe (el fundido sigue al ocultarlo)");
        Assert.IsFalse(m.Sonando, "antes de la pelea no suena");

        c.Activar();
        yield return Segundos(2.6f);
        Assert.IsTrue(m.Sonando);
        Assert.IsTrue(m.FuenteFase1.isPlaying && m.FuenteFase2.isPlaying, "las dos pistas corren juntas");
        Assert.AreEqual(m.volumen, m.FuenteFase1.volume, 0.02f, "fase 1: entra con fundido hasta su volumen");
        Assert.AreEqual(0f, m.FuenteFase2.volume, 0.01f);

        Assert.Greater(c.fases.Length, 1, "Chiyou tiene fase 2");
        c.usaPostura = false;   // un golpe tan grande lo quebraria y el cambio de fase esperaria al quebranto
        c.TakeDamage(c.vidaMaxima * (1f - c.fases[1].empiezaConVida) + 1f);
        yield return Segundos(4f);
        Assert.GreaterOrEqual(c.FaseActual, 1);
        Assert.IsTrue(m.EnFase2);
        Assert.AreEqual(1f, m.Mezcla, 0.01f, "cruzo a la pista de fase 2");
        Assert.AreEqual(m.volumen, m.FuenteFase2.volume, 0.02f);
        Assert.Less(Mathf.Abs(m.FuenteFase1.timeSamples - m.FuenteFase2.timeSamples), 4096, "siguen sincronizadas");

        c.TakeDamage(c.vidaMaxima * 2f);
        yield return Segundos(3f);
        Assert.AreEqual(EstadoJefe.Derrotado, c.Estado);
        Assert.IsFalse(m.Sonando, "al vencerlo la musica se va");
        Assert.AreEqual(0f, m.VolumenActual, 0.01f);

        Object.Destroy(objeto);
        yield return null;
        yield return null;
        Assert.IsTrue(m == null, "al destruir al jefe se borra su musica");
    }

    [UnityTest]
    public IEnumerator AlReaparecerElJugador_SeCallaYVuelveALaFase1()
    {
        Tiamat t = Crear<Tiamat>();
        yield return null;
        t.Activar();
        yield return Segundos(0.5f);
        Assert.IsTrue(t.Musica.Sonando);
        t.Musica.Fase2(true);
        t.Reiniciar();
        Assert.IsFalse(t.Musica.Sonando);
        Assert.IsFalse(t.Musica.EnFase2, "la proxima pelea empieza otra vez en fase 1");
    }
}
