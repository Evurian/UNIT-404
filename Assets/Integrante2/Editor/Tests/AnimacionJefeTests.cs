using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas del modelo animado de los jefes: AnimacionJefe (la animacion sigue el tiempo local del
// jefe y se congela al aturdirlo) y el prefab de Tiamat con el modelo de Blender.
// Ejecutar: Window > General > Test Runner > EditMode > AnimacionJefeTests.
public class AnimacionJefeTests
{
    class AtaqueLargo : AtaqueBase
    {
        protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
        {
            yield return new WaitForSeconds(30f);
        }
    }

    GameObject jugador;
    GameObject objetoJefe;
    JefeBase jefe;
    AnimacionJefe animacion;
    Animator animator;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };

        objetoJefe = new GameObject("JefePrueba");
        jefe = objetoJefe.AddComponent<JefeBase>();
        AtaqueLargo ataque = objetoJefe.AddComponent<AtaqueLargo>();
        ataque.tiempoAnuncio = 0.05f;
        jefe.pausaAlActivarse = 0f;
        jefe.inmunidadTrasAturdir = 0f;
        jefe.fases = new[] { new FaseJefe { nombre = "Fase 1", empiezaConVida = 1f, ataques = new AtaqueBase[] { ataque } } };

        var modelo = new GameObject("Modelo");
        modelo.transform.SetParent(objetoJefe.transform, false);
        animator = modelo.AddComponent<Animator>();
        animacion = modelo.AddComponent<AnimacionJefe>();   // busca al jefe en el padre
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(objetoJefe);
        Object.Destroy(jugador);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EncuentraAlJefeEnElPadre()
    {
        Assert.AreSame(jefe, animacion.jefe);
        yield break;
    }

    [UnityTest]
    public IEnumerator SinAturdir_VaAlRitmoDelTiempoLocal()
    {
        jefe.Activar();
        yield return null;
        yield return null;
        Assert.AreEqual(jefe.EscalaTiempo, animator.speed, 0.0001f);
        Assert.AreEqual(1f, animator.speed, 0.0001f, "fuera del Ralenti Cronal la escala es 1");
    }

    [UnityTest]
    public IEnumerator Aturdido_CongelaLaAnimacion()
    {
        jefe.Activar();
        yield return null;
        jefe.Stun(1f);
        Assert.AreEqual(EstadoJefe.Aturdido, jefe.Estado, "preparacion: deberia estar aturdido");
        yield return CuadrosDelJuego(2);
        Assert.AreEqual(0f, animator.speed, 0.0001f);
    }

    // Estas pruebas avanzan con el ciclo del editor: un "yield return null" no asegura que haya
    // pasado un Update del juego. Esto espera N cuadros reales (Time.frameCount).
    static IEnumerator CuadrosDelJuego(int n)
    {
        int hasta = Time.frameCount + n;
        float limite = Time.realtimeSinceStartup + 5f;     // si el editor deja de avanzar, que falle y no se cuelgue
        while (Time.frameCount < hasta && Time.realtimeSinceStartup < limite) yield return null;
    }

    [UnityTest]
    public IEnumerator PrefabTiamat_TieneElModeloAnimado()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Tiamat.prefab");
        Assert.IsNotNull(prefab, "falta el prefab: menu UNIT-404 > Integrante 2 > Crear prefabs de jefes");
        Transform modelo = prefab.transform.Find("Modelo");
        if (modelo == null)
            Assert.Ignore("El prefab aun usa la capsula de prueba: falta el modelo (Configurar modelo > Tiamat).");

        Assert.IsNull(prefab.GetComponent<MeshRenderer>(), "la capsula de prueba ya no debe verse");
        Assert.IsNotNull(prefab.GetComponent<Collider>(), "el collider del jefe se conserva");
        var anim = modelo.GetComponent<Animator>();
        Assert.IsNotNull(anim);
        Assert.IsNotNull(anim.runtimeAnimatorController, "el Animator necesita el controller con el Idle");
        Assert.IsFalse(anim.applyRootMotion);
        Assert.IsNotNull(modelo.GetComponent<AnimacionJefe>());
        var t = prefab.GetComponent<Tiamat>();
        Assert.IsNotNull(t.cuerpo, "el cuerpo debe estar conectado para los destellos");
        Assert.IsTrue(t.cuerpo.transform.IsChildOf(modelo), "el cuerpo es una malla del modelo");
        yield break;
    }
}
