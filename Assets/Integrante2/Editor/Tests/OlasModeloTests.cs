using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Olas de agua (coletazo de Tiamat) y de arena (ondas de Apofis) de CrearOlas: encajan en la
// caja del golpe (lo que se ve = lo que golpea), miran hacia donde avanzan, no chocan, y los
// jefes las usan. AtaqueBarrido las usa en lugar de la caja de prueba y las deja deshacerse.
// Ejecutar: Window > General > Test Runner > EditMode > OlasModeloTests.
public class OlasModeloTests
{
    static GameObject Cargar(string ruta)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (p == null) Assert.Ignore("Falta " + ruta + " (UNIT-404 > Integrante 2 > Crear olas).");
        return p;
    }

    static AtaqueBarrido Barrido(string rutaJefe, string nombre)
    {
        var jefe = AssetDatabase.LoadAssetAtPath<GameObject>(rutaJefe);
        Assert.IsNotNull(jefe, rutaJefe);
        var a = jefe.GetComponents<AtaqueBarrido>().FirstOrDefault(x => x.nombre == nombre);
        Assert.IsNotNull(a, nombre + " en " + rutaJefe);
        return a;
    }

    [TestCase(CrearOlas.RutaAgua)]
    [TestCase(CrearOlas.RutaArena)]
    [TestCase(CrearOlas.RutaTajo)]
    public void Ola_EncajaEnLaCajaUnidad(string ruta)
    {
        GameObject ola = Object.Instantiate(Cargar(ruta));
        try
        {
            MeshRenderer mr = ola.GetComponentInChildren<MeshRenderer>();
            Bounds b = mr.bounds;
            Assert.AreEqual(-0.5f, b.min.y, 0.02f, "base de la caja");
            Assert.AreEqual(0.5f, b.max.y, 0.02f, "la cresta llega justo al alto del golpe");
            Assert.AreEqual(1f, b.size.x, 0.02f, "fondo");
            Assert.AreEqual(1f, b.size.z, 0.02f, "grosor");
            Assert.AreEqual(0f, b.center.x, 0.02f);
            Assert.AreEqual(0f, b.center.z, 0.02f);
        }
        finally { Object.DestroyImmediate(ola); }
    }

    [TestCase(CrearOlas.RutaAgua)]
    [TestCase(CrearOlas.RutaArena)]
    [TestCase(CrearOlas.RutaTajo)]
    public void Ola_CrestaHaciaDondeAvanza(string ruta)
    {
        GameObject ola = Object.Instantiate(Cargar(ruta));
        try
        {
            MeshFilter mf = ola.GetComponentInChildren<MeshFilter>();
            Vector3[] vs = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
            float maxY = vs.Max(v => v.y);
            float zCresta = vs.Where(v => v.y > maxY - 0.1f).Average(v => v.z);
            Assert.Greater(zCresta, 0.05f, "la cresta va adelantada (+Z, hacia el jugador)");
        }
        finally { Object.DestroyImmediate(ola); }
    }

    [TestCase(CrearOlas.RutaAgua)]
    [TestCase(CrearOlas.RutaArena)]
    [TestCase(CrearOlas.RutaTajo)]
    public void Ola_SoloSeVe(string ruta)
    {
        GameObject ola = Cargar(ruta);
        Assert.IsEmpty(ola.GetComponentsInChildren<Collider>(true), "el golpe lo calcula AtaqueBarrido.Dentro");
        Assert.IsNotNull(ola.GetComponentInChildren<OlaVisual>());
        Assert.IsNotNull(ola.GetComponentInChildren<ParticleSystem>());
        Mesh m = ola.GetComponentInChildren<MeshFilter>().sharedMesh;
        Assert.LessOrEqual(m.triangles.Length / 3, 6000);
        Material mat = ola.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Assert.IsNotNull(mat.GetTexture("_BaseMap"));
    }

    [Test]
    public void Tiamat_ColetazoUsaOlaDeAgua()
    {
        Assert.AreSame(Cargar(CrearOlas.RutaAgua), Barrido("Assets/Integrante2/Prefabs/Tiamat.prefab", "Coletazo").prefabOla);
    }

    [Test]
    public void Apofis_OndasUsanOlaDeArena()
    {
        Assert.AreSame(Cargar(CrearOlas.RutaArena), Barrido("Assets/Integrante2/Prefabs/Apofis.prefab", "Ondas por el suelo").prefabOla);
    }

    [Test]
    public void Chiyou_TajoUsaLaMediaLunaRoja()
    {
        AtaqueBarrido tajo = Barrido("Assets/Integrante2/Prefabs/Chiyou.prefab", "Tajo");
        Assert.AreSame(Cargar(CrearOlas.RutaTajo), tajo.prefabOla);
        Assert.AreEqual(16f, tajo.velocidad, 0.01f, "balance: antes 22 m/s");
        Material mat = tajo.prefabOla.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Assert.AreEqual(1f, mat.GetFloat("_Surface"), "energia transparente (la textura trae el alfa)");
    }

    [Test]
    public void Detener_DejaQueLaOlaSeDeshaga()
    {
        GameObject prefab = Cargar(CrearOlas.RutaAgua);
        var go = new GameObject("BarridoPrueba");
        try
        {
            var a = go.AddComponent<AtaqueBarrido>();
            a.prefabOla = prefab;
            GameObject ola = Object.Instantiate(prefab);
            FieldInfo campo = typeof(AtaqueBarrido).GetField("indicador", BindingFlags.NonPublic | BindingFlags.Instance);
            campo.SetValue(a, ola);
            a.Detener();
            Assert.IsNull(campo.GetValue(a));
            Assert.IsTrue(ola == null, "fuera de Play la ola se borra en el acto");
        }
        finally { Object.DestroyImmediate(go); }
    }
}
