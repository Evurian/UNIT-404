using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

// Chiyou en el nivel 4 (3D): entre ataques camina hacia el jugador (PersecucionJefe) con el clip
// Caminar; se para a distancia de golpe, no sale de la arena y en 2.5D sigue quieto.
// Ejecutar: Window > General > Test Runner > EditMode > ChiyouPersecucionTests.
public class ChiyouPersecucionTests
{
    const string RutaPrefab = "Assets/Integrante2/Prefabs/Chiyou.prefab";

    [Test]
    public void Prefab_TienePersecucionAVelocidadDelClip()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
        Assert.IsNotNull(prefab, "falta el prefab de Chiyou");
        var p = prefab.GetComponent<PersecucionJefe>();
        Assert.IsNotNull(p, "Chiyou persigue al jugador en 3D");
        Assert.AreEqual(ConfigurarModeloChiyou.VelocidadCaminar, p.velocidad, 0.01f, "los pies del clip no patinan");
        Assert.Less(p.limitesX.x, 0f);
        Assert.Greater(p.limitesX.y, 0f);
    }

    [Test]
    public void Controller_CaminarEnBucleSinVueltaAlIdle()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ConfigurarModeloChiyou.RutaController);
        if (c == null) Assert.Ignore("Falta el modelo de Chiyou (Configurar modelo > Chiyou).");
        AnimatorState e = c.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == AnimacionJefe.EstadoCaminar);
        Assert.IsNotNull(e, "estado Caminar");
        var clip = (AnimationClip)e.motion;
        Assert.IsTrue(clip.isLooping, "Caminar va en bucle");
        Assert.AreEqual((519 - 491) / 24f, clip.length, 0.05f);
        Assert.AreEqual(0, e.transitions.Length, "sigue caminando hasta que AnimacionJefe pida otro estado");
    }

    // ---------------------------------------------------------------- en juego

    GameObject jefeObj, jugador, ajustes;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        foreach (GameObject g in new[] { jefeObj, jugador, ajustes }) if (g != null) Object.Destroy(g);
        yield return null;
        yield return new ExitPlayMode();
    }

    IEnumerator Montar(FlightMode modo, Vector3 posJugador, float pausaInicial)
    {
        ajustes = new GameObject("LevelSettingsPrueba");
        ajustes.AddComponent<LevelSettings>().mode = modo;
        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };
        jugador.transform.position = posJugador;
        jefeObj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), new Vector3(0f, 3.5f, 0f), Quaternion.identity);
        jefeObj.GetComponent<Chiyou>().pausaAlActivarse = pausaInicial;
        yield return null;
        jefeObj.GetComponent<Chiyou>().Activar();
    }

    static IEnumerator Durante(float segundos, System.Action cadaCuadro)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) { cadaCuadro(); yield return null; }
    }

    [UnityTest]
    public IEnumerator EnJuego_3D_CaminaHaciaElJugadorConSuClip()
    {
        // Jugador volando a la izquierda: el jefe se voltea (ya mira a la izquierda) y camina por el suelo.
        yield return Montar(FlightMode.Mode3D, new Vector3(-16f, 9f, 0f), 2f);
        Chiyou ch = jefeObj.GetComponent<Chiyou>();
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        bool vioCaminar = false;
        float yInicial = ch.Posicion.y;
        yield return Durante(2.5f, () => vioCaminar |= anim.UltimoEstado == AnimacionJefe.EstadoCaminar);
        Assert.IsTrue(vioCaminar, "reproduce Caminar mientras se acerca");
        Assert.Less(ch.Posicion.x, -2f, "avanza hacia el jugador");
        Assert.AreEqual(yInicial, ch.Posicion.y, 0.01f, "no sube aunque el jugador vuele");
    }

    [UnityTest]
    public IEnumerator EnJuego_3D_SeParaADistanciaDeGolpe()
    {
        yield return Montar(FlightMode.Mode3D, new Vector3(-14f, 1f, 0f), 1f);
        Chiyou ch = jefeObj.GetComponent<Chiyou>();
        PersecucionJefe p = jefeObj.GetComponent<PersecucionJefe>();
        p.velocidad = 8f;                  // para que llegue antes del primer ataque
        p.aceleracion = 40f;
        float minimo = float.MaxValue;
        yield return Durante(3f, () =>
        {
            Vector3 d = jugador.transform.position - ch.Posicion;
            d.y = 0f;
            if (ch.Estado == EstadoJefe.Esperando) minimo = Mathf.Min(minimo, d.magnitude);
        });
        Assert.AreEqual(p.distanciaDeGolpe, minimo, 0.5f, "se para a la distancia de golpe, sin pasarse");
    }

    [UnityTest]
    public IEnumerator EnJuego_3D_NoSaleDeLaArena()
    {
        yield return Montar(FlightMode.Mode3D, new Vector3(-80f, 1f, 30f), 3f);
        Chiyou ch = jefeObj.GetComponent<Chiyou>();
        PersecucionJefe p = jefeObj.GetComponent<PersecucionJefe>();
        p.velocidad = 30f;
        p.aceleracion = 200f;
        float minX = 0f, maxZ = 0f;
        yield return Durante(2.5f, () =>
        {
            if (ch.Estado != EstadoJefe.Esperando) return;    // la embestida si puede salir un momento
            minX = Mathf.Min(minX, ch.Posicion.x);
            maxZ = Mathf.Max(maxZ, ch.Posicion.z);
        });
        Assert.AreEqual(p.limitesX.x, minX, 0.3f, "llega al borde de la arena y no lo pasa");
        Assert.AreEqual(p.limitesZ.y, maxZ, 0.3f);
    }

    [UnityTest]
    public IEnumerator EnJuego_2_5D_NoCamina()
    {
        yield return Montar(FlightMode.Mode2_5D, new Vector3(-16f, 1f, 0f), 2f);
        Chiyou ch = jefeObj.GetComponent<Chiyou>();
        Vector3 inicio = ch.Posicion;
        yield return Durante(1.5f, () => { });
        Assert.AreEqual(inicio.x, ch.Posicion.x, 0.01f, "en 2.5D espera quieto como siempre");
        Assert.AreNotEqual(AnimacionJefe.EstadoCaminar, jefeObj.GetComponentInChildren<AnimacionJefe>().UltimoEstado);
    }
}
