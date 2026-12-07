using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Vuelo de Camazotz (MEJORAS_JEFES.md 1, fase 1): las picadas ya no caen en vertical desde encima del robot a 6 m fijos;
    /// empiezan a un lado elegido al azar, a alturas distintas, y bajan en diagonal. Entre ataques no se queda quieto.
    /// </summary>
    public class PicadasCamazotzTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        static string Clip(GameObject g)
        {
            var an = g.GetComponentInChildren<Animator>();
            var info = an != null ? an.GetCurrentAnimatorClipInfo(0) : null;
            return info != null && info.Length > 0 ? info[0].clip.name : "-";
        }

        [UnityTest]
        public IEnumerator Picadas_EnDiagonalDesdeLadosYAlturasDistintos()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            var tipo = jefe.GetType();
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;   // sin golpes ni reapariciones
            jugador.transform.position = new Vector3(138f, 1f, 0f);

            var inicios = new List<Vector3>();
            int vistas = 0;
            float quietoMax = 0f, quieto = 0f;
            float ventana = 0f;
            string cuando = "";
            Vector3 antes = jefeGo.transform.position;
            for (float t = 0f; t < 45f && inicios.Count < 4; t += Time.deltaTime)
            {
                int hechas = (int)tipo.GetProperty("PicadasHechas").GetValue(jefe);
                if (hechas > vistas) { vistas = hechas; inicios.Add((Vector3)tipo.GetProperty("InicioUltimaPicada").GetValue(jefe)); }
                // quieto = se mueve menos de 2 cm en cada ventana de 0,25 s (por fotograma no: en batchmode van a ~1000 fps)
                ventana += Time.deltaTime;
                if (ventana >= 0.25f)
                {
                    bool aturdido = (bool)Base.GetProperty("Vulnerable").GetValue(jefe);
                    quieto = !aturdido && (jefeGo.transform.position - antes).magnitude < 0.02f ? quieto + ventana : 0f;
                    antes = jefeGo.transform.position;
                    ventana = 0f;
                }
                if (quieto > quietoMax) { quietoMax = quieto; cuando = $"t={t:0.0} picadas={hechas} activo={Base.GetProperty("Activo").GetValue(jefe)} pos={jefeGo.transform.position} clip={Clip(jefeGo)}"; }
                yield return null;
            }
            Assert.GreaterOrEqual(inicios.Count, 4, "Camazotz no hizo picadas");
            Vector3 robot = jugador.transform.position;
            foreach (var p in inicios)
            {
                Vector3 d = p - robot; d.y = 0f;
                Assert.Greater(d.magnitude, 3.5f, "la picada empieza encima del robot (cae en vertical)");
            }
            float alturaMin = inicios.Min(p => p.y), alturaMax = inicios.Max(p => p.y);
            Assert.Greater(alturaMax - alturaMin, 0.4f, "todas las picadas salen a la misma altura");
            var lados = inicios.Select(p => Mathf.Atan2(p.z - robot.z, p.x - robot.x) * Mathf.Rad2Deg).ToArray();
            float abanico = 0f;
            for (int i = 0; i < lados.Length; i++)
                for (int j = i + 1; j < lados.Length; j++) abanico = Mathf.Max(abanico, Mathf.Abs(Mathf.DeltaAngle(lados[i], lados[j])));
            Assert.Greater(abanico, 45f, "las picadas salen siempre del mismo lado");
            Assert.Less(quietoMax, 0.6f, "entre ataques se queda quieto en el aire (" + cuando + ")");
        }
    }
}
