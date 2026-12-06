using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Jefes puestos en los niveles del Integrante 4 por InsertarJefes (UNIT-404 > Integrante 2 >
// Insertar jefes en niveles). Lee las escenas guardadas; no las modifica.
// Ejecutar: Window > General > Test Runner > EditMode > InsertarJefesTests.
public class InsertarJefesTests
{
    const string Carpeta = "Assets/Integrante4/Scenes/";

    static Scene Abrir(string nombre)
    {
        string ruta = Carpeta + nombre + ".unity";
        if (!System.IO.File.Exists(ruta)) Assert.Ignore("No existe " + ruta);
        Scene s = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        Physics.SyncTransforms();   // Collider.bounds al dia
        return s;
    }

    static JefeBase ElJefe(string tipo)
    {
        JefeBase[] jefes = Object.FindObjectsByType<JefeBase>(FindObjectsSortMode.None);
        Assert.AreEqual(1, jefes.Length, "un solo jefe en el nivel");
        Assert.AreEqual(tipo, jefes[0].GetType().Name);
        return jefes[0];
    }

    [TestCase("Nivel1_Mesopotamia", "Tiamat", "Assets/Integrante2/Prefabs/Tiamat.prefab")]
    [TestCase("Nivel2_Egipto", "Apofis", "Assets/Integrante2/Prefabs/Apofis.prefab")]
    [TestCase("Nivel3_Grecia", "Cronos", "Assets/Integrante2/Prefabs/Cronos.prefab")]
    [TestCase("Nivel4_China", "Chiyou", "Assets/Integrante2/Prefabs/Chiyou.prefab")]
    public void Nivel_TieneSuJefeEnLaArenaEnLugarDelMarcador(string escena, string tipo, string prefab)
    {
        Abrir(escena);
        JefeBase jefe = ElJefe(tipo);
        Assert.AreEqual(prefab, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(jefe.gameObject), "instancia del prefab");

        GameObject[] conTag = GameObject.FindGameObjectsWithTag(Tags.Jefe);
        Assert.AreEqual(1, conTag.Length, "el nivel exige un solo objeto con tag Jefe (sin marcador)");
        Assert.AreSame(jefe.gameObject, conTag[0]);

        Vector3 p = jefe.transform.position;
        Assert.AreEqual(0f, p.z, 0.0001f, "en el plano del jugador");
        Assert.Greater(p.x, LevelSceneBuilder.ArenaStartX + 10f, "lejos de la puerta");
        Assert.Less(p.x, LevelSceneBuilder.ArenaEndX, "dentro de la arena");
    }

    [TestCase("Nivel1_Mesopotamia", "Tiamat")]
    [TestCase("Nivel2_Egipto", "Apofis")]
    [TestCase("Nivel3_Grecia", "Cronos")]
    [TestCase("Nivel4_China", "Chiyou")]
    public void Jefe_ApoyadoEnElSueloDeLaArena(string escena, string tipo)
    {
        Scene s = Abrir(escena);
        JefeBase jefe = ElJefe(tipo);
        float suelo = InsertarJefes.AlturaSuelo(s, jefe.transform.position.x);
        Assert.AreEqual(suelo, InsertarJefes.Fondo(jefe.GetComponent<Collider>()), 0.02f, "base del jefe en el suelo");
        if (escena.StartsWith("Nivel1")) Assert.AreEqual(10f, suelo, 0.01f, "cima del zigurat");
        if (escena.StartsWith("Nivel3")) Assert.AreEqual(10f, suelo, 0.01f, "suelo de las ruinas");
        if (escena.StartsWith("Nivel4")) Assert.AreEqual(6f, suelo, 0.01f, "adarve del tramo ancho");
    }

    [TestCase("Nivel1_Mesopotamia", "Tiamat")]
    [TestCase("Nivel2_Egipto", "Apofis")]
    [TestCase("Nivel3_Grecia", "Cronos")]
    [TestCase("Nivel4_China", "Chiyou")]
    public void Jefe_CuerpoYAntorchasDentroDeLaArena(string escena, string tipo)
    {
        Abrir(escena);
        JefeBase jefe = ElJefe(tipo);
        foreach (Collider c in jefe.GetComponentsInChildren<Collider>(true))
        {
            Assert.GreaterOrEqual(c.bounds.min.x, LevelSceneBuilder.ArenaStartX + 2f, c.name + " pasa la puerta");
            Assert.LessOrEqual(c.bounds.max.x, LevelSceneBuilder.ArenaEndX, c.name + " sale de la arena");
        }
    }

    [TestCase("Nivel1_Mesopotamia", "Tiamat")]
    [TestCase("Nivel2_Egipto", "Apofis")]
    [TestCase("Nivel3_Grecia", "Cronos")]
    [TestCase("Nivel4_China", "Chiyou")]
    public void PuertaArena_FranjaDeLaEntradaConElCheckpoint(string escena, string tipo)
    {
        Abrir(escena);
        JefeBase jefe = ElJefe(tipo);
        PuertaArena[] puertas = Object.FindObjectsByType<PuertaArena>(FindObjectsSortMode.None);
        Assert.AreEqual(1, puertas.Length);
        PuertaArena p = puertas[0];
        Assert.AreEqual(InsertarJefes.NombreActivador, p.name);
        Assert.AreEqual("PuertaArena", p.transform.parent.name, "dentro de la puerta del nivel (alli reaparece el jugador)");
        Assert.AreSame(jefe, p.jefe);
        Assert.IsFalse(p.mostrarFranja, "en el juego no se ve la franja de prueba");
        var caja = p.GetComponent<BoxCollider>();
        Assert.IsTrue(caja.isTrigger);
        Assert.AreEqual(p.transform.parent.position.x, caja.bounds.min.x, 0.01f, "empieza en la puerta");
        Assert.AreEqual(p.transform.parent.position.x + InsertarJefes.LargoActivador, caja.bounds.max.x, 0.01f, "franja de la entrada");
        Assert.Less(caja.bounds.max.x, jefe.transform.position.x, "el jefe espera mas alla de la franja");

        // Al perder una vida o quedarse sin combustible, el jugador reaparece en el ultimo checkpoint,
        // que esta pasada la puerta: tiene que quedar dentro para que el jefe reiniciado se reactive.
        GameObject cp = GameObject.Find("Checkpoint_2");
        Assert.IsNotNull(cp);
        Assert.IsTrue(p.JugadorDentro(cp.transform.position), "Checkpoint_2 (reaparicion) dentro de la zona");
        Assert.IsTrue(p.JugadorDentro(p.transform.parent.position + Vector3.right * 0.5f), "la puerta del nivel (reaparicion tras caer)");

        Assert.LessOrEqual(caja.bounds.min.y, InsertarJefes.AlturaSuelo(p.gameObject.scene, caja.bounds.center.x) + 0.01f, "toca el suelo");
        // 2.5D: el camino de 2 m; 3D (nivel 4): todo el ancho por donde vuela el jugador.
        float mitad = InsertarJefes.EsNivel3D(p.gameObject.scene) ? InsertarJefes.AnchoArena3D / 2f : 1f;
        Assert.LessOrEqual(caja.bounds.max.z, mitad + 0.01f, "fondo de la zona");
        Assert.GreaterOrEqual(caja.bounds.min.z, -mitad - 0.01f, "fondo de la zona");
    }

    [Test]
    public void Apofis_AntorchasEntreLaPuertaYElJefe()
    {
        Abrir("Nivel2_Egipto");
        var apofis = (Apofis)ElJefe("Apofis");
        Antorcha[] antorchas = apofis.GetComponentsInChildren<Antorcha>(true);
        Assert.AreEqual(4, antorchas.Length, "las antorchas del prefab");
        foreach (Antorcha a in antorchas)
        {
            Vector3 p = a.transform.position;
            Assert.Greater(p.x, LevelSceneBuilder.ArenaStartX + 2f, a.name);
            Assert.Less(p.x, apofis.transform.position.x, a.name);
            Assert.AreEqual(0f, p.z, 0.0001f, a.name + " en el plano de los disparos");
        }
    }

    [Test]
    public void NumeroNivel_LeeElNombreDeLaEscena()
    {
        Assert.AreEqual(1, InsertarJefes.NumeroNivel("Nivel1_Mesopotamia"));
        Assert.AreEqual(2, InsertarJefes.NumeroNivel("Nivel2_Egipto"));
        Assert.AreEqual(0, InsertarJefes.NumeroNivel("Transicion1_Mesopotamia"));
        Assert.IsTrue(InsertarJefes.Jefes.Any(j => j.nivel == 1 && j.marcador == "Tiamat"));
    }

    // Nivel 3 (3D): Cronos camina hacia el jugador sin salir de las ruinas ni pisar los braseros
    // (x 127 y 156, a z +-3,4).
    [Test]
    public void Nivel3_ArenaAnchaYPersecucionEntreLosBraseros()
    {
        Scene s = Abrir("Nivel3_Grecia");
        Assert.IsTrue(InsertarJefes.EsNivel3D(s), "el nivel 3 es 3D");
        JefeBase jefe = ElJefe("Cronos");
        var p = Object.FindObjectsByType<PuertaArena>(FindObjectsSortMode.None)[0];
        Assert.AreEqual(InsertarJefes.AnchoArena3D, p.GetComponent<BoxCollider>().size.z, 0.01f, "zona de todo el ancho");

        var per = jefe.GetComponent<PersecucionJefe>();
        Assert.IsNotNull(per, "Cronos persigue al jugador");
        float x = jefe.transform.position.x;
        Assert.GreaterOrEqual(x + per.limitesX.x, 127.5f + 1.5f - 0.01f, "no pisa los braseros de la entrada");
        Assert.LessOrEqual(x + per.limitesX.y, 155.5f - 1.5f + 0.01f, "ni los del fondo");
        Assert.LessOrEqual(per.limitesZ.y + 1.5f, 4f, "no sale del suelo de 8 m");
    }

    // Nivel 4 (3D): la zona de la arena cubre todo el ancho por donde vuela el jugador y Chiyou
    // camina hacia el sin salir del tramo ancho.
    [Test]
    public void Nivel4_ArenaAnchaYPersecucionDentroDelTramo()
    {
        Scene s = Abrir("Nivel4_China");
        Assert.IsTrue(InsertarJefes.EsNivel3D(s), "el nivel 4 es 3D");
        JefeBase jefe = ElJefe("Chiyou");
        var p = Object.FindObjectsByType<PuertaArena>(FindObjectsSortMode.None)[0];
        Assert.AreEqual(InsertarJefes.AnchoArena3D, p.GetComponent<BoxCollider>().size.z, 0.01f, "zona de todo el ancho");
        Assert.IsTrue(p.JugadorDentro(new Vector3(124f, 8f, 9f)), "entrar volando sobre el sendero lateral tambien cuenta");

        var per = jefe.GetComponent<PersecucionJefe>();
        Assert.IsNotNull(per, "Chiyou persigue al jugador");
        float x = jefe.transform.position.x;
        Assert.GreaterOrEqual(x + per.limitesX.x, LevelSceneBuilder.ArenaStartX, "no cruza la puerta");
        Assert.LessOrEqual(x + per.limitesX.y, LevelSceneBuilder.ArenaEndX, "no pasa del final del tramo");
    }
}
