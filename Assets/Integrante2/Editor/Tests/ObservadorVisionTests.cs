using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas del chip Vision sobre los Observadores (GameEvents.OnVisionActivated).
// Ejecutar: Window > General > Test Runner > EditMode > ObservadorVisionTests.
public class ObservadorVisionTests
{
    GameObject objeto;
    Observador observador;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        objeto = new GameObject("ObservadorPrueba");
        observador = objeto.AddComponent<Observador>();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(objeto);
        yield return new ExitPlayMode();
    }

    MeshRenderer Cono => objeto.GetComponentInChildren<MeshRenderer>(true);

    static IEnumerator Esperar(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator ConoOculto_SeVeMientrasDuraLaVision()
    {
        observador.mostrarCono = false;
        yield return null;
        Assert.IsNotNull(Cono, "el cono debe existir aunque este oculto");
        Assert.IsFalse(Cono.enabled, "sin Vision, el cono oculto no se ve");

        GameEvents.RaiseVisionActivated(0.4f);
        Assert.IsTrue(Cono.enabled, "con Vision el cono se ve en el acto");
        yield return Esperar(0.2f);
        Assert.IsTrue(Cono.enabled, "sigue viendose mientras dura la Vision");

        yield return Esperar(0.4f);
        Assert.IsFalse(Cono.enabled, "al terminar la Vision se oculta otra vez");
    }

    [UnityTest]
    public IEnumerator ConoSiempreVisible_SigueVisibleDespuesDeLaVision()
    {
        observador.mostrarCono = true;
        yield return null;
        Assert.IsTrue(Cono.enabled);

        GameEvents.RaiseVisionActivated(0.2f);
        yield return Esperar(0.4f);
        Assert.IsTrue(Cono.enabled, "en los niveles 1 y 2 el cono no se apaga");
    }

    [UnityTest]
    public IEnumerator VisionCorta_NoAcortaUnaLarga()
    {
        observador.mostrarCono = false;
        yield return null;

        GameEvents.RaiseVisionActivated(1f);
        GameEvents.RaiseVisionActivated(0.1f);
        yield return Esperar(0.4f);
        Assert.IsTrue(Cono.enabled, "debe durar lo de la activacion mas larga");
    }

    [UnityTest]
    public IEnumerator ObservadorDesactivado_NoEscuchaLaVision()
    {
        observador.mostrarCono = false;
        yield return null;
        objeto.SetActive(false);

        GameEvents.RaiseVisionActivated(5f);       // no debe fallar
        objeto.SetActive(true);
        yield return null;
        Assert.IsFalse(Cono.enabled, "apagado durante la Vision: no la recibe");
    }
}
