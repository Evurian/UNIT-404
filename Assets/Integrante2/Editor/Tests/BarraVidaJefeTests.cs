using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Barra de vida del jefe (BarraVidaJefe): aparece al activarse, baja con el dano, anuncia el cambio
// de fase y se oculta al reiniciarse o al vencerlo.
// Ejecutar: Window > General > Test Runner > EditMode > BarraVidaJefeTests.
public class BarraVidaJefeTests
{
    GameObject jugador, jefeObj, lienzoComun;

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
        if (lienzoComun != null) Object.Destroy(lienzoComun);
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

    // ---------------------------------------------------------------- barra comun (BossBarView del Integrante 4)

    // La barra de los niveles 5-8, hecha con el mismo constructor del Integrante 4.
    BossBarView PonerBarraComun()
    {
        BossBarView v = FlowSceneBuilder.AddBossBar(1, null);
        lienzoComun = v.gameObject;
        return v;
    }

    [UnityTest]
    public IEnumerator ConBarraComun_LaLlenaEnVezDeCrearOtra()
    {
        BossBarView vista = PonerBarraComun();
        BarraVidaJefe barra = Crear("Tiamat");
        yield return Cuadros(2);
        Assert.IsTrue(barra.Integrada, "usa la barra del Integrante 4");
        Assert.AreSame(vista, barra.Vista);
        Assert.IsNull(GameObject.Find("BarraVidaJefe_" + barra.Jefe.name), "no crea su barra propia");
        Assert.IsFalse(barra.Visible, "oculta hasta que el jefe se activa");
        Assert.IsFalse(barra.PosturaVisible, "Tiamat no tiene postura");

        barra.Jefe.Activar();
        yield return Esperar(() => barra.Jefe.Estado != EstadoJefe.Inactivo, 2f);
        yield return Cuadros(2);
        Assert.IsTrue(barra.Visible);
        Assert.IsTrue(vista.root.activeSelf);
        Assert.AreEqual("Tiamat", barra.TextoNombre, "nombre como en los niveles 5-8");
        Assert.AreEqual("Fase 1", barra.TextoFase, "fase como en los niveles 5-8");
        Assert.AreEqual(1f, vista.fill.fillAmount, 0.001f);

        barra.Jefe.TakeDamage(6f);                      // 6 de 60
        yield return Cuadros(2);
        Assert.AreEqual(0.9f, vista.fill.fillAmount, 0.001f, "la vida baja en la barra comun");

        barra.Jefe.Reiniciar();
        yield return Cuadros(2);
        Assert.IsFalse(vista.root.activeSelf, "al reiniciarse la pelea se oculta");
    }

    [UnityTest]
    public IEnumerator ConBarraComun_ChiyouMuestraLaPosturaEnUnaLineaFinaDebajo()
    {
        BossBarView vista = PonerBarraComun();
        BarraVidaJefe barra = Crear("Chiyou");
        Assert.IsTrue(barra.Jefe.usaPostura);
        yield return Cuadros(2);
        Assert.IsTrue(barra.Integrada);
        Image linea = barra.LineaPostura;
        Assert.IsNotNull(linea, "Chiyou lleva la linea de postura");
        Assert.IsTrue(linea.transform.IsChildOf(vista.root.transform), "dentro de la barra comun");

        var vida = (RectTransform)vista.fill.transform.parent;
        var pista = (RectTransform)linea.transform.parent;
        Assert.Less(pista.anchoredPosition.y, vida.anchoredPosition.y, "debajo de la vida");
        Assert.Less(pista.sizeDelta.y, vida.sizeDelta.y * 0.5f, "y mas fina");
        Assert.AreEqual(vida.sizeDelta.x, pista.sizeDelta.x, 0.5f, "del mismo largo");

        barra.Jefe.Activar();
        yield return Esperar(() => barra.Jefe.Estado != EstadoJefe.Inactivo, 3f);
        yield return Cuadros(2);
        Assert.IsTrue(barra.PosturaVisible);
        Assert.AreEqual(0f, barra.FraccionPostura, 0.01f);
        barra.Jefe.TakeDamage(barra.Jefe.posturaMaxima * 0.5f);
        yield return Cuadros(2);
        Assert.AreEqual(barra.Jefe.PosturaNormalizada, barra.FraccionPostura, 0.02f, "la linea sigue a la postura");
        Assert.Greater(barra.FraccionPostura, 0.3f);
        Color dorada = linea.color;

        // Casi llena: se tine de naranja rojizo, que no se confunde con el marco crema (antes se aclaraba y no se veia).
        barra.Jefe.TakeDamage(barra.Jefe.posturaMaxima * 0.42f);
        yield return Cuadros(2);
        Assert.AreNotEqual(EstadoJefe.Quebrado, barra.Jefe.Estado, "preparacion: casi llena, sin quebrarse");
        Assert.Greater(barra.FraccionPostura, 0.85f);
        Assert.Less(linea.color.g, dorada.g - 0.2f, "casi llena pasa a naranja rojizo");
        Assert.Less(linea.color.b, 0.3f, "no al crema del marco");
    }
}

// Los niveles 1-4 guardados llevan la barra comun (InsertarJefes.PonerBarraComun), como los 5-8.
public class BarraJefeNivelesTests
{
    [Test]
    public void Niveles1a4_TienenLaBarraComunDeLosJefes([Values(1, 2, 3, 4)] int nivel)
    {
        string ruta = UnityEditor.EditorBuildSettings.scenes.Select(e => e.path)
                          .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p).StartsWith("Nivel" + nivel + "_"));
        Assert.IsNotNull(ruta);
        Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        var vistas = escena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BossBarView>(true)).ToArray();
        Assert.AreEqual(1, vistas.Length, ruta + ": una sola barra de jefe");
        Assert.IsNotNull(vistas[0].root);
        Assert.IsNotNull(vistas[0].fill);
        Assert.IsFalse(vistas[0].root.activeSelf, "oculta hasta la pelea");
        var jefe = escena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BarraVidaJefe>(true)).ToArray();
        Assert.AreEqual(1, jefe.Length, "el jefe del nivel la llena");
    }
}
