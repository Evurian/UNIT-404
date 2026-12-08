using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

// Animaciones de accion de Cronos (Blender: Cronus/unity/scripts/cronus_unity_acciones.py): clips cortados
// del FBX, controller, duraciones iguales a las de sus ataques en Cronos.cs (anuncio + golpe + castigo),
// el prefab con cada ataque animado, el giro y la persecucion del nivel 3D.
// Ejecutar: Window > General > Test Runner > EditMode > CronosAnimacionesTests.
public class CronosAnimacionesTests
{
    const string RutaPrefab = "Assets/Integrante2/Prefabs/Cronos.prefab";
    const string RutaNivel3 = "Assets/Integrante4/Scenes/Nivel3_Grecia.unity";
    static readonly string[] Acciones = { "Coz", "Columnas", "Zonas", "Giro" };

    static AnimatorController Controller()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ConfigurarModeloCronos.RutaController);
        if (c == null) Assert.Ignore("Falta el modelo de Cronos (Configurar modelo > Cronos).");
        return c;
    }

    static AnimatorState Estado(AnimatorController c, int capa, string nombre)
    {
        return c.layers[capa].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == nombre);
    }

    // Segundos del golpe despues del anuncio, como lo ejecuta el codigo (sin el eco).
    static float Golpe(AtaqueBase a)
    {
        return a is AtaqueBarrido b ? b.alcance / b.velocidad
             : a is AtaqueProyectil p ? (p.rafagas - 1) * p.tiempoEntreRafagas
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
        Assert.IsTrue(((AnimationClip)Estado(c, 0, "Caminar").motion).isLooping, "caminar en bucle");
        int capa = System.Array.FindIndex(c.layers, l => l.name == AnimacionJefe.CapaGolpe);
        Assert.Greater(capa, 0, "capa del golpe recibido");
        Assert.IsNotNull(Estado(c, capa, "Golpe"));
    }

    [Test]
    public void Clips_DuranLoMismoQueLosAtaques()
    {
        AnimatorController c = Controller();
        var go = new GameObject("CronosTiempos");
        try
        {
            Cronos cr = go.AddComponent<Cronos>();
            cr.Configurar();
            foreach (AnimacionJefe.AnimacionAtaque par in ConfigurarModeloCronos.Ataques)
            {
                if (par.ataque.EndsWith("con eco")) continue;           // el eco repite el golpe sin animarlo
                AtaqueBase at = cr.GetComponents<AtaqueBase>().First(x => x.nombre == par.ataque);
                float esperado = at.tiempoAnuncio + Golpe(at) + at.ventanaCastigo;
                float clip = ((AnimationClip)Estado(c, 0, par.estado).motion).length;
                Assert.AreEqual(esperado, clip, 0.15f, par.ataque + ": el clip cubre anuncio + golpe + castigo");
            }
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Prefab_CadaAtaqueTieneSuClipYCaminaSinPatinar()
    {
        AnimatorController c = Controller();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
        var anim = prefab.GetComponentInChildren<AnimacionJefe>();
        Assert.IsNotNull(anim);
        Cronos cr = prefab.GetComponent<Cronos>();
        foreach (AtaqueBase a in cr.fases.SelectMany(f => f.ataques))
        {
            string estado = anim.EstadoDe(a.nombre);
            Assert.IsNotNull(estado, a.nombre + " sin animacion");
            Assert.IsNotNull(Estado(c, 0, estado), a.nombre + ": el estado " + estado + " no existe");
        }
        Assert.IsNotNull(cr.olaArena, "la coz usa la ola de arena");
        Assert.IsTrue(cr.GetComponents<AtaqueBarrido>().All(b => b.prefabOla == cr.olaArena));
        Assert.Greater(cr.tiempoOcultarAlMorir, ConfigurarModeloCronos.DuracionMuerte, "no desaparece antes de terminar la muerte");
        Assert.AreEqual(1f, Mathf.Abs(anim.sentidoGiro), 0.001f, "el sentido del giro se midio (+1 o -1)");
        Assert.AreEqual(((AnimationClip)Estado(c, 0, "Giro").motion).length, anim.duracionGiro, 0.01f);

        // 2,25 m/s del ciclo en Blender por la escala del modelo en el prefab.
        float escala = prefab.transform.Find("Modelo").lossyScale.y;
        Assert.AreEqual(2.25f * escala, prefab.GetComponent<PersecucionJefe>().velocidad, 0.05f, "los cascos no patinan");
    }

    // ---------------------------------------------------------------- en juego

    GameObject jefeObj;
    GameObject jugador;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        if (TestContext.CurrentContext.Test.Name.Contains("Nivel3"))
        {
            if (!System.IO.File.Exists(RutaNivel3)) Assert.Ignore("No existe " + RutaNivel3);
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(RutaNivel3, UnityEditor.SceneManagement.OpenSceneMode.Single);
        }
        else
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        if (jefeObj != null) Object.Destroy(jefeObj);
        if (jugador != null) Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None)) Object.Destroy(p.gameObject);
        foreach (ZonaLenta z in Object.FindObjectsByType<ZonaLenta>(FindObjectsSortMode.None)) Object.Destroy(z.gameObject);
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
        jugador.transform.position = new Vector3(-12f, 1f, 0f);
        jefeObj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), new Vector3(0f, 3.5f, 0f), Quaternion.identity);
        Cronos cr = jefeObj.GetComponent<Cronos>();
        cr.pausaAlActivarse = 0f;
        jefeObj.GetComponent<PersecucionJefe>().enabled = false;     // que ataque ya, sin acercarse
        foreach (FaseJefe f in cr.fases) f.pausaEntreAtaques = 0.1f;
        foreach (AtaqueBase a in cr.GetComponents<AtaqueBase>()) a.ventanaCastigo = 0.1f;
        AnimacionJefe anim = jefeObj.GetComponentInChildren<AnimacionJefe>();
        yield return null;
        cr.Activar();

        // Fase 1 en orden: coz y columnas.
        foreach (string estado in new[] { "Coz", "Columnas" })
        {
            yield return Esperar(() => anim.UltimoEstado == estado, 8f);
            Assert.AreEqual(estado, anim.UltimoEstado, "se anima " + estado);
        }
    }

    // En el nivel 3 de verdad: los pulsos del robot (como ChipAbilities.Pulse, con el jefe fijado) le
    // quitan vida mientras camina hacia el jugador, y el doble con el reloj expuesto.
    [UnityTest]
    public IEnumerator EnJuego_Nivel3_ElPulsoLeQuitaVidaSiempreYDobleEnElCastigo()
    {
        yield return null;
        Cronos cr = Object.FindFirstObjectByType<Cronos>();
        Assert.IsNotNull(cr, "Cronos esta en Nivel3_Grecia (InsertarJefes)");
        GameObject j = GameObject.FindGameObjectWithTag(Tags.Player);
        var rb = j.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        Vector3 dentro = new Vector3(140f, cr.Posicion.y + 2f, 3f);
        // Entra por la puerta, como el jugador: la franja ActivadorJefe esta en x 122-126.
        Vector3 puerta = new Vector3(124f, dentro.y, 0f);
        j.transform.position = puerta;
        if (rb != null) rb.position = puerta;
        float limite = Time.realtimeSinceStartup + 5f;
        while (Time.realtimeSinceStartup < limite && cr.Estado == EstadoJefe.Inactivo)
        {
            Time.timeScale = 1f;
            j.transform.position = puerta;
            yield return null;
        }

        float vida = cr.Vida;
        float siguiente = 0f;
        bool fueraDelCastigo = false, enCastigo = false;
        float danoFuera = 0f, danoCastigo = 0f;
        float fin = Time.realtimeSinceStartup + 40f;
        while (Time.realtimeSinceStartup < fin && !(fueraDelCastigo && enCastigo))
        {
            Time.timeScale = 1f;
            j.transform.position = dentro;
            if (cr.Estado != EstadoJefe.Inactivo && Time.time >= siguiente)
            {
                Vector3 centro = TargetLock.CenterOf(cr.transform);
                Vector3 desde = j.transform.position + (centro - j.transform.position).normalized * 0.8f;
                PulseProjectile.Spawn(desde, (centro - desde).normalized, 1f, j.transform, cr.transform, false);
                siguiente = Time.time + 0.3f;
            }
            EstadoJefe estado = cr.Estado;
            yield return null;
            float baja = vida - cr.Vida;
            vida = cr.Vida;
            if (baja <= 0f) continue;
            if (estado == EstadoJefe.Castigo) { enCastigo = true; danoCastigo = Mathf.Max(danoCastigo, baja); }
            else { fueraDelCastigo = true; danoFuera = Mathf.Max(danoFuera, baja); }
        }
        Assert.IsTrue(fueraDelCastigo, "el pulso le quita vida fuera del castigo (caminando o atacando)");
        Assert.IsTrue(enCastigo, "y en el castigo");
        Assert.AreEqual(1f, danoFuera, 0.01f, "un pulso = 1 de dano");
        Assert.AreEqual(2f, danoCastigo, 0.01f, "con el reloj expuesto, el doble");
    }
}
