using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Fase 3 de El Olvido: tormenta de rayos (como la lluvia de rocas de Supay). Cada rayo se anuncia con un anillo en el
    /// suelo y no hace daño hasta que cae; el primero de cada tanda va a por el robot y, si se queda quieto, le quita vida.
    /// </summary>
    public class TormentaOlvidoTests
    {
        static System.Type T(string n) => System.Type.GetType("Unit404.Integrante3.Jefes." + n + ", Assembly-CSharp");
        const System.Reflection.BindingFlags Privado = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator Fase3_RayosConAviso_QuitanVidaAlQueNoSeAparta()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return new WaitForFixedUpdate();
            var jugador = GameObject.FindWithTag("Player");
            var rb = jugador.GetComponent<Rigidbody>();
            rb.isKinematic = true;
            Vector3 aqui = new Vector3(112f, 0.6f, 1f);   // fuera de la arena: el jefe no empieza su combate, solo la tormenta
            rb.position = aqui; jugador.transform.position = aqui;
            var tipoVida = System.Type.GetType("PlayerHealth, Assembly-CSharp");
            var vida = jugador.GetComponent(tipoVida);
            int Vidas() => (int)tipoVida.GetField("lives").GetValue(vida);
            yield return new WaitForSeconds(0.6f);         // pasa la invulnerabilidad del inicio
            int antes = Vidas();

            var jefe = (MonoBehaviour)GameObject.FindWithTag("Jefe").GetComponent(T("JefeOlvido"));
            float aviso = (float)T("JefeOlvido").GetField("avisoRayo").GetValue(jefe);
            int porTanda = (int)T("JefeOlvido").GetField("rayosPorTanda").GetValue(jefe), tandas = (int)T("JefeOlvido").GetField("tandasRayos").GetValue(jefe);
            Assert.GreaterOrEqual(aviso, 1f, "sin tiempo para esquivar");
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("Tormenta", Privado).Invoke(jefe, null));

            GameObject area = null;
            for (float t = 0f; t < 2f && area == null; t += Time.deltaTime) { area = GameObject.Find("Rayo_Tinta"); yield return null; }
            Assert.IsNotNull(area, "no cae ningún rayo");
            Vector3 d = area.transform.position - aqui; d.y = 0f;
            Assert.Less(d.magnitude, 0.5f, "el primer rayo no va a por el robot");
            Assert.IsFalse(area.GetComponent<Collider>().enabled, "el rayo golpea sin avisar");
            Assert.IsNotNull(GameObject.Find("AvisoEmpuje"), "no se marca en el suelo dónde caerá");
            Assert.AreEqual(antes, Vidas(), "quitó vida durante el aviso");

            bool cayo = false;
            for (float t = 0f; t < aviso + 0.5f && !cayo; t += Time.deltaTime) { cayo = GameObject.Find("Rayo_Cielo") != null; yield return null; }
            Assert.IsTrue(cayo, "tras el aviso no se ve caer el rayo");
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vidas(), antes, "el robot quieto bajo el rayo no pierde vida");

            yield return new WaitForSeconds((aviso + 1.2f) * tandas);
            Assert.AreEqual(porTanda * tandas, (int)T("JefeOlvido").GetProperty("RayosLanzados").GetValue(jefe), "no lanzó todas las tandas");
        }
    }
}
