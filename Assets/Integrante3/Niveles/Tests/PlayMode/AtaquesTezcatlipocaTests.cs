using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Tezcatlipoca (GDD §8.6: "dispara rayos de humo desde su espejo y ataca con garras de jaguar"): ojos encendidos en sus
    /// dos formas; el rayo sale de su espejo de la espinilla y es un rayo de humo (sin la esfera); el zarpazo golpea al robot
    /// que tiene delante.
    /// </summary>
    public class AtaquesTezcatlipocaTests
    {
        static readonly System.Type Proyectil = System.Type.GetType("Unit404.Integrante3.Jefes.ProyectilJefe, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Ojos_RayoDesdeElEspejo_YZarpazo()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel6_Aztecas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent("JefeTezcatlipoca");
            var tipo = jefe.GetType();

            // ojos: Unlit con color HDR en el guerrero y en el jaguar
            foreach (var r in jefeGo.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("Ojos")))
            {
                var m = r.sharedMaterial;
                Assert.IsTrue(m.shader.name.Contains("Unlit"), r.name + " sin material de ojos encendidos");
                Assert.Greater(m.GetColor("_BaseColor").maxColorComponent, 1.2f, r.name + " no brilla");
            }
            Assert.AreEqual(2, jefeGo.GetComponentsInChildren<Renderer>(true).Count(r => r.name.Contains("Ojos")), "faltan los ojos de una forma");

            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(142f, jefeGo.transform.position.y + 1f, -1f);

            // rayo: sin esfera, con núcleo en estela, y sale bajo (del espejo de la espinilla, no del pecho a 1,6 m)
            Component rayo = null;
            for (float t = 0f; t < 10f && rayo == null; t += Time.deltaTime)
            {
                rayo = Object.FindFirstObjectByType(Proyectil) as Component;
                yield return null;
            }
            Assert.IsNotNull(rayo, "no disparó rayos");
            Assert.IsFalse(rayo.GetComponent<Renderer>().enabled, "el rayo sigue siendo una esfera");
            Assert.IsNotNull(rayo.GetComponentInChildren<TrailRenderer>(), "el rayo sin núcleo");
            Vector3 desde = (Vector3)tipo.GetProperty("UltimoRayoDesde").GetValue(jefe);
            // a escala 1 la espinilla queda bajo 1,3 m (el pecho a 1,6 m): el jefe va agrandado, la medida crece con él
            Assert.Less(desde.y - jefeGo.transform.position.y, 1.3f * jefeGo.transform.lossyScale.y, "el rayo no sale del espejo de la espinilla");

            // zarpazo: al acabar la acometida, el robot que tiene delante recibe el golpe (trigger tag Jefe)
            int antes = (int)tipo.GetProperty("ZarpazosHechos").GetValue(jefe);
            bool golpe = false, zarpazo = false;
            for (float t = 0f; t < 15f && !zarpazo; t += Time.deltaTime)
            {
                // si se queda lejos, el robot vuelve delante de él, a su alcance (y quieto mientras acomete)
                var f = jefeGo.transform.forward; f.y = 0f;
                Vector3 d = jugador.transform.position - jefeGo.transform.position; d.y = 0f;
                if (d.magnitude > 4.5f) jugador.transform.position = jefeGo.transform.position + f.normalized * 3.5f + Vector3.up;
                if ((int)tipo.GetProperty("ZarpazosHechos").GetValue(jefe) > antes)
                {
                    zarpazo = true;
                    golpe = jefeGo.GetComponentsInChildren<Transform>().Any(x => x.name == "Golpe_Jefe");
                    Assert.IsNotEmpty(Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(l => l.name == "Marca_Garra"), "sin marcas de garra");
                }
                yield return null;
            }
            Assert.IsTrue(zarpazo, "no lanzó el zarpazo");
            Assert.IsTrue(golpe, "el zarpazo no golpea al robot que tiene delante");
        }
    }
}
