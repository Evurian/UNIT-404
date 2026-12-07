using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Prueba en juego: al entrar el jugador en la arena el combate arranca, el jefe se mueve o ataca,
    /// recibe daño por el contrato IDamageable y cambia de fase al perder vida.
    /// </summary>
    public class CombateJefesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";

        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };

        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Danable = System.Type.GetType("IDamageable, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Jefe_ArrancaAlEntrarEnLaArenaYCambiaDeFase([ValueSource(nameof(Niveles))] string nivel)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                Carpeta + nivel + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefe = GameObject.FindWithTag("Jefe");
            Assert.IsNotNull(jugador); Assert.IsNotNull(jefe);
            var c = jefe.GetComponent(Base);
            Assert.IsNotNull(c);

            var rb = jugador.GetComponent<Rigidbody>();
            rb.isKinematic = true;                                   // que no caiga: solo queremos que esté en la arena
            jugador.transform.position = new Vector3(130f, jefe.transform.position.y + 2f, 3f);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(c); f++) yield return null;
            foreach (var col in jugador.GetComponentsInChildren<Collider>()) col.enabled = false;   // que los golpes no lo hagan reaparecer
            Vector3 antes = jefe.transform.position;
            bool movio = false, ataco = false;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                movio |= (jefe.transform.position - antes).magnitude > 0.5f;
                ataco |= GameObject.Find("ProyectilJefe") != null || GameObject.Find("AreaPeligro") != null || GameObject.Find("Esbirro") != null;
                yield return null;
            }

            Assert.IsTrue((bool)Base.GetProperty("Activo").GetValue(c), "el combate no arrancó");
            Assert.IsTrue(movio || ataco, "el jefe ni se movió ni atacó");

            float vidaMax = (float)Base.GetField("vidaMaxima").GetValue(c);
            var golpe = Danable.GetMethod("TakeDamage");
            for (int i = 0; i < 100 && (int)Base.GetProperty("Fase").GetValue(c) < 2; i++) golpe.Invoke(c, new object[] { 1f });
            Assert.AreEqual(2, (int)Base.GetProperty("Fase").GetValue(c), "con 2/3 de vida pasa a la fase 2");
            Assert.Less((float)Base.GetProperty("Vida").GetValue(c), vidaMax);
            yield return new WaitForSeconds(3f);                     // la fase 2 corre sin errores

            for (int i = 0; i < 100 && (int)Base.GetProperty("Fase").GetValue(c) < 3; i++) golpe.Invoke(c, new object[] { 1f });
            Assert.AreEqual(3, (int)Base.GetProperty("Fase").GetValue(c), "con 1/3 de vida pasa a la fase 3");
            yield return new WaitForSeconds(5f);                     // la fase 3 corre sin errores (un error en consola falla el test)
            Assert.IsFalse((bool)Base.GetProperty("Derrotado").GetValue(c));
        }
    }
}
