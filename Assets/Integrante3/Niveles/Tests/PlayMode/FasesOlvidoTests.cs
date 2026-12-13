using System.Collections;
using System.Reflection;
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
            var masa = (GameObject)jefe.GetType().GetField("masa").GetValue(jefe);
            bool volvio = false, masaEnElCentro = false;
            for (float t = 0f; t < 12f && !volvio; t += Time.deltaTime)
            {
                Vector3 d = jefeGo.transform.position - inicio; d.y = 0f;
                volvio = d.magnitude < 0.3f && formaReal.activeSelf;
                masaEnElCentro |= d.magnitude < 0.3f && masa.activeSelf;
                yield return null;
            }
            Assert.IsTrue(volvio, "en la fase 3 El Olvido vuelve al centro del Libro con su forma real");
            for (float t = 0f; t < 2f; t += Time.deltaTime) { masaEnElCentro |= masa.activeSelf; yield return null; }
            Assert.IsFalse(masaEnElCentro, "surge en el centro como masa en vez de directamente con su forma real");
            float pie = float.MaxValue;   // su punto más bajo, con la pose de la animación
            foreach (var smr in formaReal.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                smr.BakeMesh(m, true);
                foreach (var v in m.vertices) pie = Mathf.Min(pie, smr.transform.TransformPoint(v).y);
            }
            Assert.Less(pie - jefeGo.transform.position.y, 0.5f * jefeGo.transform.lossyScale.y, "la forma real no flota sobre el Libro");
            var cuerpo = jefeGo.GetComponent<CapsuleCollider>();
            Assert.GreaterOrEqual(cuerpo.height, 6f, "la forma real (fase 3) debe ser grande y su collider crecer con ella");
            // y ahí se queda: ya no camina hacia el robot
            yield return new WaitForSeconds(4f);
            Vector3 fin = jefeGo.transform.position - inicio; fin.y = 0f;
            Assert.Less(fin.magnitude, 0.3f, "la forma real no se mueve del centro del Libro");
        }

        [UnityTest]
        public IEnumerator Fase2_LaPicadaDeCamazotzLlegaAlRobotFueraDelLibro()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            var libro = (Bounds)jefe.GetType().GetField("zonaLibro").GetValue(jefe);
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(libro.min.x - 6f, 1f, 2f);   // en el suelo de la arena, lejos del Libro
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.4f });
            // la próxima forma de la fase 2 es Camazotz (Chiyou, Camazotz, Tezcatlipoca, Supay)
            jefe.GetType().GetField("indice", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(jefe, 1);

            // se para al tocar al robot: a su radio (crece con la escala del jefe) más 0,6 m
            float llega = (float)Base.GetField("radio").GetValue(jefe) * jefeGo.transform.lossyScale.y + 0.7f;
            float masCerca = float.MaxValue;
            for (float t = 0f; t < 20f && masCerca > llega; t += Time.deltaTime)
            {
                Vector3 d = jugador.transform.position - jefeGo.transform.position; d.y = 0f;
                masCerca = Mathf.Min(masCerca, d.magnitude);
                yield return null;
            }
            Assert.LessOrEqual(masCerca, llega, "la picada de Camazotz se quedó en el Libro y no llegó al robot");
            for (float t = 0f; t < 6f; t += Time.deltaTime) yield return null;
            Vector3 p = jefeGo.transform.position;
            Assert.IsTrue(p.x >= libro.min.x - 0.3f && p.x <= libro.max.x + 0.3f, "después de la picada vuelve al Libro");
        }
    }
}
