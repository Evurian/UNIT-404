using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Columnas de Cronos (CrearColumnas): el prefab con sus 3 variantes de marmol, la estela de arena dorada,
// la rotura al chocar y que Cronos las lance en sus dos ataques de columnas.
// Ejecutar: Window > General > Test Runner > EditMode > ColumnasCronosTests.
public class ColumnasCronosTests
{
    static GameObject Prefab()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(CrearColumnas.RutaColumna);
        if (p == null) Assert.Ignore("Falta el prefab: UNIT-404 > Integrante 2 > Crear columnas de Cronos");
        return p;
    }

    [Test]
    public void Prefab_TresVariantesDeMarmolQueGiranYGolpeanComoAntes()
    {
        GameObject p = Prefab();
        Assert.IsTrue(p.CompareTag(Tags.Enemigo), "golpea al jugador");
        Assert.AreEqual(LayerMask.NameToLayer("Proyectil"), p.layer);
        Assert.IsNotNull(p.GetComponent<ProyectilJefe>());
        var col = p.GetComponent<SphereCollider>();
        Assert.IsTrue(col != null && col.isTrigger);
        Assert.AreEqual(CrearColumnas.RadioGolpe, col.radius, 0.001f);

        Transform modelos = p.transform.Find("Modelos");
        Assert.IsNotNull(modelos.GetComponent<VarianteAleatoria>());
        var giro = modelos.GetComponent<GiroProyectil>();
        Assert.IsNotNull(giro, "gira en el aire");
        Assert.AreEqual(0f, giro.pulso, "es piedra: no se estira");
        CollectionAssert.AreEqual(CrearColumnas.Variantes, modelos.Cast<Transform>().Select(t => t.name).ToArray());
        foreach (Transform v in modelos)
        {
            Mesh m = v.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(m, v.name);
            Material mat = v.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsNotNull(mat.GetTexture("_BaseMap"), "marmol con textura");
            Assert.IsNotNull(mat.GetTexture("_EmissionMap"), "grietas doradas");
            // Fuste de 1 m de diametro (el capitel es mas ancho) y nada mayor de 1,5 m.
            Vector3 t = Vector3.Scale(m.bounds.size, v.localScale);
            Assert.Less(Mathf.Max(t.x, t.y, t.z), 1.5f, v.name + " demasiado grande");
            Assert.Greater(Mathf.Max(t.x, t.y, t.z), 0.9f, v.name + " demasiado chica");
        }
        Assert.IsNotNull(p.transform.Find("Estela").GetComponent<ParticleSystem>(), "hilo de arena dorada");
    }

    [Test]
    public void Prefab_SeRompeEnPedazosPolvoYDestellos()
    {
        GameObject rotura = Prefab().GetComponent<ProyectilJefe>().efectoImpacto;
        Assert.IsNotNull(rotura);
        var nombres = rotura.GetComponentsInChildren<ParticleSystem>().Select(s => s.name).ToArray();
        CollectionAssert.IsSupersetOf(nombres, new[] { "Trozos", "Polvo", "Destellos" });
        var trozos = rotura.transform.Find("Trozos").GetComponent<ParticleSystemRenderer>();
        Assert.AreEqual(ParticleSystemRenderMode.Mesh, trozos.renderMode);
        Assert.AreEqual(3, trozos.meshCount, "los 3 pedazos de Blender");
        Assert.IsTrue(rotura.GetComponentsInChildren<ParticleSystem>().All(s => !s.main.loop), "una sola vez");
    }

    [Test]
    public void Cronos_LanzaLasColumnasDeMarmol()
    {
        var cronos = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Cronos.prefab").GetComponent<Cronos>();
        ProyectilJefe columna = Prefab().GetComponent<ProyectilJefe>();
        Assert.AreSame(columna, cronos.columna);
        var ataques = cronos.GetComponents<AtaqueProyectil>().Where(a => a.nombre.StartsWith("Columnas")).ToArray();
        Assert.AreEqual(2, ataques.Length, "columnas y columnas con eco");
        foreach (AtaqueProyectil a in ataques)
        {
            Assert.AreSame(columna, a.prefab, a.nombre);
            Assert.AreEqual(1.4f, a.tamano, 0.001f, "mismo tamano que el cilindro de prueba");
        }
    }

    // ---------------------------------------------------------------- en juego

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (!TestContext.CurrentContext.Test.Name.StartsWith("EnJuego_")) yield break;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EnJuego_CaeGirandoUnaVarianteYSeRompeContraElSuelo()
    {
        GameObject prefab = Prefab();
        var suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        suelo.transform.localScale = new Vector3(30f, 1f, 30f);
        suelo.transform.position = new Vector3(0f, -0.5f, 0f);

        ProyectilJefe p = Object.Instantiate(prefab, new Vector3(0f, 6f, 0f), Quaternion.identity).GetComponent<ProyectilJefe>();
        p.transform.localScale = Vector3.one * 1.4f;
        p.Lanzar(new Vector3(1f, 0.6f, 0f), 6f, null);
        p.gravedad = 12f;
        yield return null;

        Transform modelos = p.transform.Find("Modelos");
        Assert.AreEqual(1, modelos.Cast<Transform>().Count(t => t.gameObject.activeSelf), "una sola variante visible");
        Quaternion antes = modelos.localRotation;
        // Por tiempo de juego (en -batchmode WaitForSeconds vuelve antes de que avance Time.time).
        float t0 = Time.time, tope = Time.realtimeSinceStartup + 3f;
        while (Time.time - t0 < 0.2f && Time.realtimeSinceStartup < tope) yield return null;
        Assert.Greater(Quaternion.Angle(antes, modelos.localRotation), 5f, "gira en el aire");

        float limite = Time.realtimeSinceStartup + 5f;
        while (p != null && Time.realtimeSinceStartup < limite) yield return null;
        Assert.IsTrue(p == null, "se destruye al tocar el suelo");
        var rotura = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).FirstOrDefault(s => s.name == "Trozos");
        Assert.IsNotNull(rotura, "deja la rotura");
        Assert.AreEqual(1.4f, rotura.transform.parent.localScale.x, 0.01f, "del tamano de la columna");
        Assert.Less(rotura.transform.position.y, 2f, "en el suelo");
    }
}
