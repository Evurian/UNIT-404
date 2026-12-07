using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Barra de vida del jefe (BarraVidaJefe): aparece al activarse, baja con el dano, anuncia el cambio
// de fase y se oculta al reiniciarse o al vencerlo.
// Ejecutar: Window > General > Test Runner > EditMode > BarraVidaJefeTests.
public class BarraVidaJefeTests
{
    GameObject jugador, jefeObj;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-12f, 1f, 0f);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(jefeObj);
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        yield return null;
        yield return new ExitPlayMode();
    }

    BarraVidaJefe Crear(string prefab)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/" + prefab + ".prefab");
        if (p == null) Assert.Ignore("Falta el prefab " + prefab);
        jefeObj = Object.Instantiate(p, new Vector3(0f, 3f, 0f), Quaternion.identity);
        var barra = jefeObj.GetComponent<BarraVidaJefe>();
        Assert.IsNotNull(barra, prefab + " lleva la barra de vida (CrearPrefabsJefes.Guardar)");
        return barra;
    }

    static IEnumerator Cuadros(int n)
    {
        int f = Time.frameCount + n;
        while (Time.frameCount < f) yield return null;
    }

    static IEnumerator Esperar(System.Func<bool> condicion, float segundos)
    {
        float hasta = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < hasta) yield return null;
    }

    [TestCase("Tiamat")]
    [TestCase("Apofis")]
    public void Prefab_LlevaLaBarraConLosMarcosDelHud(string prefab)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/" + prefab + ".prefab");
        var barra = p.GetComponent<BarraVidaJefe>();
        Assert.IsNotNull(barra);
        Assert.IsNotNull(barra.marco, "ui_panel del Integrante 4");
        Assert.IsNotNull(barra.fondoBarra, "ui_bar del Integrante 4");
        Assert.IsNotNull(barra.relleno, "ui_fill del Integrante 4");
    }

    [UnityTest]
    public IEnumerator Oculta_HastaQueElJefeSeActiva()
    {
        BarraVidaJefe barra = Crear("Tiamat");
        yield return Cuadros(2);
        Assert.IsFalse(barra.Visible, "el jefe inactivo no muestra barra");

        barra.Jefe.Activar();
        yield return Cuadros(2);
        Assert.IsTrue(barra.Visible);
        Assert.AreEqual("TIAMAT", barra.TextoNombre);
        Assert.AreEqual("FASE 1 / 2", barra.TextoFase);
        Assert.AreEqual(1f, barra.FraccionMostrada, 0.001f);
    }

    [UnityTest]
    public IEnumerator Dano_BajaLaBarraYLaFranjaClaraLaSigueDespues()
    {
        BarraVidaJefe barra = Crear("Tiamat");
        yield return Cuadros(1);
        barra.Jefe.Activar();
        yield return Esperar(() => barra.Jefe.Estado != EstadoJefe.Inactivo, 2f);
        yield return Cuadros(2);

        barra.Jefe.TakeDamage(6f);                      // 6 de 60
        yield return Cuadros(2);
        Assert.AreEqual(0.9f, barra.FraccionMostrada, 0.001f, "la vida baja al momento");
        Assert.Greater(barra.FraccionRastro, 0.95f, "la franja clara se queda un momento");
        yield return Esperar(() => barra.FraccionRastro <= 0.901f, 2f);
        Assert.AreEqual(0.9f, barra.FraccionRastro, 0.002f, "y luego baja hasta la vida");
    }

    [UnityTest]
    public IEnumerator CambioDeFase_SeAnunciaEnElCentro()
    {
        BarraVidaJefe barra = Crear("Apofis");
        yield return Cuadros(1);
        barra.Jefe.Activar();
        yield return Esperar(() => barra.Jefe.Estado != EstadoJefe.Inactivo, 2f);
        yield return Cuadros(2);
        Assert.IsFalse(barra.AvisoVisible, "la fase 1 no se anuncia");

        barra.Jefe.TakeDamage(barra.Jefe.vidaMaxima * 0.55f);   // pasa del 50 %: fase 2 al terminar el ataque
        yield return Esperar(() => barra.Jefe.FaseActual == 1, 15f);
        Assert.AreEqual(1, barra.Jefe.FaseActual, "cambia de fase");
        yield return Cuadros(2);
        Assert.IsTrue(barra.AvisoVisible, "aviso de cambio de fase");
        Assert.AreEqual("FASE 2", barra.TextoAviso);
        Assert.AreEqual("FASE 2 / 2", barra.TextoFase);
    }

    [UnityTest]
    public IEnumerator Reiniciar_OVencerlo_OcultaLaBarra()
    {
        BarraVidaJefe barra = Crear("Tiamat");
        yield return Cuadros(1);
        barra.Jefe.Activar();
        yield return Cuadros(2);
        Assert.IsTrue(barra.Visible);

        GameEvents.RaisePlayerRespawned();              // el jugador reaparece: el jefe vuelve a esperar
        yield return Cuadros(2);
        Assert.IsFalse(barra.Visible, "jefe reiniciado: sin barra hasta volver a cruzar la puerta");

        barra.Jefe.Activar();
        yield return Esperar(() => barra.Jefe.Estado != EstadoJefe.Inactivo, 2f);
        yield return Cuadros(2);
        barra.Jefe.TakeDamage(barra.Jefe.vidaMaxima);
        yield return Cuadros(2);
        Assert.AreEqual(EstadoJefe.Derrotado, barra.Jefe.Estado);
        Assert.IsFalse(barra.Visible, "vencido: sin barra");
    }
}
