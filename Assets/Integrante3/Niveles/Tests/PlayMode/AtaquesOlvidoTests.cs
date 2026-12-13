using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Ataques de El Olvido (GDD §8.8): sus proyectiles ya no son esferas sino tinta (chorro, veneno, humo), rocas de tinta
    /// y páginas arrancadas, con su estela; al chocar dejan una mancha que se seca.
    /// </summary>
    public class AtaquesOlvidoTests
    {
        static System.Type T(string n) => System.Type.GetType("Unit404.Integrante3.Jefes." + n + ", Assembly-CSharp");

        [UnityTest]
        public IEnumerator Ataques_SonTintaRocasYPaginas_NoEsferas()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(136f, 3f, 0f);
            var jefe = (MonoBehaviour)GameObject.FindWithTag("Jefe").GetComponent(T("JefeOlvido"));
            var efectos = jefe.GetComponent(T("TintaAtaques"));
            Assert.IsNotNull(efectos, "El Olvido sin efectos de tinta");
            foreach (var campo in new[] { "materialTinta", "materialBrillo", "materialPagina", "materialRoca", "materialMancha", "materialLetras" })
                Assert.IsNotNull(T("TintaAtaques").GetField(campo).GetValue(efectos), "falta " + campo);

            var ataque = T("JefeOlvido").GetMethod("AtaqueDe", BindingFlags.Instance | BindingFlags.NonPublic);
            bool mancha = false;
            foreach (var guardian in new[] { "Tiamat", "Apofis", "Tezcatlipoca", "Supay" })
            {
                var viejos = new System.Collections.Generic.HashSet<Object>(Object.FindObjectsByType(T("ProyectilJefe"), FindObjectsSortMode.None));
                jefe.StartCoroutine((IEnumerator)ataque.Invoke(jefe, new object[] { guardian, 1f }));
                Component[] proyectiles = new Component[0];
                for (float t = 0f; t < 3f && proyectiles.Length == 0; t += Time.deltaTime)
                {
                    yield return null;
                    proyectiles = Object.FindObjectsByType(T("ProyectilJefe"), FindObjectsSortMode.None).Cast<Component>().Where(x => !viejos.Contains(x)).ToArray();   // solo los de este ataque
                }
                Assert.IsNotEmpty(proyectiles, guardian + " no lanzó nada");
                yield return null;
                foreach (var p in proyectiles.Where(p => p != null))
                {
                    var r = p.GetComponent<Renderer>();
                    if (guardian == "Supay")
                    {
                        Assert.AreEqual("M_Olvido_Roca", r.sharedMaterial.name, "la roca no es de tinta");
                        StringAssert.StartsWith("Roca_Tinta", p.GetComponent<MeshFilter>().sharedMesh.name, "la roca es una esfera");
                    }
                    else Assert.IsFalse(r.enabled, guardian + ": se ve la esfera");
                }
                Assert.GreaterOrEqual(Object.FindObjectsByType(T("EstelaTinta"), FindObjectsSortMode.None).Length, 1, guardian + " sin estela");
                for (float t = 0f; t < 4f; t += Time.deltaTime)
                {
                    mancha |= Object.FindObjectsByType(T("ManchaTinta"), FindObjectsSortMode.None).Length > 0;
                    yield return null;
                }
            }
            Assert.IsTrue(mancha, "la tinta no deja manchas al chocar");

            // forma real: páginas arrancadas que vuelan
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("TurnoFormaReal", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(jefe, null));
            Component pagina = null;
            for (float t = 0f; t < 8f && pagina == null; t += Time.deltaTime)
            {
                yield return null;
                pagina = Object.FindObjectsByType(T("PaginaVolando"), FindObjectsSortMode.None).Cast<Component>().FirstOrDefault();
            }
            Assert.IsNotNull(pagina, "la forma real no lanza páginas");
            Assert.IsTrue(pagina.GetComponent<MeshRenderer>().enabled);
            Assert.IsFalse(pagina.transform.parent.GetComponent<Renderer>().enabled, "la página va con su esfera");
        }
    }
}
