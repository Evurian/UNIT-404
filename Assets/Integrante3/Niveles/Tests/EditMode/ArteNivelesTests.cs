using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Arte de los niveles 5 a 8 (kits de Blender): misma regla que los niveles 1-4 del Integrante 4.
    /// Un nivel cuya cultura aún no tiene kit se ignora.
    /// </summary>
    public class ArteNivelesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };

        static Transform[] Kits(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var raiz = GameObject.Find("Nivel").transform;
            var kits = raiz.Cast<Transform>().Where(t => t.name.StartsWith("Kit_")).ToArray();
            if (kits.Length == 0) Assert.Ignore(nivel + " aún no tiene kit de su cultura");
            return kits;
        }

        [TestCaseSource(nameof(Niveles))]
        public void Kit_NuncaSobresaleDeSuCollider(string nivel)
        {
            foreach (var kit in Kits(nivel))
            {
                var bloque = GameObject.Find("Nivel").transform.Find(kit.name.Substring(4));
                Assert.IsNotNull(bloque, "sin bloque para " + kit.name);
                float tope = bloque.GetComponent<Collider>().bounds.max.y;
                var rs = kit.GetComponentsInChildren<Renderer>();
                Bounds vis = rs[0].bounds; foreach (var r in rs) vis.Encapsulate(r.bounds);
                Assert.LessOrEqual(vis.max.y, tope + 0.05f, kit.name + " sobresale del collider");
            }
        }

        [TestCaseSource(nameof(Niveles))]
        public void Kit_ElBloqueGrisQuedaComoColliderInvisible(string nivel)
        {
            foreach (var kit in Kits(nivel))
            {
                var bloque = GameObject.Find("Nivel").transform.Find(kit.name.Substring(4));
                Assert.IsFalse(bloque.GetComponent<MeshRenderer>().enabled, bloque.name + " sigue visible bajo su kit");
                Assert.IsTrue(bloque.GetComponent<Collider>().enabled);
                Assert.IsNull(kit.GetComponentInChildren<Collider>(), kit.name + " no debe traer collider propio");
            }
        }
    }
}
