using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

// Animaciones de accion de Tiamat (Blender: Tiamat/unity/scripts/tiamat_unity_acciones.py):
// clips cortados del FBX, controller (acciones que vuelven al Idle, golpe aditivo, muerte final)
// y AnimacionJefe eligiendo la animacion segun lo que hace el jefe.
// Ejecutar: Window > General > Test Runner > EditMode > TiamatAnimacionesTests.
public class TiamatAnimacionesTests
{
    const string RutaPrefab = "Assets/Integrante2/Prefabs/Tiamat.prefab";

    static AnimatorController Controller()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ConfigurarModeloTiamat.RutaController);
        if (c == null) Assert.Ignore("Falta el modelo de Tiamat (Configurar modelo > Tiamat).");
        return c;
    }

    static AnimatorState Estado(AnimatorController c, int capa, string nombre)
    {
        return c.layers[capa].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == nombre);
    }

    [Test]
    public void Controller_TieneLasAccionesYVuelvenAlIdle()
    {
        AnimatorController c = Controller();
        Assert.AreEqual("Idle", c.layers[0].stateMachine.defaultState.name, "el Idle es el estado por defecto");
        Assert.IsTrue(((AnimationClip)Estado(c, 0, "Idle").motion).isLooping, "el Idle va en bucle");

        foreach (string accion in new[] { "Chorro", "Coletazo", "Esferas", "Giro" })
        {
            AnimatorState e = Estado(c, 0, accion);
            Assert.IsNotNull(e, "falta el estado " + accion);
            Assert.IsNotNull(e.motion, accion + " sin clip");
            Assert.IsTrue(e.transitions.Any(t => t.destinationState.name == "Idle" && t.hasExitTime),
                          accion + " vuelve al Idle al terminar");
        }

        AnimatorState muerte = Estado(c, 0, "Muerte");
        Assert.IsNotNull(muerte);
        Assert.AreEqual(0, muerte.transitions.Length, "la muerte se queda en su ultima pose");

        int capa = System.Array.FindIndex(c.layers, l => l.name == AnimacionJefe.CapaGolpe);
        Assert.Greater(capa, 0, "capa del golpe recibido");
        Assert.AreEqual(AnimatorLayerBlendingMode.Additive, c.layers[capa].blendingMode, "el golpe se suma a lo que este haciendo");
        Assert.IsNotNull(Estado(c, capa, "Golpe"));
    }

    [Test]
    public void Clips_DuranLoMismoQueLosAtaques()
    {
        AnimatorController c = Controller();
        var go = new GameObject("TiamatTiempos");
        try
        {
            Tiamat t = go.AddComponent<Tiamat>();
            t.Configurar();
            foreach (AnimacionJefe.AnimacionAtaque par in ConfigurarModeloTiamat.Ataques)
            {
                AtaqueBase a = t.GetComponents<AtaqueBase>().First(x => x.nombre == par.ataque);
                float golpe = a is AtaqueProyectil p ? (p.rafagas - 1) * p.tiempoEntreRafagas
                            : a is AtaqueBarrido b ? b.alcance / b.velocidad : 0f;
                float esperado = a.tiempoAnuncio + golpe + a.ventanaCastigo;
                float clip = ((AnimationClip)Estado(c, 0, par.estado).motion).length;
                Assert.AreEqual(esperado, clip, 0.6f, par.ataque + ": el clip cubre anuncio + golpe + castigo");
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
        foreach (string ataque in new[] { "Chorro de agua", "Coletazo", "Esferas de agua" })
        {
            string estado = anim.EstadoDe(ataque);
            Assert.IsNotNull(estado, ataque + " sin animacion");
            Assert.IsNotNull(Estado(c, 0, estado), ataque + ": el estado " + estado + " no existe");
        }
        Assert.Greater(prefab.GetComponent<Tiamat>().tiempoOcultarAlMorir, ConfigurarModeloTiamat.DuracionMuerte,
                       "no desaparece antes de terminar la muerte");
        Assert.AreEqual(1f, Mathf.Abs(anim.sentidoGiro), 0.001f, "el sentido del giro se midio (+1 o -1)");
        Assert.AreEqual(((AnimationClip)Estado(c, 0, "Giro").motion).length, anim.duracionGiro, 0.01f,
                        "la vuelta del modelo dura lo mismo que el clip Giro");
    }

    [Test]
    public void Prefab_PorDefectoMiraAlJugador()
    {
        Controller();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab));
        try
        {
            GameObject modelo = go.transform.Find("Modelo").gameObject;
            float angulo = CrearPrefabsJefes.FrenteDelModelo(modelo, "T_Head", "Tiamat_Eyes", out Vector3 cara);
            Assert.IsFalse(float.IsNaN(angulo), "se puede medir la cara (cabeza -> ojos)");
            Assert.AreEqual(0f, angulo, 10f, "la cara mira a -X, por donde llega el jugador (no a la camara): " + cara);
            Assert.AreEqual(Vector3.left, go.GetComponentInChildren<AnimacionJefe>().frenteLocal,
                            "el volteo cuenta con ese mismo frente");
        }
        finally { Object.DestroyImmediate(go); }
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
        yield return new ExitPlayMode();
    }

    Tiamat Crear()
    {
        Controller();
        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };
        jugador.transform.position = new Vector3(-15f, 1f, 0f);
        jefeObj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), Vector3.zero, Quaternion.identity);
        Tiamat t = jefeObj.GetComponent<Tiamat>();
        t.pausaAlActivarse = 0f;
        return t;
    }

    static IEnumerator Esperar(System.Func<bool> condicion, float segundos)
    {
        float limite = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
    }

    [UnityTest]
    public IEnumerator EnJuego_CadaAtaqueReproduceSuAnimacion()
    {
        Tiamat t = Crear();
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        yield return null;
        t.Activar();
        yield return Esperar(() => t.AtaqueEnCurso != null, 5f);
        Assert.IsNotNull(t.AtaqueEnCurso, "empieza a atacar");
        string nombre = t.AtaqueEnCurso.nombre;
        yield return Esperar(() => anim.UltimoEstado == anim.EstadoDe(nombre), 2f);
        Assert.AreEqual(anim.EstadoDe(nombre), anim.UltimoEstado, "la animacion de " + nombre);
    }

    [UnityTest]
    public IEnumerator EnJuego_SeVolteaSiElJugadorPasaDetras()
    {
        Tiamat t = Crear();
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        Quaternion capsula = jefeObj.transform.rotation;
        yield return null;
        t.Activar();
        yield return Esperar(() => anim.Giro != 0f || anim.Girando, 1f);
        Assert.AreEqual(0f, anim.Giro, 1f, "con el jugador delante (a -X) no se voltea");

        jugador.transform.position = new Vector3(15f, 1f, 0f);       // detras de Tiamat
        yield return Esperar(() => anim.Girando, 6f);
        Assert.IsTrue(anim.Girando, "empieza la media vuelta");
        Assert.AreEqual(AnimacionJefe.EstadoGiro, anim.UltimoEstado, "con la animacion de giro");
        yield return Esperar(() => !anim.Girando, 4f);
        Assert.AreEqual(0f, Mathf.DeltaAngle(anim.Giro, 180f), 2f, "termina mirando al jugador");

        Vector3 frente = anim.transform.parent.TransformDirection(Quaternion.AngleAxis(anim.Giro, Vector3.up) * anim.frenteLocal);
        Assert.Greater(Vector3.Dot(frente, Vector3.right), 0.95f, "el frente del modelo apunta a +X, donde esta el jugador");
        Assert.AreEqual(0f, Quaternion.Angle(capsula, jefeObj.transform.rotation), 0.01f,
                        "solo gira el modelo: la capsula y los puntos de la arena no");
    }

    [UnityTest]
    public IEnumerator EnJuego_RecibirDanoReproduceElGolpe()
    {
        Tiamat t = Crear();
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        yield return null;
        t.Activar();
        yield return Esperar(() => t.Estado != EstadoJefe.Inactivo, 2f);
        yield return null;
        t.TakeDamage(5f);
        Assert.AreEqual(AnimacionJefe.EstadoGolpe, anim.UltimoEstado);
    }

    [UnityTest]
    public IEnumerator EnJuego_AlMorirSeVeLaMuerteAntesDeDesaparecer()
    {
        Tiamat t = Crear();
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        yield return null;
        t.Activar();
        yield return Esperar(() => t.Estado != EstadoJefe.Inactivo, 2f);
        t.TakeDamage(t.vidaMaxima * 2f);
        Assert.AreEqual(EstadoJefe.Derrotado, t.Estado);
        yield return Esperar(() => anim.UltimoEstado == AnimacionJefe.EstadoMuerte, 2f);
        Assert.AreEqual(AnimacionJefe.EstadoMuerte, anim.UltimoEstado);

        float desde = Time.time;
        yield return Esperar(() => Time.time - desde > 1.5f, 5f);
        Assert.IsTrue(jefeObj.activeSelf, "a los 1,5 s sigue visible (la muerte dura 3 s)");
        yield return Esperar(() => !jefeObj.activeSelf, 6f);
        Assert.IsFalse(jefeObj.activeSelf, "al terminar la muerte desaparece");
    }
}
