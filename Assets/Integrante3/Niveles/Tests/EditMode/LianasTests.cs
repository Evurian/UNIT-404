using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Lianas del nivel 5: se balancean de lado a lado cruzando el camino (a lo largo chocaban con los anillos
    /// propulsores) y llevan una piedra atada en la punta que también es obstáculo.
    /// </summary>
    public class LianasTests
    {
        [Test]
        public void Lianas_CruzanElCaminoConUnaPiedraYNoTocanLosAnillos()
        {
            EditorSceneManager.OpenScene("Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity");
            var tipo = System.Type.GetType("Unit404.Integrante3.ObstaculoPendulo, Assembly-CSharp");
            var lianas = Object.FindObjectsByType(tipo, FindObjectsSortMode.None).Cast<Component>().Where(c => c.name.StartsWith("Liana_")).ToArray();
            Assert.AreEqual(3, lianas.Length);
            var anillos = GameObject.FindGameObjectsWithTag("Propulsor");
            foreach (var l in lianas)
            {
                Assert.AreEqual(Vector3.right, (Vector3)tipo.GetField("eje").GetValue(l), l.name + " debe balancearse de lado a lado");
                var piedra = l.transform.Find("Roca_" + l.name);
                Assert.IsNotNull(piedra, l.name + " sin piedra colgando");
                Assert.AreEqual("Obstaculo", piedra.tag);
                Assert.IsTrue(piedra.GetComponentsInChildren<Renderer>().Any(r => r.transform != piedra), l.name + ": la piedra no tiene arte");
                // al balancearse en Z la liana nunca sale de su X: deja libres los anillos
                float minDist = anillos.Min(a => Mathf.Abs(a.transform.position.x - l.transform.position.x));
                Assert.Greater(minDist, 1.25f + 0.5f, l.name + " pasa por un anillo");
            }
        }
    }
}
