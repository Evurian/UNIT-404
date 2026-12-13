using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas del reinicio del jefe cuando el jugador reaparece (GameEvents.OnPlayerRespawned).
// Ejecutar: Window > General > Test Runner > EditMode > JefeReinicioTests.
public class JefeReinicioTests
{
    // Ataque corto: el ciclo avanza rapido y el jefe puede cambiar de fase durante la prueba.
    class AtaqueCorto : AtaqueBase
    {
        protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
        {
            yield return jefe.Esperar(0.05f);
        }
    }

    static readonly Vector3 Inicio = new Vector3(0f, 2f, 0f);

    GameObject jugador;
    GameObject objetoJefe;
    JefeBase jefe;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();                 // mismo paso de juego con o sin foco en la ventana
        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };

        objetoJefe = new GameObject("JefePrueba");
        objetoJefe.transform.position = Inicio;
        jefe = objetoJefe.AddComponent<JefeBase>();
        AtaqueCorto ataque = objetoJefe.AddComponent<AtaqueCorto>();
        ataque.tiempoAnuncio = 0.05f;
        ataque.ventanaCastigo = 0.05f;
        jefe.pausaAlActivarse = 0f;
        jefe.tiempoCambioDeFase = 0.1f;
        jefe.fases = new[]
        {
            new FaseJefe { nombre = "Fase 1", empiezaConVida = 1f,   ataques = new AtaqueBase[] { ataque }, pausaEntreAtaques = 0.05f },
            new FaseJefe { nombre = "Fase 2", empiezaConVida = 0.5f, ataques = new AtaqueBase[] { ataque }, pausaEntreAtaques = 0.05f },
        };
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(objetoJefe);
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    static IEnumerator Esperar(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    // Activa al jefe, le baja la vida al 40 % (pasa a la fase 2) y lo mueve de su sitio.
    IEnumerator PelearHastaFase2()
    {
        jefe.Activar();
        yield return Esperar(0.1f);
        jefe.TakeDamage(60f);
        yield return Esperar(0.6f);
        Assert.AreEqual(1, jefe.FaseActual, "preparacion: deberia estar en la fase 2");

        // Lo saca de su sitio (como tras una carga).
        Vector3 lejos = Inicio + new Vector3(5f, 0f, 0f);
        objetoJefe.GetComponent<Rigidbody>().position = lejos;
        objetoJefe.transform.position = lejos;
        Assert.Greater(Vector3.Distance(objetoJefe.transform.position, Inicio), 1f, "preparacion: deberia haberse movido");
    }

    ProyectilJefe Disparar(Transform dueno)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.position = new Vector3(0f, 20f, 0f);
        go.AddComponent<Rigidbody>();
        ProyectilJefe p = go.AddComponent<ProyectilJefe>();
        p.Lanzar(Vector3.up, 1f, dueno);
        return p;
    }

    [UnityTest]
    public IEnumerator Reaparecer_VuelveALaFase1ConVidaLlenaEnSuSitio()
    {
        yield return PelearHastaFase2();

        GameEvents.RaisePlayerRespawned();

        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado);
        Assert.AreEqual(0, jefe.FaseActual);
        Assert.AreEqual(jefe.vidaMaxima, jefe.Vida, 0.001f);
        Assert.Less(Vector3.Distance(objetoJefe.transform.position, Inicio), 0.01f, "debe volver a su posicion inicial");
    }

    [UnityTest]
    public IEnumerator Reaparecer_ElJefeSeQuedaQuietoHastaVolverAActivarlo()
    {
        yield return PelearHastaFase2();
        GameEvents.RaisePlayerRespawned();

        yield return Esperar(0.4f);
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado, "no debe volver a pelear solo");

        jefe.Activar();       // la puerta de la arena lo activa otra vez
        yield return Esperar(0.1f);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefe.Estado);
    }

    [UnityTest]
    public IEnumerator SoloMorir_NoReiniciaAlJefe()
    {
        // La muerte sola no reinicia: el reinicio llega con la reaparicion.
        yield return PelearHastaFase2();
        GameEvents.RaisePlayerDied();
        Assert.AreEqual(1, jefe.FaseActual);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefe.Estado);
    }

    [UnityTest]
    public IEnumerator Reaparecer_NoReviveAUnJefeDerrotado()
    {
        jefe.Activar();
        yield return Esperar(0.1f);
        jefe.TakeDamage(jefe.vidaMaxima);
        Assert.AreEqual(EstadoJefe.Derrotado, jefe.Estado);

        GameEvents.RaisePlayerRespawned();
        Assert.AreEqual(EstadoJefe.Derrotado, jefe.Estado);
        Assert.AreEqual(0f, jefe.Vida, 0.001f);
    }

    [UnityTest]
    public IEnumerator Reaparecer_BorraSoloLosProyectilesDeEsteJefe()
    {
        jefe.Activar();
        yield return null;
        ProyectilJefe propio = Disparar(objetoJefe.transform);
        ProyectilJefe reflejado = Disparar(objetoJefe.transform);
        reflejado.Reflect(Vector3.down);
        GameObject otroJefe = new GameObject("OtroJefe");
        ProyectilJefe ajeno = Disparar(otroJefe.transform);
        yield return null;

        GameEvents.RaisePlayerRespawned();
        yield return null;

        Assert.IsTrue(propio == null, "el proyectil del jefe debe borrarse");
        Assert.IsTrue(reflejado == null, "el proyectil reflejado tambien");
        Assert.IsTrue(ajeno != null, "el de otro jefe no se toca");
        Object.Destroy(otroJefe);
    }

    [UnityTest]
    public IEnumerator Derrotar_BorraSoloLosProyectilesDeEsteJefe()
    {
        // Lo vimos en la escena con Tiamat: las esferas de la fase 2 seguian en el aire
        // y golpeaban al jugador despues de la derrota.
        jefe.Activar();
        yield return null;
        ProyectilJefe propio = Disparar(objetoJefe.transform);
        ProyectilJefe reflejado = Disparar(objetoJefe.transform);
        reflejado.Reflect(Vector3.down);
        GameObject otroJefe = new GameObject("OtroJefe");
        ProyectilJefe ajeno = Disparar(otroJefe.transform);
        yield return null;

        jefe.TakeDamage(jefe.vidaMaxima);
        Assert.AreEqual(EstadoJefe.Derrotado, jefe.Estado);
        yield return null;

        Assert.IsTrue(propio == null, "el proyectil del jefe debe borrarse al derrotarlo");
        Assert.IsTrue(reflejado == null, "el proyectil reflejado tambien");
        Assert.IsTrue(ajeno != null, "el de otro jefe no se toca");
        Object.Destroy(otroJefe);
    }

    [UnityTest]
    public IEnumerator JefeDesactivado_NoEscuchaElEvento()
    {
        yield return PelearHastaFase2();
        objetoJefe.SetActive(false);
        GameEvents.RaisePlayerRespawned();      // no debe fallar ni tocar al jefe apagado
        Assert.AreEqual(1, jefe.FaseActual);
    }
}
