using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// PuertaArena: activa al jefe al entrar y, si el jefe se reinicia con el jugador ya dentro de la
// arena (reaparece en un checkpoint pasada la puerta), lo vuelve a activar sin tener que salir.
// Ejecutar: Window > General > Test Runner > EditMode > PuertaArenaTests.
public class PuertaArenaTests
{
    GameObject jugador, jefeObj, zonaObj;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-30f, 1f, 0f);      // fuera de la arena

        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Tiamat.prefab");
        if (p == null) Assert.Ignore("Falta el prefab de Tiamat");
        jefeObj = Object.Instantiate(p, new Vector3(28f, 3f, 0f), Quaternion.identity);

        // Arena de x 0 a 38, como en los niveles (puerta en 122, final en 160).
        zonaObj = new GameObject("ActivadorJefe");
        var caja = zonaObj.AddComponent<BoxCollider>();
        caja.isTrigger = true;
        caja.center = new Vector3(19f, 4.5f, 0f);
        caja.size = new Vector3(38f, 11f, 2f);
        zonaObj.SetActive(false);                    // configurar antes de Awake
        var puerta = zonaObj.AddComponent<PuertaArena>();
        puerta.mostrarFranja = false;
        puerta.jefe = jefeObj.GetComponent<JefeBase>();
        zonaObj.SetActive(true);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(zonaObj);
        Object.Destroy(jefeObj);
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        yield return null;
        yield return new ExitPlayMode();
    }

    static IEnumerator Cuadros(int n)
    {
        int f = Time.frameCount + n;
        while (Time.frameCount < f) yield return null;
    }

    [UnityTest]
    public IEnumerator FueraDeLaArena_ElJefeEspera()
    {
        JefeBase jefe = jefeObj.GetComponent<JefeBase>();
        yield return Cuadros(3);
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado);
    }

    [UnityTest]
    public IEnumerator DentroDeLaArena_SeActiva()
    {
        JefeBase jefe = jefeObj.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(2f, 1.5f, 0f);
        yield return Cuadros(3);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefe.Estado);
    }

    // El bug que se vio jugando el nivel 1: tras quedarse sin combustible, el jugador reaparecio en
    // el Checkpoint_2 (dentro de la arena), Tiamat se reinicio y ya no volvio a atacar.
    [UnityTest]
    public IEnumerator ReaparecerDentroDeLaArena_ElJefeReiniciadoVuelveAPelear()
    {
        JefeBase jefe = jefeObj.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(2f, 1.5f, 0f);
        yield return Cuadros(3);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefe.Estado, "empieza la pelea");
        jefe.TakeDamage(10f);

        GameEvents.RaisePlayerRespawned();                 // reaparece en el checkpoint, sin salir de la arena
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado, "el jefe se reinicia");
        Assert.AreEqual(jefe.vidaMaxima, jefe.Vida, "con la vida llena");
        yield return Cuadros(3);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefe.Estado, "y vuelve a pelear sin que el jugador salga y entre");
        Assert.AreEqual(0, jefe.FaseActual, "desde la fase 1");
    }

    [UnityTest]
    public IEnumerator Derrotado_NoSeReactiva()
    {
        JefeBase jefe = jefeObj.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(2f, 1.5f, 0f);
        yield return Cuadros(3);
        jefe.TakeDamage(jefe.vidaMaxima);
        yield return Cuadros(3);
        Assert.AreEqual(EstadoJefe.Derrotado, jefe.Estado);
    }

    // Bug visto jugando: el jefe mataba al jugador y este volvia al inicio del nivel, porque entro a la
    // arena volando por encima del Checkpoint_2 (trigger de 1 x 4 m) y nunca lo toco.
    [UnityTest]
    public IEnumerator EntrarALaArena_SinTocarElCheckpoint_ReapareceEnLaArena()
    {
        var cp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cp.name = "Checkpoint_2";
        cp.tag = Tags.Checkpoint;
        cp.transform.position = new Vector3(2f, 30f, 0f);      // lejos del camino del jugador
        cp.GetComponent<Collider>().isTrigger = true;

        jugador.AddComponent<Rigidbody>().useGravity = false;
        var respawn = jugador.AddComponent<PlayerRespawn>();
        yield return Cuadros(2);
        Assert.AreEqual(-1, respawn.LastCheckpointIndex);

        jugador.transform.position = new Vector3(10f, 1.5f, 0f);   // dentro de la arena
        yield return Cuadros(3);
        Assert.AreEqual(1, respawn.LastCheckpointIndex, "El checkpoint de la arena debe quedar como punto de reaparicion");
        Assert.IsFalse(respawn.NearCheckpoint, "No debe quedar 'cerca' de la terminal");
        Object.Destroy(cp);
    }

    [UnityTest]
    public IEnumerator BuscarCheckpointArena_IgnoraLosDeFueraDeLaZona()
    {
        var fuera = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fuera.name = "Checkpoint_1"; fuera.tag = Tags.Checkpoint; fuera.transform.position = new Vector3(-20f, 1f, 0f);
        var dentro = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dentro.name = "Checkpoint_2"; dentro.tag = Tags.Checkpoint; dentro.transform.position = new Vector3(3f, 1f, 0f);
        Physics.SyncTransforms();
        Assert.AreEqual(dentro.GetComponent<Collider>(), zonaObj.GetComponent<PuertaArena>().BuscarCheckpointArena());
        Object.Destroy(fuera); Object.Destroy(dentro);
        yield return null;
    }

    // ---- Encierro: no se puede salir de la arena hasta derrotar al jefe ----

    PuertaArena Puerta => zonaObj.GetComponent<PuertaArena>();

    [UnityTest]
    public IEnumerator FueraDeLaArena_LasParedesEstanAbiertas()
    {
        yield return Cuadros(3);
        Assert.IsFalse(Puerta.Cerrada);
        Assert.AreEqual(0f, Puerta.InicioArena, 0.01f, "la arena empieza en la puerta");
        Assert.AreEqual(38f, Puerta.FinArena, 0.01f, "y mide largoArena");
    }

    [UnityTest]
    public IEnumerator EnPelea_SeCierran_YAlDerrotarloSeAbren()
    {
        JefeBase jefe = jefeObj.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(5f, 1.5f, 0f);
        yield return Cuadros(3);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefe.Estado);
        Assert.IsTrue(Puerta.Cerrada, "pelea en curso: encerrado");

        jefe.TakeDamage(jefe.vidaMaxima);
        yield return Cuadros(3);
        Assert.AreEqual(EstadoJefe.Derrotado, jefe.Estado);
        Assert.IsFalse(Puerta.Cerrada, "jefe derrotado: se puede seguir");
    }

    // Recien entrado (aun sobre la puerta) no se cierra: la pared lo empujaria hacia fuera.
    [UnityTest]
    public IEnumerator EnLaPuerta_NoSeCierraHastaEstarDentro()
    {
        jugador.transform.position = new Vector3(0.5f, 1.5f, 0f);
        yield return Cuadros(3);
        Assert.AreNotEqual(EstadoJefe.Inactivo, jefeObj.GetComponent<JefeBase>().Estado, "el jefe ya pelea");
        Assert.IsFalse(Puerta.Cerrada);
        jugador.transform.position = new Vector3(3f, 1.5f, 0f);
        yield return Cuadros(2);
        Assert.IsTrue(Puerta.Cerrada);
    }

    [UnityTest]
    public IEnumerator AlMorir_ElJefeSeReiniciaYLasParedesSeAbren()
    {
        JefeBase jefe = jefeObj.GetComponent<JefeBase>();
        jugador.transform.position = new Vector3(5f, 1.5f, 0f);
        yield return Cuadros(3);
        Assert.IsTrue(Puerta.Cerrada);

        GameEvents.RaisePlayerRespawned();
        jugador.transform.position = new Vector3(-30f, 1f, 0f);     // reaparece fuera
        yield return Cuadros(2);
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado);
        Assert.IsFalse(Puerta.Cerrada);
    }

    // Con fisica: volando hacia la entrada o hacia la salida, el jugador no sale de la arena.
    [UnityTest]
    public IEnumerator EnPelea_ElJugadorNoPuedeSalirPorNingunLado([Values(-1f, 1f)] float sentido)
    {
        var rb = jugador.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.position = new Vector3(sentido < 0f ? 4f : 34f, 1.5f, 0f);
        jugador.transform.position = rb.position;
        yield return Cuadros(3);
        Assert.IsTrue(Puerta.Cerrada);

        for (int i = 0; i < 60; i++)
        {
            rb.linearVelocity = new Vector3(12f * sentido, 0f, 0f);
            yield return new WaitForFixedUpdate();
        }
        float x = rb.position.x;
        Assert.That(x, Is.InRange(0f, 38f), "el jugador sigue dentro de la arena (x = " + x + ")");
    }
}
