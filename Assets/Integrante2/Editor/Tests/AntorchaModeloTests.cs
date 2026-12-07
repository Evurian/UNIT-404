using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Antorchas de Apofis con el brasero de Blender (CrearAntorchaApofis): el pie llega al suelo en
// cada antorcha, la llama es la que Antorcha enciende/apaga, el blanco de los disparos no cambia
// y el modelo no choca con nada.
// Ejecutar: Window > General > Test Runner > EditMode > AntorchaModeloTests.
public class AntorchaModeloTests
{
    const string RutaApofis = "Assets/Integrante2/Prefabs/Apofis.prefab";

    static GameObject Modelo()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(CrearAntorchaApofis.RutaPrefab);
        if (p == null) Assert.Ignore("Falta " + CrearAntorchaApofis.RutaPrefab + " (UNIT-404 > Integrante 2 > Crear antorcha de Apofis).");
        return p;
    }

    [Test]
    public void Modelo_TienePiezasYNoChoca()
    {
        GameObject m = Modelo();
        foreach (string n in new[] { "Brasero", "Rescoldo", "Fuste", "Base", "Llama" })
            Assert.IsNotNull(m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n), n);
        Assert.IsEmpty(m.GetComponentsInChildren<Collider>(true), "el blanco es el collider de la Antorcha");
        Assert.IsFalse(m.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Brasas"),
                       "LevelSceneTests no admite un objeto 'Brasas' en el recorrido");
        Assert.IsNotNull(m.GetComponent<PieAntorcha>());
        Assert.IsNotNull(m.transform.Find("Llama").GetComponent<LlamaParpadeo>());
        int tris = m.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
        Assert.LessOrEqual(tris, 4000, "son 4 antorchas en escena");
    }

    [TestCase(4f)]
    [TestCase(6.5f)]
    public void Pie_LlegaAlSuelo(float altura)
    {
        GameObject m = Object.Instantiate(Modelo());
        try
        {
            m.GetComponent<PieAntorcha>().Ajustar(altura);
            float abajo = m.GetComponentsInChildren<MeshRenderer>().Min(r => r.bounds.min.y);
            Assert.AreEqual(-altura, abajo, 0.03f, "la peana apoya en el suelo");
            Renderer fuste = m.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Fuste");
            Renderer peana = m.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Base");
            Assert.LessOrEqual(fuste.bounds.min.y, peana.bounds.max.y + 0.01f, "el fuste entra en la peana (sin hueco)");
        }
        finally { Object.DestroyImmediate(m); }
    }

    [Test]
    public void Modelo_VaDetrasDelPlanoDelJugador()
    {
        GameObject m = Object.Instantiate(Modelo());
        try
        {
            float delante = m.GetComponentsInChildren<MeshRenderer>().Min(r => r.bounds.min.z);
            Assert.Greater(delante, 0.1f, "el jugador (z = 0) pasa por delante sin atravesarlo");
        }
        finally { Object.DestroyImmediate(m); }
    }

    [Test]
    public void Apofis_AntorchasConBraseroQueLlegaAlSuelo()
    {
        var apofis = AssetDatabase.LoadAssetAtPath<GameObject>(RutaApofis);
        Assert.IsNotNull(apofis);
        Modelo();
        Antorcha[] antorchas = apofis.GetComponentsInChildren<Antorcha>(true);
        Assert.AreEqual(4, antorchas.Length);
        GameObject inst = Object.Instantiate(apofis);
        try
        {
            Collider c = inst.GetComponent<Collider>();
            Physics.SyncTransforms();
            CapsuleCollider cap = (CapsuleCollider)c;
            float suelo = inst.transform.position.y + (cap.center.y - cap.height * 0.5f) * inst.transform.lossyScale.y;
            foreach (Antorcha a in inst.GetComponentsInChildren<Antorcha>(true))
            {
                Assert.IsNotNull(a.transform.Find("Brasero"), a.name + " con brasero");
                Assert.AreEqual("Llama", a.llama.name, a.name + ": Antorcha apaga la llama del brasero");
                Assert.IsTrue(a.llama.transform.IsChildOf(a.transform));
                float abajo = a.GetComponentsInChildren<MeshRenderer>().Min(r => r.bounds.min.y);
                Assert.AreEqual(suelo, abajo, 0.05f, a.name + ": el pie llega al suelo");
                var caja = a.GetComponent<BoxCollider>();
                Assert.IsNotNull(caja, a.name + ": blanco de los disparos");
                Assert.IsTrue(caja.isTrigger);
            }
        }
        finally { Object.DestroyImmediate(inst); }
    }
}
