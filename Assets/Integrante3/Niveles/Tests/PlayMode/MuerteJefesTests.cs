using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Al derrotarlos, los jefes se quedan en su pose de muerte: Camazotz cae del aire al suelo y se tumba (CMZ_Muerte),
    /// Tezcatlipoca cae de rodillas (TZC_Muerte) o, si muere como jaguar, de costado (JAG_Muerte).
    /// </summary>
    public class MuerteJefesTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        static IEnumerator Pelear(string escena, System.Action<Component, GameObject> listo)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/" + escena + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            var jefe = GameObject.FindWithTag("Jefe").GetComponent(Base);
            jugador.transform.position = new Vector3((float)Base.GetField("arenaInicioX").GetValue(jefe) + 6f, jefe.transform.position.y + 0.5f, 0f);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;
            Assert.IsTrue((bool)Base.GetProperty("Activo").GetValue(jefe), "el combate no arrancó");
            listo(jefe, jugador);
        }

        static void Matar(Component jefe)
        {
            float vida = (float)Base.GetField("vidaMaxima").GetValue(jefe);
            for (int i = 0; i < 3 && !(bool)Base.GetProperty("Derrotado").GetValue(jefe); i++)
                Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vida });
            Assert.IsTrue((bool)Base.GetProperty("Derrotado").GetValue(jefe));
        }

        static Animator AnimadorActivo(Component jefe)
        {
            foreach (var a in jefe.GetComponentsInChildren<Animator>())
                if (a.isActiveAndEnabled && a.runtimeAnimatorController != null) return a;
            return null;
        }

        static IEnumerator EsperarEstado(Component jefe, string estado, float segundos)
        {
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                var a = AnimadorActivo(jefe);
                if (a != null && a.GetCurrentAnimatorStateInfo(0).IsName(estado)) yield break;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Camazotz_CaeDelAireYSeTumba()
        {
            Component jefe = null;
            yield return Pelear("Nivel5_Mayas", (j, _) => jefe = j);
            float suelo = 0f;
            for (float t = 0f; t < 6f; t += Time.deltaTime) yield return null;   // ya en el aire
            Assert.Greater(jefe.transform.position.y, 1.5f, "Camazotz debería estar volando");
            var r = Physics.Raycast(jefe.transform.position + Vector3.up, Vector3.down, out var hit, 60f, LayerMask.GetMask("Entorno"), QueryTriggerInteraction.Ignore);
            if (r) suelo = hit.point.y;
            Matar(jefe);
            yield return EsperarEstado(jefe, "CMZ_Muerte", 2f);
            Assert.IsTrue(AnimadorActivo(jefe).GetCurrentAnimatorStateInfo(0).IsName("CMZ_Muerte"), "no reproduce CMZ_Muerte");
            for (float t = 0f; t < 3f; t += Time.deltaTime) yield return null;
            Assert.Less(Mathf.Abs(jefe.transform.position.y - suelo), 0.1f, "Camazotz se quedó en el aire al morir");
            Assert.Less(Vector3.Angle(jefe.transform.up, Vector3.up), 5f, "cayó torcido");
            Assert.IsTrue(AnimadorActivo(jefe).GetCurrentAnimatorStateInfo(0).IsName("CMZ_Muerte"), "no se queda en la pose de muerte");
        }

        [UnityTest]
        public IEnumerator Tezcatlipoca_CaeDeRodillas()
        {
            Component jefe = null;
            yield return Pelear("Nivel6_Aztecas", (j, _) => jefe = j);
            yield return null;
            Matar(jefe);
            yield return EsperarEstado(jefe, "TZC_Muerte", 2f);
            Assert.IsTrue(AnimadorActivo(jefe).GetCurrentAnimatorStateInfo(0).IsName("TZC_Muerte"), "no reproduce TZC_Muerte");
            for (float t = 0f; t < 3f; t += Time.deltaTime) yield return null;
            var info = AnimadorActivo(jefe).GetCurrentAnimatorStateInfo(0);
            Assert.IsTrue(info.IsName("TZC_Muerte") && info.normalizedTime >= 1f, "no se queda tumbado");
        }

        [UnityTest]
        public IEnumerator Jaguar_MuereComoJaguar()
        {
            Component jefe = null;
            yield return Pelear("Nivel6_Aztecas", (j, _) => jefe = j);
            float vida = (float)Base.GetField("vidaMaxima").GetValue(jefe);
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vida * 0.4f });   // fase 2: se transforma en jaguar
            var jaguar = jefe.GetType().GetField("modeloJaguar").GetValue(jefe) as GameObject;
            for (float t = 0f; t < 6f && !jaguar.activeSelf; t += Time.deltaTime) yield return null;
            Assert.IsTrue(jaguar.activeSelf, "no se transformó en jaguar");
            Matar(jefe);
            yield return EsperarEstado(jefe, "JAG_Muerte", 2f);
            Assert.IsTrue(jaguar.activeSelf, "al morir volvió a guerrero");
            Assert.IsTrue(AnimadorActivo(jefe).GetCurrentAnimatorStateInfo(0).IsName("JAG_Muerte"), "no reproduce JAG_Muerte");
        }
    }
}
