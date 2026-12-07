using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Humo de Tezcatlipoca (MEJORAS_JEFES.md 2): el espejo de la espinilla echa humo con luz violeta, humea mucho más en
    /// la recarga (ventana de castigo) y los rayos dejan estela de humo.
    /// </summary>
    public class HumoTezcatlipocaTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Humo = System.Type.GetType("Unit404.Integrante3.Jefes.HumoTezcatlipoca, Assembly-CSharp");
        static readonly System.Type Proyectil = System.Type.GetType("Unit404.Integrante3.Jefes.ProyectilJefe, Assembly-CSharp");

        [UnityTest]
        public IEnumerator EspejoHumeanteYEstelaEnLosRayos()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel6_Aztecas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            var humo = jefeGo.GetComponent(Humo);
            Assert.IsNotNull(humo, "Tezcatlipoca sin HumoTezcatlipoca");
            Assert.IsNotNull(((Material)Humo.GetField("material").GetValue(humo)).GetTexture("_BaseMap"), "el humo sin textura");

            var espejo = (ParticleSystem)Humo.GetProperty("EspejoGuerrero").GetValue(humo);
            Assert.IsNotNull(espejo);
            Assert.AreEqual("DEF-shin.R.001", espejo.transform.parent.name, "el humo no sale de la espinilla");
            var luz = espejo.transform.parent.GetComponentInChildren<Light>();
            Assert.IsNotNull(luz, "sin luz violeta en el espejo");
            Assert.Greater(luz.color.b, luz.color.g);

            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(126f, jefeGo.transform.position.y + 1f, 0f);
            yield return new WaitForSeconds(1f);
            Assert.Greater(espejo.particleCount, 0, "el espejo no humea");
            float calma = (float)Humo.GetField("ritmoCalma").GetValue(humo);   // (al cargar un rayo también humea fuerte)

            bool estela = false, recarga = false;
            for (float t = 0f; t < 15f && !(estela && recarga); t += Time.deltaTime)
            {
                foreach (var p in Object.FindObjectsByType(Proyectil, FindObjectsSortMode.None))
                    estela |= ((Component)p).GetComponentInChildren<ParticleSystem>() != null;
                recarga |= (bool)Base.GetProperty("Vulnerable").GetValue(jefe) && espejo.emission.rateOverTime.constant > calma * 2f;
                yield return null;
            }
            Assert.IsTrue(estela, "los rayos no dejan estela de humo");
            Assert.IsTrue(recarga, "en la recarga el espejo no humea más");
        }
    }
}
