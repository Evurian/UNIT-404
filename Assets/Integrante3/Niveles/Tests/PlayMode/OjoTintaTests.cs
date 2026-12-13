using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Ojos de tinta del nivel 8: patrullan junto a la estantería (se desplazan en X), al atacar escupen una gota de tinta
    /// (un chorro de tinta de El Olvido) que va hacia el robot y es un proyectil enemigo, y con daño se encogen y dejan de vigilar.
    /// </summary>
    public class OjoTintaTests
    {
        static readonly System.Type Tipo = System.Type.GetType("Unit404.Integrante3.OjoTintaEnemigo, Assembly-CSharp");

        IEnumerator CargarNivel()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");     // lejos, para que ningún ojo lo vea mientras patrullan
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            jugador.transform.position = new Vector3(2f, 1.5f, 0f);
        }

        static Component Ojo(string nombre) => GameObject.Find(nombre).GetComponent(Tipo);
        static Transform Vision(Component ojo) => ((Component)Tipo.GetField("observador").GetValue(ojo)).transform;

        [UnityTest]
        public IEnumerator Patrulla_SeDesplazaPorLaEstanteria()
        {
            yield return CargarNivel();
            var ojo = Ojo("Ojo_Tinta_1");
            Assert.IsNotNull(ojo, "el ojo no tiene OjoTintaEnemigo");
            Vector3 antes = ojo.transform.position;
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(Mathf.Abs(ojo.transform.position.x - antes.x), 0.5f, "el ojo no patrulla");
            Assert.AreEqual(antes.z, ojo.transform.position.z, 0.01f, "se aparta de la estantería");
        }

        [UnityTest]
        public IEnumerator Ataque_EscupeTintaHaciaElRobot()
        {
            yield return CargarNivel();
            var ojo = Ojo("Ojo_Tinta_2");
            var blanco = new GameObject("Blanco").transform;
            blanco.position = ojo.transform.position + new Vector3(-6f, -2f, 0f);
            Tipo.GetMethod("Atacar").Invoke(ojo, new object[] { blanco });
            float carga = (float)Tipo.GetField("carga").GetValue(ojo);
            yield return new WaitForSeconds(carga + 0.2f);
            var gota = Tipo.GetProperty("UltimaGota").GetValue(ojo) as Component;
            Assert.IsNotNull(gota, "no escupió tinta");
            Assert.AreEqual("Enemigo", gota.tag, "la gota no golpea al robot");
            Vector3 hacia = (blanco.position - ojo.transform.position).normalized;
            Vector3 vel = (Vector3)gota.GetType().GetField("velocidad").GetValue(gota);
            Assert.Greater(Vector3.Dot(vel.normalized, hacia), 0.85f, "la gota no va hacia el robot");
            Assert.IsNotNull(GameObject.Find("Tinta_Chorro"), "no es un chorro de tinta de El Olvido");
            yield return new WaitForSeconds(0.5f);
            Assert.LessOrEqual(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(x => x.name == "GotaTinta"), 1, "debe lanzar un solo chorro");
        }

        [UnityTest]
        public IEnumerator Mirada_ElIrisVaConLaVisionYLaGotaNoSeInclina()
        {
            yield return CargarNivel();
            var ojo = Ojo("Ojo_Tinta_2");
            var vision = Vision(ojo);
            var visual = ojo.GetComponentInChildren(System.Type.GetType("Unit404.Integrante3.OjoTinta, Assembly-CSharp"));
            var globo = (Transform)visual.GetType().GetField("globo").GetValue(visual);
            Quaternion reposo = globo.localRotation;
            // a ratos mira hacia arriba (cada ojo a su ritmo): basta con que baje hacia el pasillo en algún momento
            bool baja = false, iris = false;
            for (float t = 0f; t < 6f && !(baja && iris); t += Time.deltaTime)
            {
                yield return null;
                if (t < 1f) continue;
                if (vision.forward.y < -0.3f) { baja = true; iris |= Quaternion.Angle(reposo, globo.localRotation) > 15f; }
            }
            Assert.IsTrue(baja, "la visión no baja hacia el pasillo");
            Assert.IsTrue(iris, "el iris se queda mirando al frente");

            // el robot justo debajo: el iris baja, la gota no se inclina
            var blanco = new GameObject("Blanco").transform;
            blanco.position = ojo.transform.position + new Vector3(-1f, -4.5f, -Mathf.Sign(ojo.transform.position.z) * 1.5f);
            Tipo.GetMethod("Atacar").Invoke(ojo, new object[] { blanco });
            // en tiempo, no en fotogramas (en lote van muy deprisa); cada ojo gira a su ritmo (variación al azar): hasta 2 s
            float dot = -1f;
            for (float t = 0f; t < 2f && dot < 0.9f; t += Time.deltaTime)
            {
                yield return null;
                Assert.Less(Vector3.Angle(ojo.transform.up, Vector3.up), 1f, "el cuerpo de tinta se inclina hacia el robot");
                dot = Vector3.Dot(vision.forward, (blanco.position - vision.position).normalized);
            }
            Assert.Greater(dot, 0.9f, "la visión no sigue al robot");
        }

        [UnityTest]
        public IEnumerator Dano_LoEncogeYDejaDeVigilar()
        {
            yield return CargarNivel();
            var ojo = Ojo("Ojo_Tinta_3");
            var vision = Vision(ojo).gameObject;
            Tipo.GetMethod("TakeDamage").Invoke(ojo, new object[] { 10f });
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(vision.activeInHierarchy, "sigue vigilando");
            Assert.IsFalse(ojo.gameObject.activeSelf, "no desapareció");
        }

        // La visión es lo que ve, no su cuerpo: un disparo que la toca no le hace daño (el Pulso busca IDamageable en los padres).
        [UnityTest]
        public IEnumerator Vision_FueraDelCuerpoYSinDano()
        {
            yield return CargarNivel();
            var dañable = System.Type.GetType("IDamageable, Assembly-CSharp");
            foreach (Component ojo in Object.FindObjectsByType(Tipo, FindObjectsSortMode.None))
            {
                var vision = Vision(ojo);
                Assert.IsFalse(vision.IsChildOf(ojo.transform), ojo.name + ": la visión cuelga del cuerpo");
                Assert.IsNull(vision.GetComponentInParent(dañable), ojo.name + ": tocar la visión le haría daño");
                Vector3 local = ojo.transform.InverseTransformPoint(vision.position);
                yield return new WaitForSeconds(0.5f);
                Assert.Less(Vector3.Distance(vision.position, ojo.transform.TransformPoint(local)), 0.15f, ojo.name + ": la visión no sigue al ojo");
            }
        }
    }
}
