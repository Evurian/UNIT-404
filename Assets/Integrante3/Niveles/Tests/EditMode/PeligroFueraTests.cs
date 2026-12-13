using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// El terreno a los costados del camino se podía pisar sin consecuencia: ahora quema (zona Contaminacion, daña tras
    /// unos segundos dentro), pero sin tapar nada que el jugador tenga que alcanzar (glifos, fragmentos, checkpoints,
    /// el cenote del glifo, la salida...).
    /// </summary>
    public class PeligroFueraTests
    {
        static readonly string[] Alcanzables = { "Glifo_", "Fragmento", "Checkpoint", "PlayerStart", "Portal", "Llave", "Salida", "Meta" };

        [TestCase("Nivel5_Mayas")]
        [TestCase("Nivel6_Aztecas")]
        [TestCase("Nivel7_Incas")]
        [TestCase("Nivel8_Archivo")]
        public void TerrenoDeLosCostados_DanaSinTaparLoAlcanzable(string nivel)
        {
            EditorSceneManager.OpenScene("Assets/Integrante3/Niveles/Escenas/" + nivel + ".unity");
            var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var zonas = new System.Collections.Generic.List<BoxCollider>();
            foreach (var t in todos)
                if (t.name.StartsWith("Peligro_Fuera_")) zonas.Add(t.GetComponent<BoxCollider>());
            Assert.IsNotEmpty(zonas, nivel + ": sin zonas de daño fuera del camino");

            foreach (var z in zonas)
            {
                Assert.IsNotNull(z, "zona sin BoxCollider");
                Assert.IsTrue(z.isTrigger, z.name + " debe ser trigger (se traspasa, no es muro)");
                Assert.AreEqual("Contaminacion", z.tag, z.name + ": el robot sólo recibe daño de zonas Contaminacion");
                Assert.AreEqual(2, z.gameObject.layer, z.name + ": debe ir en Ignore Raycast (ni cámara ni balas)");
            }

            foreach (var t in todos)
            {
                bool alcanzable = false;
                foreach (var p in Alcanzables) if (t.name.StartsWith(p)) alcanzable = true;
                if (!alcanzable || t.name.StartsWith("Peligro")) continue;
                foreach (var z in zonas)
                {
                    var b = z.bounds;
                    b.Expand(1f);
                    Assert.IsFalse(b.Contains(t.position), nivel + ": " + t.name + " quedó dentro de la zona de daño " + z.name);
                }
            }
        }

        [Test]
        public void CenoteDelGlifo_SigueLibre()
        {
            EditorSceneManager.OpenScene("Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity");
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name.StartsWith("Peligro_Fuera_"))
                {
                    var b = t.GetComponent<BoxCollider>().bounds;
                    for (float y = -5f; y <= 0f; y += 0.5f)
                        Assert.IsFalse(b.Contains(new Vector3(104f, y, 0f)), "el cenote del glifo (104,-5,0) quedó con daño: " + t.name);
                }
        }
    }
}
