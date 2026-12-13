using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Salirse del camino al terreno de los costados: el robot cae un poco, queda de pie en ese terreno (no atraviesa hasta
    /// la zona de caída, que reaparece sin quitar vida) y pierde vida al entrar y cada poco mientras siga ahí. En el Archivo
    /// ese suelo chisporrotea con rayos de tinta.
    /// </summary>
    public class SueloPeligrosoTests
    {
        static IEnumerator Cargar(string nivel)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/" + nivel + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator FueraDelCamino_SePisaYQuitaVida([Values("Nivel5_Mayas", "Nivel8_Archivo")] string nivel)
        {
            yield return Cargar(nivel);
            var jugador = GameObject.FindWithTag("Player");
            var tipoVida = System.Type.GetType("PlayerHealth, Assembly-CSharp");
            var vida = jugador.GetComponent(tipoVida);
            int Vidas() => (int)tipoVida.GetField("lives").GetValue(vida);
            int antes = Vidas();
            yield return new WaitForFixedUpdate();
            var rb = jugador.GetComponent<Rigidbody>();
            Vector3 fuera = new Vector3(50f, 1.5f, 9.5f);   // a un lado del camino (|z| <= 4)
            rb.position = fuera; jugador.transform.position = fuera;
            rb.linearVelocity = Vector3.zero;

            yield return new WaitForSeconds(1.2f);
            Assert.Less(Vidas(), antes, nivel + ": pisar el terreno de los costados no quita vida");
            yield return new WaitForSeconds(1.6f);
            Assert.Greater(jugador.transform.position.y, -1.6f, nivel + ": el robot atraviesa el terreno");
            Assert.Less(Vidas(), antes - 1, nivel + ": quedarse ahí debería seguir quitando vida");
        }

        [UnityTest]
        public IEnumerator Archivo_ElSueloPeligrosoChisporrotea()
        {
            yield return Cargar("Nivel8_Archivo");
            var tipo = System.Type.GetType("Unit404.Integrante3.RayosSuelo, Assembly-CSharp");
            var rayos = (Component)Object.FindFirstObjectByType(tipo);
            Assert.IsNotNull(rayos);
            int visto = 0;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                visto = Mathf.Max(visto, (int)tipo.GetProperty("Activos").GetValue(rayos));
                yield return null;
            }
            Assert.Greater(visto, 0, "no salta ningún rayo cerca del robot");
        }
    }
}
