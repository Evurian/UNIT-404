using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// El terreno a los costados del camino se podía pisar sin consecuencia: ahora quema (SueloPeligroso: se pisa un poco más
    /// abajo que el camino y quita vida al entrar y cada poco), pero sin tapar nada que el jugador tenga que alcanzar (glifos, fragmentos, checkpoints,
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
            if (nivel == "Nivel6_Aztecas")
            {
                // al lado del camino está el lago, por debajo de la zona de caída: caer ahí ya cuesta una vida
                Assert.IsEmpty(zonas, "el lago de Texcoco no necesita suelo peligroso");
                return;
            }
            Assert.IsNotEmpty(zonas, nivel + ": sin zonas de daño fuera del camino");

            var tipo = System.Type.GetType("Unit404.Integrante3.SueloPeligroso, Assembly-CSharp");
            var camino = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => !c.isTrigger && (c.name.StartsWith("Suelo_") || c.name.StartsWith("SenderoLateral"))).ToArray();
            Assert.IsNotEmpty(camino);
            float alturaCamino = camino.Min(c => c.bounds.max.y);
            foreach (var z in zonas)
            {
                Assert.IsNotNull(z, "zona sin BoxCollider");
                Assert.IsTrue(z.isTrigger, z.name + " debe ser trigger (el daño se atraviesa)");
                Assert.AreEqual(2, z.gameObject.layer, z.name + ": debe ir en Ignore Raycast (ni cámara ni balas)");
                var dano = z.GetComponent(tipo);
                Assert.IsNotNull(dano, z.name + " no hace daño");
                float superficie = (float)tipo.GetField("superficie").GetValue(dano);
                // se pisa (no se cae al vacío, que reaparece sin quitar vida) y queda por debajo del camino
                var suelo = z.GetComponentsInChildren<BoxCollider>().FirstOrDefault(c => c.name == "Peligro_Suelo");
                Assert.IsNotNull(suelo, z.name + " no tiene suelo: el robot lo atraviesa");
                Assert.IsFalse(suelo.isTrigger);
                Assert.AreEqual(superficie, suelo.bounds.max.y, 0.01f, z.name + ": su suelo no está a la altura del terreno");
                Assert.LessOrEqual(superficie, alturaCamino - 0.5f, z.name + ": el terreno peligroso queda al ras del camino");
                Assert.Greater(z.bounds.max.y, superficie + 0.3f, z.name + ": el robot de pie no entra en la zona");
                Assert.Less(z.bounds.max.y, alturaCamino, z.name + ": la zona llega hasta el camino");
                foreach (var c in camino)
                {
                    var bz = z.bounds; var bc = c.bounds;
                    bool cruza = bz.min.x < bc.max.x - 0.01f && bz.max.x > bc.min.x + 0.01f && bz.min.z < bc.max.z - 0.01f && bz.max.z > bc.min.z + 0.01f;
                    Assert.IsFalse(cruza, z.name + " está bajo " + c.name);
                }
            }
            if (nivel == "Nivel8_Archivo")
            {
                Assert.IsNotNull(Object.FindFirstObjectByType(System.Type.GetType("Unit404.Integrante3.RayosSuelo, Assembly-CSharp")), "el Archivo no avisa con rayos");
                Assert.IsTrue(zonas.All(z => z.GetComponentInChildren<ParticleSystem>() != null), "alguna zona del Archivo sin chispas");
            }

            foreach (var t in todos)
            {
                bool alcanzable = false;
                foreach (var p in Alcanzables) if (t.name.StartsWith(p)) alcanzable = true;
                if (!alcanzable || t.name.StartsWith("Peligro")) continue;
                foreach (var z in zonas)
                {
                    var caja = z.bounds;
                    caja.Expand(1f);
                    Assert.IsFalse(caja.Contains(t.position), nivel + ": " + t.name + " quedó dentro de la zona de daño " + z.name);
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
