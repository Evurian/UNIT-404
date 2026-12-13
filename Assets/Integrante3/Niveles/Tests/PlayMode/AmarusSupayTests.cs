using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Amarus de Supay (GDD §7.2 y §8.7): ya no son esferas sino el modelo del amaru (serpiente con cabeza de llama) con sus
    /// animaciones; emergen del suelo, reptan pegados a él hacia el robot y lo muerden; al reiniciar la pelea desaparecen.
    /// </summary>
    public class AmarusSupayTests
    {
        static readonly System.Type Amaru = System.Type.GetType("Unit404.Integrante3.Jefes.AmaruSupay, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Amaru_EmergeReptaYMuerde()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel7_Incas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(134f, 6f, 0f);
            float suelo = jefeGo.transform.position.y;

            Component a = null;
            for (float t = 0f; t < 40f && a == null; t += Time.deltaTime)
            {
                a = Object.FindObjectsByType(Amaru, FindObjectsSortMode.None).Cast<Component>().FirstOrDefault();
                yield return null;
            }
            Assert.IsNotNull(a, "Supay no invocó amarus");
            Assert.IsNull(GameObject.Find("Esbirro"), "sigue invocando esferas");
            var piel = a.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsNotNull(piel, "el amaru sin modelo");
            Assert.IsTrue(piel.sharedMaterials.Any(m => m != null && m.name == "M_Amaru_Plumas" && m.GetTexture("_BaseMap") != null), "el amaru sin alas");
            Assert.IsTrue(piel.bones.Any(b => b.name == "ala.L") && piel.bones.Any(b => b.name == "ala.R"), "las alas sin huesos");
            var anim = a.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim.runtimeAnimatorController, "el amaru sin animaciones");
            CollectionAssert.IsSupersetOf(anim.runtimeAnimatorController.animationClips.Select(c => c.name).ToArray(), new[] { "AMR_Reptar", "AMR_Ataque" });
            Assert.Less(a.transform.position.y, suelo - 0.3f, "no emerge del suelo");

            float d0 = Vector3.Distance(a.transform.position, jugador.transform.position);
            bool reptaEnSuelo = false, muerde = false;
            for (float t = 0f; t < 15f && a != null && !muerde; t += Time.deltaTime)
            {
                string estado = Amaru.GetProperty("Actual").GetValue(a).ToString();
                if (estado == "Reptar") reptaEnSuelo |= Mathf.Abs(a.transform.position.y - suelo) < 0.05f;
                muerde |= estado == "Morder";
                yield return null;
            }
            Assert.IsTrue(reptaEnSuelo, "no repta pegado al suelo");
            Assert.IsTrue(muerde, "no llega a morder al robot");
            Assert.Less(Vector3.Distance(a.transform.position, jugador.transform.position), Mathf.Max(d0 - 2f, 4f), "no se acerca al robot");   // puede emerger ya cerca

            // al reaparecer el robot la pelea se reinicia y los amarus desaparecen
            System.Type.GetType("GameEvents, Assembly-CSharp").GetMethod("RaisePlayerRespawned").Invoke(null, null);
            yield return null;
            Assert.IsEmpty(Object.FindObjectsByType(Amaru, FindObjectsSortMode.None), "quedan amarus tras reiniciar");
        }
    }
}
