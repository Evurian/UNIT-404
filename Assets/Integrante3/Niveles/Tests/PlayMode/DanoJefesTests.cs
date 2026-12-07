using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Los golpes cuerpo a cuerpo de los jefes quitan vida: como el jefe se para al tocar al robot (no lo atraviesa), sus
    /// colliders no llegan a chocar y antes las picadas y embestidas solo empujaban. Ahora el golpe pasa por el contrato del
    /// Integrante 1 (PlayerCollisions + PlayerHealth).
    /// </summary>
    public class DanoJefesTests
    {
        [UnityTest]
        public IEnumerator PicadaDeCamazotz_QuitaUnaVidaAlRobot()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var salud = jugador.GetComponent(System.Type.GetType("PlayerHealth, Assembly-CSharp"));
            var vidas = salud.GetType().GetField("lives");
            int antes = (int)vidas.GetValue(salud);

            jugador.GetComponent<Rigidbody>().isKinematic = true;   // quieto en el suelo de la arena, con sus colliders
            jugador.transform.position = new Vector3(134f, 1f, 0f);

            for (float t = 0f; t < 25f && (int)vidas.GetValue(salud) == antes; t += Time.deltaTime) yield return null;
            Assert.Less((int)vidas.GetValue(salud), antes, "la picada de Camazotz no le quitó ninguna vida al robot");
        }
    }
}
