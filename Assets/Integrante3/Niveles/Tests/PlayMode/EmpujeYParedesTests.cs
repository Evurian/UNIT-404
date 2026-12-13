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
    /// Empujes de los jefes que se ven (aviso con el alcance, onda y flecha hacia donde sale el robot) y muros de la caverna
    /// de Camazotz que se aclaran al tapar al robot en lugar de acercar la cámara.
    /// </summary>
    public class EmpujeYParedesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        const BindingFlags Todo = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static IEnumerator Cargar(string nivel)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                Carpeta + nivel + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator Empuje_AvisaConSuAlcance_YSeVeLaOndaYLaFlecha([ValueSource(nameof(Niveles))] string nivel)
        {
            yield return Cargar(nivel);
            var jefe = GameObject.FindWithTag("Jefe").GetComponent(Base);
            Assert.IsNotNull(Base.GetField("materialOnda").GetValue(jefe), nivel + ": el jefe no tiene material para la onda");
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;   // quieto donde se pone (la fuerza no hace falta para ver la flecha)
            Vector3 centro = jefe.transform.position;
            jugador.transform.position = centro + new Vector3(-3f, 0.5f, 0f);

            Base.GetMethod("AvisoEmpuje", Todo).Invoke(jefe, new object[] { centro, 9f, 0.5f });
            yield return null;
            var aviso = GameObject.Find("AvisoEmpuje");
            Assert.IsNotNull(aviso, nivel + ": sin aviso del empuje");
            var borde = aviso.GetComponentsInChildren<LineRenderer>().First(l => l.name == "Borde");
            Vector3 p0 = borde.GetPosition(0);
            Assert.AreEqual(9f, Vector2.Distance(new Vector2(p0.x, p0.z), new Vector2(aviso.transform.position.x, aviso.transform.position.z)), 0.05f,
                nivel + ": el anillo no marca el alcance");
            Assert.LessOrEqual(aviso.transform.position.y, centro.y + 0.2f, nivel + ": el anillo no está en el suelo");

            Base.GetMethod("Empujar", Todo).Invoke(jefe, new object[] { centro, 9f, 12f, null });
            yield return null;
            Assert.IsNotNull(GameObject.Find("OndaEmpuje"), nivel + ": no se ve la onda del empuje");
            var flecha = GameObject.Find("FlechaEmpuje");
            Assert.IsNotNull(flecha, nivel + ": no se ve hacia dónde sale el robot");
            Assert.IsTrue(flecha.transform.IsChildOf(jugador.transform), nivel + ": la flecha no va con el robot");
            yield return new WaitForSeconds(0.8f);
            Assert.IsNull(GameObject.Find("AvisoEmpuje"), nivel + ": el aviso no desaparece");
            Assert.IsNull(GameObject.Find("OndaEmpuje"), nivel + ": la onda no desaparece");
        }

        [UnityTest]
        public IEnumerator Caverna_MuroQueTapaAlRobotSeAclara_YNoFrenaLaCamara()
        {
            yield return Cargar("Nivel5_Mayas");
            var tipo = System.Type.GetType("Unit404.Integrante3.TransparenciaCamara, Assembly-CSharp");
            var tc = Object.FindFirstObjectByType(tipo) as Component;
            Assert.IsNotNull(tc, "la caverna no tiene TransparenciaCamara");

            // los muros y los límites invisibles frenan al robot pero no a la cámara (capa Ignore Raycast)
            var muro = GameObject.Find("Muro_Caverna_N");
            Assert.AreEqual(2, muro.layer, "la cámara chocaría con el muro");
            Assert.IsFalse(muro.GetComponent<Collider>().isTrigger, "el muro ya no frena al robot");
            foreach (var l in GameObject.Find("Limites").GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith("Limites_")))
                Assert.AreEqual(2, l.gameObject.layer, l.name + ": la cámara chocaría con un límite invisible");

            // robot pegado al muro norte, cámara al otro lado del muro: lo que lo tapa se aclara
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            jugador.transform.position = new Vector3(140f, 2f, 13.5f);
            var cam = Camera.main;
            foreach (var m in cam.GetComponents<MonoBehaviour>()) if (m.GetType().Name != "UniversalAdditionalCameraData") m.enabled = false;
            cam.transform.position = new Vector3(140f, 5f, 21f);
            cam.transform.LookAt(jugador.transform);
            yield return new WaitForSeconds(0.6f);

            var piezas = (System.Array)tipo.GetField("piezas").GetValue(tc);
            var alfa = tipo.GetMethod("Alfa");
            Renderer tapa = null;
            var rayo = new Ray(cam.transform.position, (jugador.transform.position + Vector3.up - cam.transform.position).normalized);
            foreach (var p in piezas)
            {
                var r = (Renderer)p.GetType().GetField("render").GetValue(p);
                if (r != null && r.bounds.IntersectRay(rayo)) { tapa = r; break; }
            }
            Assert.IsNotNull(tapa, "ningún muro de la caverna entre la cámara y el robot");
            int i = (int)tipo.GetMethod("IndiceDe").Invoke(tc, new object[] { tapa });
            Assert.Less((float)alfa.Invoke(tc, new object[] { i }), 0.5f, tapa.name + " tapa al robot y sigue opaco");
            Assert.AreEqual(UnityEngine.Rendering.RenderQueue.Transparent, (UnityEngine.Rendering.RenderQueue)tapa.sharedMaterial.renderQueue, tapa.name + " no usa su gemelo transparente");

            // la cámara vuelve dentro: el muro vuelve a ser opaco
            cam.transform.position = new Vector3(132f, 5f, 0f);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater((float)alfa.Invoke(tc, new object[] { i }), 0.99f, tapa.name + " no vuelve a ser opaco");
            Assert.Less(tapa.sharedMaterial.renderQueue, (int)UnityEngine.Rendering.RenderQueue.Transparent, tapa.name + " sigue con el material transparente");
        }
    }
}
