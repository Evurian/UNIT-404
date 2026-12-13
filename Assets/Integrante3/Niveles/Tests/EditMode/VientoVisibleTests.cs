using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>Las zonas de viento empujaban al robot sin que se viera nada: cada una lleva ráfagas que van hacia donde empuja.</summary>
    public class VientoVisibleTests
    {
        [TestCase("Nivel7_Incas")]
        [TestCase("Nivel8_Archivo")]
        public void CadaZonaDeViento_TieneRafagasEnSuDireccion(string nivel)
        {
            EditorSceneManager.OpenScene("Assets/Integrante3/Niveles/Escenas/" + nivel + ".unity");
            var tipo = System.Type.GetType("Unit404.Integrante3.ZonaViento, Assembly-CSharp");
            var zonas = Object.FindObjectsByType(tipo, FindObjectsSortMode.None);
            Assert.IsNotEmpty(zonas, nivel + " sin zonas de viento");
            foreach (Component z in zonas)
            {
                Vector3 fuerza = (Vector3)tipo.GetField("fuerza").GetValue(z);
                var go = GameObject.Find(z.name + "_Rafagas");
                Assert.IsNotNull(go, z.name + " no se ve");
                var ps = go.GetComponent<ParticleSystem>();
                Assert.IsTrue(ps.main.loop && ps.main.playOnAwake, z.name + ": las ráfagas no se ven siempre");
                Assert.Greater(ps.emission.rateOverTime.constant, 0f, z.name + ": sin ráfagas");
                var v = ps.velocityOverLifetime;
                Vector3 vel = new Vector3((v.x.constantMin + v.x.constantMax) / 2f, (v.y.constantMin + v.y.constantMax) / 2f, (v.z.constantMin + v.z.constantMax) / 2f);
                Assert.Greater(Vector3.Dot(vel.normalized, fuerza.normalized), 0.99f, z.name + ": las ráfagas no van hacia donde empuja");
                Assert.AreEqual(ParticleSystemRenderMode.Stretch, go.GetComponent<ParticleSystemRenderer>().renderMode, z.name + ": deben ser rayas, no puntos");
                Assert.IsTrue(z.GetComponent<Collider>().bounds.Contains(go.transform.position), z.name + ": las ráfagas están fuera de la zona");
            }
        }
    }
}
