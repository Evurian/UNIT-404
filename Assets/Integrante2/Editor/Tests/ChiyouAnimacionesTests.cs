using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

// Animaciones de accion de Chiyou con el hacha (Blender: Chiyou/unity/scripts/chiyou_unity_acciones.py):
// clips cortados del FBX, controller, duraciones iguales a las de los golpes de Chiyou.cs y AnimacionJefe
// animando cada golpe de las combinaciones (no la combinacion entera).
// Ejecutar: Window > General > Test Runner > EditMode > ChiyouAnimacionesTests.
public class ChiyouAnimacionesTests
{
    const string RutaPrefab = "Assets/Integrante2/Prefabs/Chiyou.prefab";
    static readonly string[] Acciones = { "Embestida", "Hachazo", "Tajo", "Giro", "Quebrado" };

    static AnimatorController Controller()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ConfigurarModeloChiyou.RutaController);
        if (c == null) Assert.Ignore("Falta el modelo de Chiyou (Configurar modelo > Chiyou).");
        return c;
    }

    static AnimatorState Estado(AnimatorController c, int capa, string nombre)
    {
        return c.layers[capa].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == nombre);
    }

    // Segundos de cada golpe despues del anuncio, como lo ejecuta el codigo (dentro de una combinacion
    // no hay castigo por golpe: llega al terminar la combinacion).
    static float Golpe(AtaqueBase a)
    {
        return a is AtaqueCarga c ? c.distanciaMaxima / c.velocidad + (c.volverAlOrigen ? c.distanciaMaxima / c.velocidadRegreso : 0f)
             : a is AtaqueBarrido b ? b.alcance / b.velocidad
             : a is AtaqueArea ar ? ar.tiempoAviso + ar.duracionActiva
             : 0f;
    }

    [Test]
    public void Controller_TieneLasAccionesYVuelvenAlIdle()
    {
        AnimatorController c = Controller();
        Assert.AreEqual("Idle", c.layers[0].stateMachine.defaultState.name);
        foreach (string accion in Acciones)
        {
            AnimatorState e = Estado(c, 0, accion);
            Assert.IsNotNull(e, "falta el estado " + accion);
            Assert.IsNotNull(e.motion, accion + " sin clip");
            Assert.IsTrue(e.transitions.Any(t => t.destinationState.name == "Idle" && t.hasExitTime),
                          accion + " vuelve al Idle al terminar");
        }
        Assert.AreEqual(0, Estado(c, 0, "Muerte").transitions.Length, "la muerte se queda en su ultima pose");
        int capa = System.Array.FindIndex(c.layers, l => l.name == AnimacionJefe.CapaGolpe);
        Assert.Greater(capa, 0, "capa del golpe recibido");
        Assert.IsNotNull(Estado(c, capa, "Golpe"));
    }

    [Test]
    public void Clips_DuranLoMismoQueLosGolpes()
    {
        AnimatorController c = Controller();
        var go = new GameObject("ChiyouTiempos");
        try
        {
            Chiyou ch = go.AddComponent<Chiyou>();
            ch.Configurar();
            foreach (AnimacionJefe.AnimacionAtaque par in ConfigurarModeloChiyou.Ataques)
            {
                AtaqueBase at = ch.GetComponents<AtaqueBase>().First(x => x.nombre == par.ataque);
                float esperado = at.tiempoAnuncio + Golpe(at);
                float clip = ((AnimationClip)Estado(c, 0, par.estado).motion).length;
                Assert.AreEqual(esperado, clip, 0.3f, par.ataque + ": el clip cubre anuncio + golpe");
            }
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Prefab_CadaGolpeDeLasCombinacionesTieneSuClip()
    {
        AnimatorController c = Controller();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
        var anim = prefab.GetComponentInChildren<AnimacionJefe>();
        Assert.IsNotNull(anim);
        Chiyou ch = prefab.GetComponent<Chiyou>();
        var golpes = ch.fases.SelectMany(f => f.ataques).OfType<AtaqueCombinacion>().SelectMany(x => x.golpes).Distinct().ToArray();
        Assert.AreEqual(3, golpes.Length, "embestida, hachazo y tajo");
        foreach (AtaqueBase g in golpes)
        {
            string estado = anim.EstadoDe(g.nombre);
            Assert.IsNotNull(estado, g.nombre + " sin animacion");
            Assert.IsNotNull(Estado(c, 0, estado), g.nombre + ": el estado " + estado + " no existe");
        }
        Assert.Greater(ch.tiempoOcultarAlMorir, ConfigurarModeloChiyou.DuracionMuerte, "no desaparece antes de terminar la muerte");
        Assert.AreEqual(1f, Mathf.Abs(anim.sentidoGiro), 0.001f, "el sentido del giro se midio (+1 o -1)");
        Assert.AreEqual(((AnimationClip)Estado(c, 0, "Giro").motion).length, anim.duracionGiro, 0.01f);
        Assert.AreEqual(((AnimationClip)Estado(c, 0, "Quebrado").motion).length, ch.tiempoQuebrado, 0.05f,
                        "el clip Quebrado dura lo mismo que el quebrado");
        Assert.IsTrue(ch.usaPostura, "el prefab tiene la postura");
    }

    // ---------------------------------------------------------------- en juego

    GameObject jefeObj;
    GameObject jugador;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();                 // mismo paso de juego con o sin foco en la ventana
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        if (jefeObj != null) Object.Destroy(jefeObj);
        if (jugador != null) Object.Destroy(jugador);
        yield return null;
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    static IEnumerator Esperar(System.Func<bool> condicion, float segundos)
    {
        float limite = Time.time + segundos;                 // tiempo de juego (TiempoDePrueba)
        while (!condicion() && Time.time < limite) yield return null;
    }

    [UnityTest]
    public IEnumerator EnJuego_CadaGolpeDeLaCombinacionReproduceSuAnimacion()
    {
        Controller();
        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };
        jugador.transform.position = new Vector3(-15f, 1f, 0f);
        jefeObj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), new Vector3(0f, 3.5f, 0f), Quaternion.identity);
        Chiyou ch = jefeObj.GetComponent<Chiyou>();
        ch.pausaAlActivarse = 0f;
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        yield return null;
        ch.Activar();

        yield return Esperar(() => ch.AtaqueEnCurso is AtaqueCombinacion, 5f);
        var combo = ch.AtaqueEnCurso as AtaqueCombinacion;
        Assert.IsNotNull(combo, "empieza una combinacion");

        // Los dos primeros golpes: cada uno con su clip, en orden.
        var vistos = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            AtaqueBase g = combo.golpes[i];
            yield return Esperar(() => combo.GolpeEnCurso == g, 6f);
            Assert.AreEqual(g, combo.GolpeEnCurso, "llega el golpe " + g.nombre);
            yield return Esperar(() => anim.UltimoEstado == anim.EstadoDe(g.nombre), 1f);
            Assert.AreEqual(anim.EstadoDe(g.nombre), anim.UltimoEstado, "la animacion de " + g.nombre);
            vistos.Add(anim.UltimoEstado);
        }
        Assert.AreEqual(2, vistos.Count);
    }
}
