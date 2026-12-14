using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Camazotz vuela suave: su giro (rumbo), su alabeo y su cabeceo no cambian de sentido de un fotograma a otro
    /// (eso se ve como que vibra), ni con el robot en el centro de la arena ni pegado a una pared.
    /// </summary>
    public class VibracionCamazotzTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        static IEnumerator Medir(Vector3 robot, System.Action<float, float, float> resultado)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            Application.targetFrameRate = 60;
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;   // que no lo saquen de sitio
            jugador.transform.position = robot;
            var jefe = GameObject.FindWithTag("Jefe").transform;
            Assert.IsNotNull(jefe.GetComponent(Base));

            float tiempo = 0f;
            int[] vueltas = new int[3];
            float[] antes = new float[3];
            Quaternion previa = jefe.rotation;
            while (tiempo < 25f)
            {
                yield return null;
                tiempo += Time.deltaTime;
                Quaternion q = jefe.rotation;
                Quaternion d = q * Quaternion.Inverse(previa);   // giro de este fotograma, en ejes del mundo
                previa = q;
                d.ToAngleAxis(out float ang, out Vector3 eje);
                if (ang > 180f) ang -= 360f;
                Vector3 w = eje * ang;                            // grados por fotograma
                float[] ahora = { Vector3.Dot(w, Vector3.up), Vector3.Dot(w, jefe.forward), Vector3.Dot(w, jefe.right) };
                for (int i = 0; i < 3; i++)
                {
                    if (Mathf.Abs(ahora[i]) > 0.4f && Mathf.Abs(antes[i]) > 0.4f && Mathf.Sign(ahora[i]) != Mathf.Sign(antes[i])) vueltas[i]++;
                    antes[i] = ahora[i];
                }
            }
            resultado(vueltas[0] / tiempo, vueltas[1] / tiempo, vueltas[2] / tiempo);
        }

        static void Comprobar(string caso, float rumbo, float alabeo, float cabeceo)
        {
            Debug.Log($"[Vibracion] {caso}: rumbo {rumbo:F2}/s, alabeo {alabeo:F2}/s, cabeceo {cabeceo:F2}/s");
            Assert.Less(rumbo, 0.3f, caso + ": el rumbo vibra");
            Assert.Less(alabeo, 0.3f, caso + ": el alabeo vibra");
            Assert.Less(cabeceo, 0.3f, caso + ": el cabeceo vibra");
        }

        [UnityTest]
        public IEnumerator Vuelo_NoVibra_RobotEnElCentro()
        {
            float r = 0, a = 0, c = 0;
            yield return Medir(new Vector3(140f, 0.5f, 0f), (x, y, z) => { r = x; a = y; c = z; });
            Comprobar("centro", r, a, c);
        }

        [UnityTest]
        public IEnumerator Vuelo_NoVibra_RobotPegadoAUnaPared()
        {
            float r = 0, a = 0, c = 0;
            yield return Medir(new Vector3(123f, 0.5f, 3.5f), (x, y, z) => { r = x; a = y; c = z; });
            Comprobar("pared", r, a, c);
        }
    }
}
