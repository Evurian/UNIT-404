using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Espejos de Tezcatlipoca (MEJORAS_JEFES.md 2): en la fase 3 coloca de 3 a 5 espejos en sitios al azar de la arena,
    /// separados entre sí y mirando cada uno a un lado; si el robot los rompe todos, coloca otra tanda distinta.
    /// </summary>
    public class EspejosTezcatlipocaTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Espejo = System.Type.GetType("Unit404.Integrante3.Jefes.EspejoRebote, Assembly-CSharp");

        static Transform[] Espejos() =>
            Object.FindObjectsByType(Espejo, FindObjectsSortMode.None).Select(e => ((Component)e).transform).ToArray();

        [UnityTest]
        public IEnumerator Fase3_EspejosAlAzarYOtraTandaAlRomperlos()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel6_Aztecas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;   // los rayos no lo tocan
            jugador.transform.position = new Vector3(126f, jefeGo.transform.position.y + 1f, 0f);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.72f });
            Assert.AreEqual(3, (int)Base.GetProperty("Fase").GetValue(jefe));

            Transform[] primera = null;
            for (float t = 0f; t < 20f && primera == null; t += Time.deltaTime)
            {
                var e = Espejos();
                if (e.Length > 0) { yield return new WaitForSeconds(0.2f); primera = Espejos(); }
                yield return null;
            }
            Assert.IsNotNull(primera, "no colocó espejos en la fase 3");
            Assert.That(primera.Length, Is.InRange(3, 5));
            float medioZ = (float)Base.GetField("arenaMedioZ").GetValue(jefe);
            float inicioX = (float)Base.GetField("arenaInicioX").GetValue(jefe), finX = (float)Base.GetField("arenaFinX").GetValue(jefe);
            for (int i = 0; i < primera.Length; i++)
            {
                var p = primera[i].position;
                Assert.IsTrue(p.x > inicioX && p.x < finX && Mathf.Abs(p.z) < medioZ, primera[i].name + " fuera de la arena");
                for (int j = i + 1; j < primera.Length; j++)
                {
                    Vector3 d = primera[j].position - p; d.y = 0f;
                    Assert.GreaterOrEqual(d.magnitude, 3.9f, "dos espejos casi encima uno del otro");
                }
            }
            var giros = primera.Select(e => Mathf.Round(e.eulerAngles.y)).Distinct().Count();
            Assert.Greater(giros, 1, "todos los espejos miran al mismo lado");
            var antes = primera.Select(e => e.position).ToArray();

            // el robot los rompe todos: otra tanda, en otros sitios
            foreach (var e in primera) Object.Destroy(e.gameObject);
            Transform[] segunda = null;
            for (float t = 0f; t < 20f && segunda == null; t += Time.deltaTime)
            {
                yield return null;
                if (Espejos().Length > 0) { yield return new WaitForSeconds(0.2f); segunda = Espejos(); }
            }
            Assert.IsNotNull(segunda, "rotos todos los espejos, no colocó más");
            bool distinta = segunda.Length != antes.Length ||
                            segunda.Any(e => antes.All(p => Vector3.Distance(p, e.position) > 1f));
            Assert.IsTrue(distinta, "la segunda tanda sale en los mismos sitios");
        }
    }
}
