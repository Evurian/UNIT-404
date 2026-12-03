using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// En los niveles reales, cada guardia o arquero (EnemigoHumano) patrulla TODO el tramo que puede pisar:
// de muro a muro (o hasta el borde), no unos metros alrededor de su puesto. Escribe en el log el tramo de
// cada uno y que lo detiene a cada lado, para revisarlo.
// Ejecutar: Window > General > Test Runner > EditMode > EnemigoPatrullaNivelTests.
public class EnemigoPatrullaNivelTests
{
    [UnityTest]
    public IEnumerator Nivel1_EnemigosPatrullanDeMuroAMuro() => Revisar("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", 5);

    [UnityTest]
    public IEnumerator Nivel2_EnemigosPatrullanDeMuroAMuro() => Revisar("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", 5);

    [UnityTest]
    public IEnumerator Nivel4_EnemigosPatrullanDeMuroAMuro() => Revisar("Assets/Integrante4/Scenes/Nivel4_China.unity", 5);

    static IEnumerator Revisar(string escena, int cuantos)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        try
        {
            EditorSceneManager.LoadSceneInPlayMode(escena, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var enemigos = Object.FindObjectsByType<EnemigoHumano>(FindObjectsSortMode.None).OrderBy(e => e.name).ToArray();
            Assert.AreEqual(cuantos, enemigos.Length, "enemigos en " + escena);
            foreach (EnemigoHumano e in enemigos)
            {
                e.CalcularLimites();
                float x = e.transform.position.x;
                Debug.Log(string.Format("[Patrulla] {0} {1}: x {2:0.0} -> tramo {3:0.0} .. {4:0.0} ({5:0.0} m) | izq: {6} | der: {7}",
                    SceneManager.GetActiveScene().name, e.name, x, e.LimiteIzq, e.LimiteDer, e.LimiteDer - e.LimiteIzq,
                    QueHay(e, -1), QueHay(e, 1)));
                Assert.IsTrue(e.deMuroAMuro, e.name);
                Assert.LessOrEqual(e.LimiteIzq, x + 0.01f, e.name);
                Assert.GreaterOrEqual(e.LimiteDer, x - 0.01f, e.name);
                Assert.Less(e.LimiteDer - e.LimiteIzq, e.alcanceMuro * 2f - 0.5f, e.name + ": encuentra muro o borde a algun lado");
                Assert.Less(e.LimiteDer, CrearObservadores.InicioArena, e.name + ": no entra en la arena del jefe");
                Assert.Greater(e.LimiteIzq, 3f, e.name + ": no llega al punto de inicio del jugador");
            }
        }
        finally { }
        yield return new ExitPlayMode();
    }

    // Que lo detiene: el collider a la altura de las rodillas justo despues del limite, o "borde".
    static string QueHay(EnemigoHumano e, int s)
    {
        float lim = s < 0 ? e.LimiteIzq : e.LimiteDer;
        Collider cuerpo = e.GetComponent<Collider>();
        float pies = cuerpo.bounds.min.y;
        var desde = new Vector3(lim, pies + 0.6f, e.transform.position.z);
        foreach (RaycastHit h in Physics.RaycastAll(desde, new Vector3(s, 0f, 0f), 1.2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!h.collider.transform.IsChildOf(e.transform) && !h.collider.CompareTag(Tags.Player))
                return "muro " + h.collider.name + " (x " + h.point.x.ToString("0.0") + ")";
        return "borde";
    }
}
