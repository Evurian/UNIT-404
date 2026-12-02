using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// El Libro de El Olvido sigue el avance del nivel (lomo a lo largo de X, más largo en Z que en X) y es más grueso; en la
    /// fase 3 El Olvido vuelve al centro del Libro (se hunde y surge allí) aunque la fase 2 lo haya dejado en otro sitio.
    /// </summary>
    public class FasesOlvidoTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Fase3_VuelveAlCentroDelLibroConSuFormaReal()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var libro = GameObject.Find("Libro_Olvido").GetComponent<Renderer>().bounds;
            Assert.Greater(libro.size.z, libro.size.x, "el lomo del Libro va a lo largo del avance del nivel");
            Assert.That(libro.size.y, Is.InRange(1.2f, 1.8f), "el Libro es más grueso");

            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(138f, 1f, 0f);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;

            Vector3 inicio = jefeGo.transform.position;
            float vidaMax = (float)Base.GetField("vidaMaxima").GetValue(jefe);
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vidaMax * 0.4f });
            yield return new WaitForSeconds(1f);
            jefeGo.transform.position = inicio + new Vector3(2f, 0f, 2.5f);   // la fase 2 lo dejó lejos del centro
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vidaMax * 0.32f });
            Assert.AreEqual(3, (int)Base.GetProperty("Fase").GetValue(jefe));

            var formaReal = (GameObject)jefe.GetType().GetField("formaReal").GetValue(jefe);
            bool volvio = false;
            for (float t = 0f; t < 12f && !volvio; t += Time.deltaTime)
            {
                Vector3 d = jefeGo.transform.position - inicio; d.y = 0f;
                volvio = d.magnitude < 0.3f && formaReal.activeSelf;
                yield return null;
            }
            Assert.IsTrue(volvio, "en la fase 3 El Olvido vuelve al centro del Libro con su forma real");
            // y ahí se queda: ya no camina hacia el robot
            yield return new WaitForSeconds(4f);
            Vector3 fin = jefeGo.transform.position - inicio; fin.y = 0f;
            Assert.Less(fin.magnitude, 0.3f, "la forma real no se mueve del centro del Libro");
        }
    }
}
