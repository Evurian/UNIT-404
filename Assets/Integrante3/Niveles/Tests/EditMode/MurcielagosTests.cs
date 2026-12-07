using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Fase 3 de Camazotz: grietas en las paredes de la caverna mirando a la arena y un murciélago de verdad (modelo de
    /// Blender con su aleteo en bucle, tag Enemigo con trigger, ojos encendidos) en lugar de las esferas.
    /// </summary>
    public class MurcielagosTests
    {
        [Test]
        public void Camazotz_TieneGrietasEnLasParedesYUnMurcielagoQueAletea()
        {
            EditorSceneManager.OpenScene("Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity");
            var jefe = GameObject.FindWithTag("Jefe").GetComponent("JefeCamazotz");
            Assert.IsNotNull(jefe);
            var grietas = (Transform[])jefe.GetType().GetField("grietas").GetValue(jefe);
            float medioZ = (float)jefe.GetType().GetField("arenaMedioZ").GetValue(jefe);
            Assert.GreaterOrEqual(grietas.Length, 4);
            Assert.IsTrue(grietas.Any(g => g.position.z < 0f) && grietas.Any(g => g.position.z > 0f), "grietas en las dos paredes");
            foreach (var g in grietas)
            {
                Assert.That(Mathf.Abs(g.position.z), Is.InRange(medioZ - 0.2f, medioZ + 0.1f), g.name + " no está en la pared");
                Assert.Less(g.forward.z * g.position.z, 0f, g.name + " no mira hacia la arena");
                Assert.IsTrue(g.GetComponentsInChildren<Renderer>().Any(r => r.name.Contains("Brillo")), g.name + " sin brillo de aviso");
                Assert.IsEmpty(g.GetComponentsInChildren<Collider>(), g.name + " no debe estorbar");
            }

            var prefab = (GameObject)jefe.GetType().GetField("prefabMurcielago").GetValue(jefe);
            Assert.IsNotNull(prefab, "falta el prefab del murciélago");
            Assert.AreEqual("Enemigo", prefab.tag);
            Assert.IsNotNull(prefab.GetComponent("MurcielagoCamazotz"));
            Assert.IsTrue(prefab.GetComponent<Collider>().isTrigger);
            var anim = prefab.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim.runtimeAnimatorController, "sin controlador de animación");
            var clips = anim.runtimeAnimatorController.animationClips;
            Assert.IsTrue(clips.Length > 0 && clips.All(c => c.isLooping), "el aleteo tiene que ir en bucle");
            var rs = prefab.GetComponentsInChildren<Renderer>();
            Assert.IsTrue(rs.Any(r => r is SkinnedMeshRenderer), "el murciélago tiene que ir con su rig");
            Assert.IsTrue(rs.SelectMany(r => r.sharedMaterials).Any(m => m != null && m.name == "M_Camazotz_Ojos"), "ojos encendidos");
            var piel = rs.OfType<SkinnedMeshRenderer>().First();   // en la pose de reposo, con las alas extendidas
            Assert.That(piel.sharedMesh.bounds.size.x * piel.transform.lossyScale.x, Is.InRange(0.7f, 1.6f), "envergadura de ~1 m");
        }
    }
}
