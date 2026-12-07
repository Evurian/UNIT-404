using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Jaguar de Tezcatlipoca (MEJORAS_JEFES.md 2 y 0.3): antes de cada embestida rodea al robot (acecho) y embiste hacia
    /// donde el robot va a estar, no hacia donde estaba.
    /// </summary>
    public class AcechoJaguarTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Jaguar_RodeaAlRobotYEmbisteHaciaDondeVa()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel6_Aztecas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            var tipo = jefe.GetType();
            var modeloJaguar = (GameObject)tipo.GetField("modeloJaguar").GetValue(jefe);
            // el robot se pasea de lado a lado sin chocar con nada (sin su control, sin gravedad, sin colliders)
            foreach (var mb in jugador.GetComponents<MonoBehaviour>()) mb.enabled = false;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            var rb = jugador.GetComponent<Rigidbody>();
            rb.isKinematic = false; rb.useGravity = false; rb.linearDamping = 0f;
            rb.position = jugador.transform.position = new Vector3(132f, jefeGo.transform.position.y + 1f, -4f);   // con física: también el Rigidbody
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) { rb.linearVelocity = Vector3.zero; yield return null; }
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.4f });

            float sentido = 1f, recorridoMax = 0f, recorrido = 0f, adelantoMax = 0f, cercaMin = float.MaxValue, lejosMax = 0f;
            Vector3 antes = jefeGo.transform.position;
            float acecho = 0f;
            string donde = "";
            int vistas = 0;
            for (float t = 0f; t < 30f && vistas < 3; t += Time.deltaTime)
            {
                if (jugador.transform.position.z > 4f) sentido = -1f;
                if (jugador.transform.position.z < -4f) sentido = 1f;
                rb.linearVelocity = new Vector3(0f, 0f, 3f * sentido);
                Vector3 robot = jugador.transform.position;
                if (modeloJaguar.activeSelf)
                {
                    if ((bool)tipo.GetProperty("Acechando").GetValue(jefe))
                    {
                        Vector3 paso = jefeGo.transform.position - antes; paso.y = 0f;
                        recorrido += paso.magnitude;                         // lo que corre mientras acecha
                        acecho += Time.deltaTime;
                        Vector3 d = jefeGo.transform.position - robot; d.y = 0f;
                        if (acecho > 0.6f)                                   // ya en su círculo
                        {
                            cercaMin = Mathf.Min(cercaMin, d.magnitude);
                            if (d.magnitude > lejosMax) donde = $"jaguar {jefeGo.transform.position} robot {robot} acecho {acecho:0.00}s";
                            lejosMax = Mathf.Max(lejosMax, d.magnitude);
                        }
                    }
                    else acecho = 0f;
                    antes = jefeGo.transform.position;
                    int hechas = (int)tipo.GetProperty("EmbestidasHechas").GetValue(jefe);
                    if (hechas > vistas)
                    {
                        vistas = hechas;
                        recorridoMax = Mathf.Max(recorridoMax, recorrido);
                        Vector3 objetivo = (Vector3)tipo.GetProperty("UltimoObjetivo").GetValue(jefe);
                        Vector3 adelanto = objetivo - robot; adelanto.y = 0f;
                        adelantoMax = Mathf.Max(adelantoMax, adelanto.magnitude);
                        recorrido = 0f;
                    }
                }
                yield return null;
            }
            Assert.GreaterOrEqual(vistas, 2, $"el jaguar no embistió (fase {Base.GetProperty("Fase").GetValue(jefe)}, activo {Base.GetProperty("Activo").GetValue(jefe)}, jaguar {modeloJaguar.activeSelf}, robot {jugador.transform.position}, jefe {jefeGo.transform.position})");
            Assert.Greater(recorridoMax, 3f, "el jaguar no rodea al robot antes de embestir");
            Assert.That(cercaMin, Is.GreaterThan(3.5f), "acechando se le echa encima");
            Assert.That(lejosMax, Is.LessThan(9f), "acechando se aleja demasiado: " + donde);
            Assert.Greater(adelantoMax, 0.5f, "embiste hacia donde estaba el robot, no hacia donde va");
        }
    }
}
