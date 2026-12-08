using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas del chip Ralenti cronal (LocalTime) sobre jefes y proyectiles del Integrante 2.
// El campo se abre con LocalTime.Begin, igual que el chip del Integrante 1.
// Ejecutar: Window > General > Test Runner > EditMode > RalentiCronalTests.
public class RalentiCronalTests
{
    const float Factor = 0.25f;
    const float Radio = 3f;

    GameObject centroCampo;
    GameObject objetoJefe;
    JefeBase jefe;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        centroCampo = new GameObject("CentroRalenti");     // en el origen
        objetoJefe = new GameObject("JefePrueba");
        jefe = objetoJefe.AddComponent<JefeBase>();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        LocalTime.Stop();
        Object.Destroy(objetoJefe);
        Object.Destroy(centroCampo);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        yield return new ExitPlayMode();
    }

    void AbrirCampo() { LocalTime.Begin(centroCampo.transform, Radio, Factor, 30f); }

    IEnumerator MedirEspera(float segundos, float[] resultado)
    {
        float inicio = Time.time;
        yield return jefe.Esperar(segundos);
        resultado[0] = Time.time - inicio;
    }

    IEnumerator EsperarFin(float segundos, float[] resultado)
    {
        jefe.StartCoroutine(MedirEspera(segundos, resultado));
        float limite = Time.time + 5f;
        while (resultado[0] < 0f && Time.time < limite) yield return null;
    }

    [UnityTest]
    public IEnumerator Jefe_DentroDelCampo_TiempoMasLento()
    {
        AbrirCampo();
        yield return null;
        Assert.AreEqual(Factor, jefe.EscalaTiempo, 0.0001f);
        Assert.AreEqual(Time.fixedDeltaTime * Factor, jefe.DeltaFijo, 0.0001f);
    }

    [UnityTest]
    public IEnumerator Jefe_FueraDelCampo_TiempoNormal()
    {
        objetoJefe.transform.position = new Vector3(10f, 0f, 0f);
        yield return new WaitForFixedUpdate();       // el Rigidbody toma la posicion nueva
        AbrirCampo();
        Assert.AreEqual(1f, jefe.EscalaTiempo, 0.0001f);
    }

    [UnityTest]
    public IEnumerator Esperar_SinCampo_DuraLoNormal()
    {
        var r = new[] { -1f };
        yield return EsperarFin(0.3f, r);
        Assert.AreEqual(0.3f, r[0], 0.1f);
    }

    [UnityTest]
    public IEnumerator Esperar_DentroDelCampo_DuraMas()
    {
        AbrirCampo();
        var r = new[] { -1f };
        yield return EsperarFin(0.3f, r);
        // 0.3 s de tiempo local al 25 % = 1.2 s reales.
        Assert.AreEqual(0.3f / Factor, r[0], 0.15f);
    }

    ProyectilJefe Disparar(Vector3 posicion)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one * 0.2f;
        go.AddComponent<Rigidbody>();
        ProyectilJefe p = go.AddComponent<ProyectilJefe>();
        p.Lanzar(Vector3.up, 4f, null);
        return p;
    }

    [UnityTest]
    public IEnumerator Proyectil_DentroDelCampo_AvanzaMasLento()
    {
        AbrirCampo();
        ProyectilJefe dentro = Disparar(new Vector3(0f, -1f, 0f));
        ProyectilJefe fuera = Disparar(new Vector3(20f, -1f, 0f));
        yield return new WaitForFixedUpdate();
        float yDentro = dentro.transform.position.y, yFuera = fuera.transform.position.y;

        float fin = Time.time + 0.4f;
        while (Time.time < fin) yield return new WaitForFixedUpdate();

        float avanceDentro = dentro.transform.position.y - yDentro;
        float avanceFuera = fuera.transform.position.y - yFuera;
        Assert.Greater(avanceFuera, 1f, "el de fuera debe avanzar a velocidad normal");
        Assert.AreEqual(Factor, avanceDentro / avanceFuera, 0.05f, "dentro del campo debe avanzar al 25 %");
    }
}
