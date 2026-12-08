using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas de Tiamat (GDD 8.1) y del ataque de barrido (coletazo).
// Ejecutar: Window > General > Test Runner > EditMode > TiamatTests.
public class TiamatTests
{
    GameObject jugador;
    GameObject objetoJefe;
    int golpesAlJugador;

    void ContarGolpe() { golpesAlJugador++; }

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();                 // mismo paso de juego con o sin foco en la ventana
        golpesAlJugador = 0;
        GameEvents.OnPlayerHit += ContarGolpe;
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-8f, 1f, 0f);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        GameEvents.OnPlayerHit -= ContarGolpe;
        Object.Destroy(objetoJefe);
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    Tiamat CrearTiamat()
    {
        objetoJefe = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objetoJefe.name = "TiamatPrueba";
        objetoJefe.transform.position = new Vector3(0f, 3f, 0f);
        objetoJefe.transform.localScale = Vector3.one * 3f;
        return objetoJefe.AddComponent<Tiamat>();   // se configura sola en Awake
    }

    static T Ataque<T>(FaseJefe fase, string nombre) where T : AtaqueBase
    {
        return fase.ataques.OfType<T>().FirstOrDefault(a => a.nombre == nombre);
    }

    static IEnumerator Esperar(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator Configuracion_SigueElGDD()
    {
        Tiamat t = CrearTiamat();
        yield return null;

        Assert.AreEqual("Tiamat", t.nombreJefe);
        Assert.AreEqual(2, t.fases.Length, "2 fases");
        Assert.AreEqual(0.5f, t.fases[1].empiezaConVida, 0.001f, "la fase 2 empieza a mitad de vida");

        var chorro = Ataque<AtaqueProyectil>(t.fases[0], "Chorro de agua");
        var coletazo = Ataque<AtaqueBarrido>(t.fases[0], "Coletazo");
        Assert.IsNotNull(chorro, "fase 1: chorro de agua");
        Assert.IsNotNull(coletazo, "fase 1: coletazo");
        Assert.AreEqual(2f, chorro.ventanaCastigo, 0.001f, "tras el chorro apoya la cabeza 2 s");
        Assert.Greater(coletazo.tiempoAnuncio, chorro.tiempoAnuncio, "levanta la cola: anuncio mas largo");

        var esferas = Ataque<AtaqueProyectil>(t.fases[1], "Esferas de agua");
        Assert.IsNotNull(esferas, "fase 2: esferas de agua");
        Assert.AreEqual(4, t.puntosBorde.Length, "4 puntos fijos del borde");
        Assert.AreEqual(4, esferas.puntosDeDisparo.Length);
        Assert.Greater(esferas.anguloAbanico, 0f, "en abanico");
    }

    [UnityTest]
    public IEnumerator Esferas_SalenDeLosCuatroPuntosEnAbanico()
    {
        Tiamat t = CrearTiamat();
        yield return null;
        var esferas = Ataque<AtaqueProyectil>(t.fases[1], "Esferas de agua");
        esferas.tiempoAnuncio = 0f;
        esferas.rafagas = 1;

        t.StartCoroutine(esferas.Ejecutar(t, jugador.transform));
        yield return Esperar(0.2f);

        var proyectiles = Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None);
        Assert.AreEqual(4 * esferas.proyectilesPorRafaga, proyectiles.Length, "3 esferas por cada uno de los 4 puntos");
    }

    [UnityTest]
    public IEnumerator Pelea_PasaALaFase2AMitadDeVida()
    {
        Tiamat t = CrearTiamat();
        t.pausaAlActivarse = 0f;
        t.tiempoCambioDeFase = 0.1f;
        foreach (AtaqueBase a in t.GetComponents<AtaqueBase>()) { a.tiempoAnuncio = 0.05f; a.ventanaCastigo = 0.05f; }
        foreach (FaseJefe f in t.fases) f.pausaEntreAtaques = 0.05f;
        yield return null;

        t.Activar();
        yield return Esperar(0.1f);
        t.TakeDamage(t.vidaMaxima * 0.6f);
        float limite = Time.time + 5f;
        while (t.FaseActual == 0 && Time.time < limite) yield return null;
        Assert.AreEqual(1, t.FaseActual);
    }

    // ---------------------------------------------------------------- barrido (coletazo)

    AtaqueBarrido CrearJefeConBarrido()
    {
        objetoJefe = GameObject.CreatePrimitive(PrimitiveType.Cube);   // base del collider en y = 0
        objetoJefe.transform.position = new Vector3(0f, 1.5f, 0f);
        objetoJefe.transform.localScale = Vector3.one * 3f;
        JefeBase jefe = objetoJefe.AddComponent<JefeBase>();
        AtaqueBarrido barrido = objetoJefe.AddComponent<AtaqueBarrido>();
        barrido.tiempoAnuncio = 0f;
        barrido.alcance = 15f;
        barrido.velocidad = 30f;
        barrido.alto = 2f;
        return barrido;
    }

    [UnityTest]
    public IEnumerator Barrido_GolpeaAlJugadorEnElSuelo()
    {
        AtaqueBarrido barrido = CrearJefeConBarrido();
        JefeBase jefe = objetoJefe.GetComponent<JefeBase>();
        yield return null;

        yield return barrido.Ejecutar(jefe, jugador.transform);
        Assert.AreEqual(1, golpesAlJugador, "a ras de suelo debe golpear una sola vez");
    }

    [UnityTest]
    public IEnumerator Barrido_SeEsquivaPorArriba()
    {
        AtaqueBarrido barrido = CrearJefeConBarrido();
        JefeBase jefe = objetoJefe.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(-8f, 5f, 0f);
        yield return null;

        yield return barrido.Ejecutar(jefe, jugador.transform);
        Assert.AreEqual(0, golpesAlJugador, "volando por encima no golpea");
    }

    [UnityTest]
    public IEnumerator Barrido_NoLlegaMasAllaDeSuAlcance()
    {
        AtaqueBarrido barrido = CrearJefeConBarrido();
        JefeBase jefe = objetoJefe.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(-25f, 1f, 0f);
        yield return null;

        yield return barrido.Ejecutar(jefe, jugador.transform);
        yield return null;                      // Destroy se aplica al final del frame
        Assert.AreEqual(0, golpesAlJugador);
        Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(x => x.name.StartsWith("Barrido")),
                       "el indicador se borra al terminar");
    }

    // ---------------------------------------------------------------- prefab

    [Test]
    public void Prefab_ExisteYEsUnJefeConfigurado()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Tiamat.prefab");
        Assert.IsNotNull(prefab, "falta el prefab: menu UNIT-404 > Integrante 2 > Crear prefabs de jefes");
        Assert.IsTrue(prefab.CompareTag(Tags.Jefe));
        Tiamat t = prefab.GetComponent<Tiamat>();
        Assert.IsNotNull(t);
        Assert.AreEqual(2, t.fases.Length);
        Assert.IsTrue(t.fases.All(f => f.ataques.All(a => a != null)), "los ataques de las fases estan en el prefab");
        Assert.AreEqual(4, t.puntosBorde.Count(p => p != null));
    }
}
