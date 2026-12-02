using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

// Animaciones de accion de Apofis (Blender: Apophis/unity/scripts/apophis_unity_acciones.py):
// clips cortados del FBX, controller, duraciones iguales a las de los ataques de Apofis.cs y
// AnimacionJefe eligiendo la animacion segun lo que hace el jefe.
// Ejecutar: Window > General > Test Runner > EditMode > ApofisAnimacionesTests.
public class ApofisAnimacionesTests
{
    const string RutaPrefab = "Assets/Integrante2/Prefabs/Apofis.prefab";
    static readonly string[] Acciones = { "Ondas", "Mordida", "Veneno", "Arena", "Giro" };

    static AnimatorController Controller()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ConfigurarModeloApofis.RutaController);
        if (c == null) Assert.Ignore("Falta el modelo de Apofis (Configurar modelo > Apofis).");
        return c;
    }

    static AnimatorState Estado(AnimatorController c, int capa, string nombre)
    {
        return c.layers[capa].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == nombre);
    }

    // Segundos del golpe de cada ataque (sin anuncio ni castigo), como lo ejecuta el codigo.
    static float Golpe(AtaqueBase a)
    {
        float uno = a is AtaqueProyectil p ? (p.rafagas - 1) * p.tiempoEntreRafagas
                  : a is AtaqueBarrido b ? b.alcance / b.velocidad
                  : a is AtaqueMordida m ? m.DuracionGolpe
                  : a is AtaqueArea ar ? ar.tiempoAviso + ar.duracionActiva
                  : 0f;
        return uno + a.repeticiones * (a.retrasoRepeticion + uno);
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
    public void Clips_DuranLoMismoQueLosAtaques()
    {
        AnimatorController c = Controller();
        var go = new GameObject("ApofisTiempos");
        try
        {
            Apofis a = go.AddComponent<Apofis>();
            a.Configurar();
            foreach (AnimacionJefe.AnimacionAtaque par in ConfigurarModeloApofis.Ataques)
            {
                AtaqueBase at = a.GetComponents<AtaqueBase>().First(x => x.nombre == par.ataque);
                float esperado = at.tiempoAnuncio + Golpe(at) + at.ventanaCastigo;
                float clip = ((AnimationClip)Estado(c, 0, par.estado).motion).length;
                Assert.AreEqual(esperado, clip, 0.3f, par.ataque + ": el clip cubre anuncio + golpe + castigo");
            }
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Prefab_ConectaCadaAtaqueConSuClip()
    {
        AnimatorController c = Controller();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
        var anim = prefab.GetComponentInChildren<AnimacionJefe>();
        Assert.IsNotNull(anim);
        Apofis a = prefab.GetComponent<Apofis>();
        foreach (AtaqueBase at in a.fases.SelectMany(f => f.ataques).Distinct())
        {
            string estado = anim.EstadoDe(at.nombre);
            Assert.IsNotNull(estado, at.nombre + " sin animacion");
            Assert.IsNotNull(Estado(c, 0, estado), at.nombre + ": el estado " + estado + " no existe");
        }
        Assert.Greater(a.tiempoOcultarAlMorir, ConfigurarModeloApofis.DuracionMuerte, "no desaparece antes de terminar la muerte");
        Assert.AreEqual(1f, Mathf.Abs(anim.sentidoGiro), 0.001f, "el sentido del giro se midio (+1 o -1)");
        Assert.AreEqual(((AnimationClip)Estado(c, 0, "Giro").motion).length, anim.duracionGiro, 0.01f);
    }

    // ---------------------------------------------------------------- en juego

    GameObject jefeObj;
    GameObject jugador;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        if (jefeObj != null) Object.Destroy(jefeObj);
        if (jugador != null) Object.Destroy(jugador);
        yield return null;
        yield return new ExitPlayMode();
    }

    static IEnumerator Esperar(System.Func<bool> condicion, float segundos)
    {
        float limite = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
    }

    [UnityTest]
    public IEnumerator EnJuego_CadaAtaqueReproduceSuAnimacion()
    {
        Controller();
        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };
        jugador.transform.position = new Vector3(-15f, 1f, 0f);
        jefeObj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), Vector3.zero, Quaternion.identity);
        Apofis a = jefeObj.GetComponent<Apofis>();
        a.pausaAlActivarse = 0f;
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        yield return null;
        a.Activar();
        yield return Esperar(() => a.AtaqueEnCurso != null, 5f);
        Assert.IsNotNull(a.AtaqueEnCurso, "empieza a atacar");
        string nombre = a.AtaqueEnCurso.nombre;
        yield return Esperar(() => anim.UltimoEstado == anim.EstadoDe(nombre), 2f);
        Assert.AreEqual(anim.EstadoDe(nombre), anim.UltimoEstado, "la animacion de " + nombre);
    }
}
