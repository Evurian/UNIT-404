using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>Los guerreros incas con honda (nivel 7) lanzan piedras, no flechas: mismo proyectil, otro aspecto.</summary>
    public class PiedraHondaTests
    {
        static readonly System.Type Humano = System.Type.GetType("EnemigoHumano, Assembly-CSharp");
        static readonly System.Type Piedra = System.Type.GetType("Unit404.Integrante3.PiedraHonda, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Honda_DisparaUnaPiedraQueGolpea()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel7_Incas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var guerrero = GameObject.Find("Guerrero_Honda_1");
            var piedra = guerrero.GetComponent(Piedra);
            Assert.IsNotNull(piedra, "el hondero no tiene PiedraHonda");
            var p = Humano.GetMethod("Disparar").Invoke(guerrero.GetComponent(Humano), null) as Component;
            Assert.AreEqual(1, (int)Piedra.GetMethod("Revisar").Invoke(piedra, null));
            Assert.AreEqual("PiedraHonda", p.name);
            Assert.AreEqual("Enemigo", p.tag, "la piedra no golpea al robot");
            Assert.IsNotNull(p.transform.Find("Piedra"), "sin la piedra visible");
            yield return null;
            Assert.AreEqual(1, p.transform.childCount, "quedan piezas de la flecha");
        }
    }
}
