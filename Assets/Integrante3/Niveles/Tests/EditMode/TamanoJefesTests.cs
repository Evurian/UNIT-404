using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Los jefes 5-8 son del tamaño de los de los niveles 1-4 (de 7 a 12 m, a escala 3): grandes frente al robot (1 m),
    /// con el collider a su medida y de pie en su arena.
    /// </summary>
    public class TamanoJefesTests
    {
        [TestCase("Nivel5_Mayas", 5.5f, 7f)]
        [TestCase("Nivel6_Aztecas", 6.5f, 8f)]
        [TestCase("Nivel7_Incas", 7f, 8.5f)]
        [TestCase("Nivel8_Archivo", 6f, 7.5f)]
        public void Jefe_DelTamanoDeLosDeLosNiveles1a4(string nivel, float minimo, float maximo)
        {
            EditorSceneManager.OpenScene("Assets/Integrante3/Niveles/Escenas/" + nivel + ".unity");
            var jefe = GameObject.FindWithTag("Jefe");
            var modelo = jefe.transform.Find("Modelo");
            Assert.IsNotNull(modelo);
            var rs = modelo.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Assert.That(b.size.y, Is.InRange(minimo, maximo), jefe.name + ": alto");
            Assert.AreEqual(jefe.transform.position.y, b.min.y, 0.15f, jefe.name + ": no está de pie en su sitio");
            var col = jefe.GetComponent<CapsuleCollider>();
            Assert.That(col.bounds.size.y, Is.InRange(minimo, maximo), jefe.name + ": el collider no tiene su tamaño");
        }
    }
}
