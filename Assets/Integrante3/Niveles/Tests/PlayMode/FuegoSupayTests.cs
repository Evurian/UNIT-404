using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Fuego de Supay (MEJORAS_JEFES.md 3): las tres puntas del tridente arden y se cargan antes de lanzar; las bolas de
    /// fuego salen de ellas y son fuego (sin la esfera); la ráfaga se ve; en la fase 2 la zona hundida echa brasas y en la
    /// fase 3 caen rocas ardientes.
    /// </summary>
    public class FuegoSupayTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Proyectil = System.Type.GetType("Unit404.Integrante3.Jefes.ProyectilJefe, Assembly-CSharp");

        [UnityTest]
        public IEnumerator TridenteArdiente_BolasRafagaBrasasYRocas()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel7_Incas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            var fuego = jefeGo.GetComponent("FuegoSupay");
            Assert.IsNotNull(fuego, "Supay sin FuegoSupay");
            var ft = fuego.GetType();

            // tres puntas en la cabeza del tridente, en la mano, separadas entre sí
            var puntas = (ParticleSystem[])ft.GetProperty("Puntas").GetValue(fuego);
            Assert.AreEqual(3, puntas.Length, "no encuentra las tres puntas del tridente");
            var mano = puntas[0].transform.parent;
            Assert.AreEqual("DEF-hand.R", mano.name, "el fuego no va en la mano del tridente");
            foreach (var p in puntas) Assert.Greater((p.transform.position - mano.position).magnitude, 1.8f, "el fuego no está en las puntas");
            Assert.Greater((puntas[0].transform.position - puntas[2].transform.position).magnitude, 0.2f, "las tres puntas están juntas");
            float calma = puntas[0].emission.rateOverTime.constant;
            float escala = jefeGo.transform.localScale.y;

            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(136f, 6f, 0f);

            // bolas de fuego: carga en las puntas, salen de ahí, sin esfera, con llamas y núcleo
            bool carga = false; Component bola = null; float desdePunta = 0f;
            for (float t = 0f; t < 15f && bola == null; t += Time.deltaTime)
            {
                carga |= puntas[0].emission.rateOverTime.constant > calma * 2f;
                Vector3 punta = (Vector3)ft.GetProperty("PuntoTridente").GetValue(fuego);
                bola = Object.FindObjectsByType(Proyectil, FindObjectsSortMode.None).Cast<Component>().FirstOrDefault();
                if (bola != null) desdePunta = (bola.transform.position - punta).magnitude;
                yield return null;
            }
            Assert.IsNotNull(bola, "no lanzó bolas de fuego");
            Assert.IsTrue(carga, "las puntas no se cargan de fuego antes de lanzar");
            Assert.Less(desdePunta, 1f, "la bola no sale del tridente");
            Assert.IsFalse(bola.GetComponent<Renderer>().enabled, "la bola de fuego sigue siendo una esfera");
            Assert.IsNotNull(bola.transform.Find("Llamas"), "la bola sin llamas");
            Assert.IsNotNull(bola.transform.Find("Nucleo_Fuego"), "la bola sin núcleo");

            // ráfaga visible
            for (float t = 0f; t < 15f && (int)ft.GetProperty("RafagasHechas").GetValue(fuego) == 0; t += Time.deltaTime) yield return null;
            Assert.Greater((int)ft.GetProperty("RafagasHechas").GetValue(fuego), 0, "no sopló la ráfaga");
            Assert.IsNotNull(GameObject.Find("Rafaga_Fuego"), "la ráfaga no se ve");

            // fase 2: brasas en la zona que se hunde
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.4f });
            GameObject brasas = null;
            for (float t = 0f; t < 30f && brasas == null; t += Time.deltaTime) { brasas = GameObject.Find("Brasas_Uku_Pacha"); yield return null; }
            Assert.IsNotNull(brasas, "la zona hundida no echa brasas");

            // fase 3: rocas ardientes
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.3f });
            Assert.AreEqual(3, (int)Base.GetProperty("Fase").GetValue(jefe));
            // crece poco a poco, envuelto en fuego
            yield return null;
            Assert.IsNotNull(GameObject.Find("Estallido_Fuego"), "no lo envuelve el fuego al crecer");
            Assert.Less(jefeGo.transform.localScale.y, escala * 1.4f, "crece de golpe");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(escala * 1.5f, jefeGo.transform.localScale.y, 0.01f, "no creció en la fase 3");
            Component roca = null;
            for (float t = 0f; t < 30f && roca == null; t += Time.deltaTime)
            {
                roca = Object.FindObjectsByType(Proyectil, FindObjectsSortMode.None).Cast<Component>()
                             .FirstOrDefault(p => p.GetComponent<Renderer>().sharedMaterial.name.Contains("Roca"));
                yield return null;
            }
            Assert.IsNotNull(roca, "no caen rocas ardientes");
            Assert.IsNotNull(roca.transform.Find("Llamas"), "la roca no arde");
        }
    }
}
