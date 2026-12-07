using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas del reflejo de proyectiles (IReflectable, Escudo espejo).
// Entran en Play Mode y usan la fisica real (triggers) con objetos creados en la prueba.
// Ejecutar: Window > General > Test Runner > EditMode > ProyectilReflejoTests.
public class ProyectilReflejoTests
{
    // Ataque que no hace nada durante mucho tiempo: mantiene al jefe activo (recibe dano).
    class AtaqueQuieto : AtaqueBase
    {
        protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
        {
            yield return new WaitForSeconds(30f);
        }
    }

    GameObject jugador;
    GameObject objetoJefe;
    JefeBase jefe;
    int golpesAlJugador;

    void ContarGolpe() { golpesAlJugador++; }

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        golpesAlJugador = 0;
        GameEvents.OnPlayerHit += ContarGolpe;

        // Jugador de prueba (sin PlayerHealth: DanoJugador lanza OnPlayerHit) a 4 m en +X.
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(4f, 0f, 0f);

        // Jefe de prueba en el origen, activo y sin pausa.
        objetoJefe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objetoJefe.name = "JefePrueba";
        objetoJefe.transform.localScale = Vector3.one * 1.5f;
        jefe = objetoJefe.AddComponent<JefeBase>();
        AtaqueQuieto ataque = objetoJefe.AddComponent<AtaqueQuieto>();
        ataque.tiempoAnuncio = 0f;
        jefe.pausaAlActivarse = 0f;
        jefe.fases = new[] { new FaseJefe { ataques = new AtaqueBase[] { ataque } } };
        jefe.Activar();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        GameEvents.OnPlayerHit -= ContarGolpe;
        Object.Destroy(objetoJefe);
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        yield return new ExitPlayMode();
    }

    // Proyectil de prueba a mitad de camino entre el jefe y el jugador.
    ProyectilJefe Disparar(Vector3 posicion, Vector3 direccion)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ProyectilPrueba";
        go.tag = Tags.Enemigo;
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one * 0.4f;
        go.AddComponent<Rigidbody>();
        ProyectilJefe p = go.AddComponent<ProyectilJefe>();
        p.Lanzar(direccion, 10f, objetoJefe.transform);
        return p;
    }

    static IEnumerator Esperar(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator Proyectil_VaEnLaCapaProyectil()
    {
        ProyectilJefe p = Disparar(new Vector3(2f, 3f, 0f), Vector3.up);
        yield return null;
        Assert.AreEqual(LayerMask.NameToLayer("Proyectil"), p.gameObject.layer);
    }

    [UnityTest]
    public IEnumerator SinReflejar_GolpeaAlJugador()
    {
        ProyectilJefe p = Disparar(new Vector3(2f, 0f, 0f), Vector3.right);
        yield return Esperar(0.6f);

        Assert.AreEqual(1, golpesAlJugador, "el proyectil normal debe golpear al jugador");
        Assert.IsTrue(p == null, "el proyectil debe destruirse al golpear");
    }

    [UnityTest]
    public IEnumerator SinReflejar_NoDanaASuPropioJefe()
    {
        // Sale desde dentro del jefe hacia el jugador, como en AtaqueProyectil.
        Disparar(new Vector3(0.3f, 0f, 0f), Vector3.right);
        yield return Esperar(0.2f);
        Assert.AreEqual(jefe.vidaMaxima, jefe.Vida, 0.001f);
    }

    [UnityTest]
    public IEnumerator Reflejado_CambiaDeDireccionYDejaDeSerEnemigo()
    {
        ProyectilJefe p = Disparar(new Vector3(2.5f, 0f, 0f), Vector3.right);
        yield return null;

        p.Reflect(Vector3.left);
        Assert.IsTrue(p.Reflejado);
        Assert.IsFalse(p.CompareTag(Tags.Enemigo), "reflejado no debe tener tag Enemigo (PlayerCollisions lo contaria como golpe)");

        float xAntes = p.transform.position.x;
        yield return Esperar(0.1f);
        Assert.Less(p.transform.position.x, xAntes, "debe moverse hacia la nueva direccion");
    }

    [UnityTest]
    public IEnumerator Reflejado_DanaAlJefeYNoAlJugador()
    {
        // Va hacia el jugador; antes de llegar se refleja de vuelta al jefe.
        ProyectilJefe p = Disparar(new Vector3(2.5f, 0f, 0f), Vector3.right);
        yield return null;
        p.Reflect(Vector3.left);
        yield return Esperar(0.6f);

        Assert.AreEqual(0, golpesAlJugador, "reflejado no debe golpear al jugador");
        Assert.AreEqual(jefe.vidaMaxima - DanoReflejadoPorDefecto, jefe.Vida, 0.001f, "debe danar al jefe que lo disparo");
        Assert.IsTrue(p == null, "debe destruirse al golpear al jefe");
    }

    [UnityTest]
    public IEnumerator Reflejado_PegadoAlJugador_NoLoGolpea()
    {
        // Reflejado justo encima del jugador: no debe contar como golpe al tocarlo.
        ProyectilJefe p = Disparar(new Vector3(4f, 0f, 0f), Vector3.up);
        p.Reflect(Vector3.up);
        yield return Esperar(0.2f);
        Assert.AreEqual(0, golpesAlJugador);
    }

    const float DanoReflejadoPorDefecto = 3f;
}
