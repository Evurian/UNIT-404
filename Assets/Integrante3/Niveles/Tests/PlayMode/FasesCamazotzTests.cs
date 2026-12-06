using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Fase 2 de Camazotz (MEJORAS_JEFES.md 1): ya no parpadea apagando el modelo; se funde (materiales transparentes con
    /// opacidad intermedia), le brillan los ojos y, al reaparecer el robot, vuelve a ser opaco y sin ojos.
    /// </summary>
    public class FasesCamazotzTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Fase2_SeFundeConLaOscuridadYLeBrillanLosOjos()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(140f, 1f, 0f);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;

            var ojos = jefeGo.GetComponentsInChildren<Renderer>(true).Single(r => r.name.Contains("Ojos"));
            var ojosOriginales = ojos.sharedMaterials;
            var cuerpo = jefeGo.GetComponentsInChildren<Renderer>(true).Where(r => r != ojos && !(r is ParticleSystemRenderer)).ToArray();
            // los ojos del modelo son pequeños y hundidos: un brillo delante de cada uno, en la cabeza
            var brillos = jefeGo.GetComponentsInChildren<ParticleSystem>(true).Where(p => p.name.StartsWith("Brillo_Ojo")).ToArray();
            Assert.AreEqual(2, brillos.Length, "sin brillo en los ojos");
            foreach (var b in brillos)
            {
                Assert.AreEqual("DEF-spine.006", b.transform.parent.name, "el brillo no va en la cabeza");
                Assert.Greater(Vector3.Dot(b.transform.position - b.transform.parent.position, jefeGo.transform.forward), 0.1f, "el brillo no está en la cara");
                Assert.Greater(b.particleCount, 0, "el brillo no se ve");
            }
            float calma = brillos[0].main.startSize.constant;
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.4f });
            Assert.AreEqual(2, (int)Base.GetProperty("Fase").GetValue(jefe));

            float minAlfa = 1f;
            bool siempreVisible = true;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                foreach (var r in cuerpo)
                {
                    siempreVisible &= r.enabled;
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.HasProperty("_BaseColor")) minAlfa = Mathf.Min(minAlfa, m.GetColor("_BaseColor").a);
                }
                yield return null;
            }
            Assert.IsTrue(siempreVisible, "ya no se apaga el modelo de golpe");
            Assert.Less(minAlfa, 0.5f, "se funde con la oscuridad");
            Assert.IsTrue(cuerpo.SelectMany(r => r.sharedMaterials).Where(m => m != null).All(m => m.renderQueue >= 3000), "materiales transparentes en la fase 2");
            Assert.IsTrue(ojos.enabled && ojos.sharedMaterials.All(m => m.renderQueue < 3000 && m.shader.name.Contains("Unlit")), "los ojos del modelo brillan en la oscuridad");
            Assert.That(ojos.bounds.center.y - jefeGo.transform.position.y, Is.GreaterThan(1.2f), "los ojos están en la cabeza, no en los pies");
            Assert.IsTrue(brillos.All(b => b.main.startSize.constant > calma * 1.5f && b.particleCount > 0), "en la oscuridad los ojos no brillan más: " + string.Join(" | ", brillos.Select(b => b.main.startSize.constant + " x" + b.particleCount + " " + b.isPlaying)) + " calma " + calma);

            System.Type.GetType("GameEvents, Assembly-CSharp").GetMethod("RaisePlayerRespawned").Invoke(null, null);   // reaparecer: vuelve a la fase 1 opaco
            yield return null;
            Assert.IsTrue(cuerpo.SelectMany(r => r.sharedMaterials).Where(m => m != null).All(m => m.renderQueue < 3000), "vuelve a ser opaco");
            CollectionAssert.AreEqual(ojosOriginales, ojos.sharedMaterials, "ojos normales fuera de la fase 2");
            Assert.AreEqual(calma, brillos[0].main.startSize.constant, 1e-4f, "brillo de calma fuera de la fase 2");
        }
    }
}
