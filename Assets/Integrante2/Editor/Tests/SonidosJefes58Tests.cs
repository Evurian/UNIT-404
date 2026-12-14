using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Jefe58 = Unit404.Integrante3.Jefes.JefeBase;

// Jefes 5-8: cada accion que anima un jefe del Integrante 3 tiene su sonido, los avisos de su JefeBase tambien,
// y en la pelea su musica entra, cruza a las fases 2 y 3 sincronizada y se va al vencerlo.
public class SonidosJefes58Tests
{
    const string Carpeta = "Assets/Integrante3/Jefes/Scripts/";
    static readonly string[] Quietos = { "Reposo", "Vuelo_Idle", "Idle", "Correr", "Ataque", "Muerte" };

    [TestCase("camazotz", "JefeCamazotz.cs")]
    [TestCase("tezcatlipoca", "JefeTezcatlipoca.cs")]
    [TestCase("supay", "JefeSupay.cs")]
    [TestCase("olvido", "JefeOlvido.cs")]
    public void CadaAccionQueAnima_TieneSuSonido(string jefe, string archivo)
    {
        string codigo = File.ReadAllText(Carpeta + archivo);
        int n = 0;
        foreach (Match m in Regex.Matches(codigo, "Animar\\(\"(\\w+)\""))
        {
            string accion = m.Groups[1].Value;
            if (System.Array.IndexOf(Quietos, accion) >= 0) continue;
            n++;
            Assert.IsNotNull(SonidosI2.Clip(jefe + "_" + SonidosJefes58.Clave(accion)), jefe + ": falta el sonido de " + accion);
        }
        Assert.Greater(n, 2);
        foreach (string comun in new[] { "inicio", "dano", "fase2", "fase3", "toque", "muerte" })
            Assert.IsNotNull(SonidosI2.Clip(jefe + "_" + comun), jefe + "_" + comun);
        if (codigo.Contains("Proyectil(")) Assert.IsNotNull(SonidosI2.Clip(jefe + "_proyectil"), jefe + "_proyectil");
        if (codigo.Contains("Peligro(")) Assert.IsNotNull(SonidosI2.Clip(jefe + "_peligro_golpe"), jefe + "_peligro_golpe");
        if (codigo.Contains("Empujar(")) Assert.IsNotNull(SonidosI2.Clip(jefe + "_empuje"), jefe + "_empuje");
        if (codigo.Contains("Invocar(")) Assert.IsNotNull(SonidosI2.Clip(jefe + "_invocar"), jefe + "_invocar");
    }

    [Test]
    public void LasFormasDeElOlvido_SuenanComoSuGuardianEnTinta()
    {
        foreach (string a in new[] { "Chorro", "Veneno", "Coz", "Tajo", "Hachazo", "Embestida", "Picada", "Chillido", "RayoHumo", "Llamarada" })
            Assert.IsNotNull(SonidosI2.Clip("olvido_" + SonidosJefes58.Clave(a)), a);
    }

    [Test]
    public void CadaJefe_TieneSusTresPistasDelMismoLargo()
    {
        foreach (string j in new[] { "camazotz", "tezcatlipoca", "supay", "olvido" })
        {
            AudioClip a = SonidosI2.Clip(j + "_musica"), b = SonidosI2.Clip(j + "_musica_fase2"), c = SonidosI2.Clip(j + "_musica_fase3");
            Assert.IsNotNull(a, j); Assert.IsNotNull(b, j); Assert.IsNotNull(c, j);
            Assert.AreEqual(a.samples, b.samples, j + ": fases 1 y 2 del mismo largo");
            Assert.AreEqual(a.samples, c.samples, j + ": fases 1 y 3 del mismo largo");
            Assert.Greater(a.length, 30f);
        }
    }

    [TestCase("_avisoempuje", "avisoempuje")]
    [TestCase("RayoHumo", "rayohumo")]
    [TestCase("Lanzar_Paginas", "lanzar_paginas")]
    [TestCase("ColocarEspejo", "colocarespejo")]
    [TestCase("Transformación", "transformacion")]
    public void Clave_DeUnaAccion(string accion, string clave) => Assert.AreEqual(clave, SonidosJefes58.Clave(accion));
}

// Un jefe 5-8 minimo (la base del Integrante 3 sin modelo ni escenario) que lanza una llamarada por turno.
public class JefeSupayDePrueba : Jefe58
{
    protected override string Prefijo => "SPY_";
    protected override IEnumerator Turno(int fase)
    {
        Animar("Llamarada");
        yield return Esperar(5f);
    }
}

public class SonidosJefes58JuegoTests
{
    GameObject jugador, objeto;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(0f, 1f, 0f);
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

    static IEnumerator Segundos(float s)
    {
        float fin = Time.time + s;
        while (Time.time < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator EnLaPelea_SuenaCadaAccionYLaMusicaPasaPorLasTresFases()
    {
        objeto = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objeto.transform.position = new Vector3(5f, 1f, 0f);
        var j = objeto.AddComponent<JefeSupayDePrueba>();
        j.arenaInicioX = -50f; j.arenaFinX = 50f;
        yield return Segundos(0.3f);

        Assert.IsTrue(j.Activo, "el jugador esta en la arena");
        var a = objeto.GetComponent<AudioJefe58>();
        Assert.IsNotNull(a, "el primer aviso del jefe le pone su audio");
        Assert.AreEqual("supay", a.Nombre);
        Assert.AreEqual("supay_llamarada", a.UltimoSonido, "suena la accion que anima");
        Assert.IsTrue(a.Musica.Sonando);
        Assert.IsTrue(a.Musica.FuenteFase1.isPlaying);
        Assert.IsTrue(a.Musica.FuenteFase3.isPlaying, "las tres pistas suenan juntas desde el principio");

        j.DanoDirecto(j.vidaMaxima * 0.4f);                   // a la fase 2
        yield return null;
        Assert.AreEqual(2, j.Fase);
        Assert.AreEqual("supay_fase2", a.UltimoSonido);
        Assert.IsTrue(a.Musica.EnFase2);
        Assert.IsFalse(a.Musica.EnFase3);

        j.DanoDirecto(j.vidaMaxima * 0.3f);                   // a la fase 3
        yield return Segundos(3f);
        Assert.IsTrue(a.Musica.EnFase3);
        Assert.Greater(a.Musica.FuenteFase3.volume, 0.3f, "cruza a la pista de la fase 3");
        Assert.Less(a.Musica.FuenteFase1.volume + a.Musica.FuenteFase2.volume, 0.02f);
        Assert.Less(Mathf.Abs(a.Musica.FuenteFase1.timeSamples - a.Musica.FuenteFase3.timeSamples), 4096, "siguen sincronizadas");

        j.DanoDirecto(j.vidaMaxima);                          // vencido
        yield return null;
        Assert.IsTrue(j.Derrotado);
        Assert.AreEqual("supay_muerte", a.UltimoSonido);
        Assert.IsFalse(a.Musica.Sonando, "la musica se va al vencerlo");
    }
}
