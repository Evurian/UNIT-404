using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Bolas de agua (Tiamat) y de veneno (Apofis) con la malla de Blender (CrearProyectiles):
// prefabs bien armados, asignados a los ataques de cada jefe, y AtaqueProyectil respetando
// el tamano del ataque al usar un prefab.
// Ejecutar: Window > General > Test Runner > EditMode > ProyectilesModeloTests.
public class ProyectilesModeloTests
{
    static ProyectilJefe Cargar(string ruta)
    {
        var p = AssetDatabase.LoadAssetAtPath<ProyectilJefe>(ruta);
        if (p == null) Assert.Ignore("Falta " + ruta + " (UNIT-404 > Integrante 2 > Crear proyectiles).");
        return p;
    }

    static AtaqueProyectil Ataque(string rutaJefe, string nombre)
    {
        var jefe = AssetDatabase.LoadAssetAtPath<GameObject>(rutaJefe);
        Assert.IsNotNull(jefe, rutaJefe);
        var a = jefe.GetComponents<AtaqueProyectil>().FirstOrDefault(x => x.nombre == nombre);
        Assert.IsNotNull(a, nombre + " en " + rutaJefe);
        return a;
    }

    [TestCase(CrearProyectiles.RutaAgua)]
    [TestCase(CrearProyectiles.RutaVeneno)]
    public void Prefab_EstaBienArmado(string ruta)
    {
        ProyectilJefe p = Cargar(ruta);
        Assert.AreEqual(Tags.Enemigo, p.tag, "el tag Enemigo es el que golpea al jugador");
        var col = p.GetComponent<SphereCollider>();
        Assert.IsNotNull(col);
        Assert.IsTrue(col.isTrigger);
        Assert.AreEqual(0.5f, col.radius, 1e-4f, "mismo tamano que la esfera de prueba");
        Assert.IsTrue(p.GetComponent<Rigidbody>().isKinematic);

        var mf = p.GetComponentInChildren<MeshFilter>();
        Assert.IsNotNull(mf);
        Assert.AreNotSame(p.gameObject, mf.gameObject, "la malla va en un hijo (gira sin mover el collider)");
        Assert.IsNotNull(mf.GetComponent<GiroProyectil>());
        Assert.LessOrEqual(mf.sharedMesh.triangles.Length / 3, 2000, "se disparan varias a la vez");
        var mr = mf.GetComponent<MeshRenderer>();
        Assert.IsNotNull(mr.sharedMaterial);
        Assert.IsNotNull(mr.sharedMaterial.GetTexture("_BaseMap"));
        Assert.AreEqual(0f, mr.sharedMaterial.GetFloat("_Metallic"), "con metal 1 se veia negra");

        Vector3 tam = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.localScale);
        Assert.AreEqual(1f, Mathf.Max(tam.x, tam.y, tam.z), 0.02f, "la bola mide 1 m");
    }

    [Test]
    public void Veneno_BrillaParaVerseAOscuras()
    {
        Material m = Cargar(CrearProyectiles.RutaVeneno).GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Assert.IsTrue(m.IsKeywordEnabled("_EMISSION"));
        Color e = m.GetColor("_EmissionColor");
        Assert.Greater(e.g, e.r, "brillo verde");
        Assert.Greater(e.g, 0.3f);
    }

    [TestCase("Chorro de agua")]
    [TestCase("Esferas de agua")]
    public void Tiamat_UsaLaBolaDeAgua(string nombre)
    {
        ProyectilJefe agua = Cargar(CrearProyectiles.RutaAgua);
        Assert.AreSame(agua, Ataque("Assets/Integrante2/Prefabs/Tiamat.prefab", nombre).prefab);
    }

    [Test]
    public void Apofis_UsaLaBolaDeVeneno()
    {
        ProyectilJefe veneno = Cargar(CrearProyectiles.RutaVeneno);
        Assert.AreSame(veneno, Ataque("Assets/Integrante2/Prefabs/Apofis.prefab", "Veneno en arco").prefab);
    }

    [Test]
    public void Configurar_CopiaElProyectilALosAtaques()
    {
        ProyectilJefe agua = Cargar(CrearProyectiles.RutaAgua);
        var go = new GameObject("TiamatPrueba");
        try
        {
            var t = go.AddComponent<Tiamat>();
            t.proyectilAgua = agua;
            t.Configurar();
            Assert.IsTrue(go.GetComponents<AtaqueProyectil>().All(a => a.prefab == agua));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void AtaqueProyectil_ConPrefab_UsaSuTamanoYTag()
    {
        ProyectilJefe veneno = Cargar(CrearProyectiles.RutaVeneno);
        var go = new GameObject("AtaquePrueba");
        ProyectilJefe creado = null;
        try
        {
            var a = go.AddComponent<AtaqueProyectil>();
            a.prefab = veneno;
            a.tamano = 0.6f;
            MethodInfo crear = typeof(AtaqueProyectil).GetMethod("Crear", BindingFlags.NonPublic | BindingFlags.Instance);
            creado = (ProyectilJefe)crear.Invoke(a, new object[] { new Vector3(1f, 2f, 0f) });
            Assert.AreEqual(Vector3.one * 0.6f, creado.transform.localScale);
            Assert.AreEqual(Tags.Enemigo, creado.tag);
            Assert.AreEqual(new Vector3(1f, 2f, 0f), creado.transform.position);
        }
        finally
        {
            if (creado != null) Object.DestroyImmediate(creado.gameObject);
            Object.DestroyImmediate(go);
        }
    }
}
