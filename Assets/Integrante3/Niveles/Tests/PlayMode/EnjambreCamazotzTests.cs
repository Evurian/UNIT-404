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
    /// Fase 3 de Camazotz: los murciélagos salen de las grietas lejos del robot, revolotean antes de lanzarse (el robot
    /// tiene tiempo de verlos) y su golpe le quita una vida.
    /// </summary>
    public class EnjambreCamazotzTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Murcielago = System.Type.GetType("Unit404.Integrante3.Jefes.MurcielagoCamazotz, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Fase3_SalenMurcielagosDeLasGrietasYAvisanAntesDeAtacar()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            var salud = jugador.GetComponent(System.Type.GetType("PlayerHealth, Assembly-CSharp"));
            var vidas = salud.GetType().GetField("lives");
            jugador.GetComponent<Rigidbody>().isKinematic = true;   // quieto en el suelo, con sus colliders
            jugador.transform.position = new Vector3(134f, 1f, 0f);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)Base.GetField("vidaMaxima").GetValue(jefe) * 0.72f });
            Assert.AreEqual(3, (int)Base.GetProperty("Fase").GetValue(jefe));
            int antes = (int)vidas.GetValue(salud);
            bool congelado = false;

            var nacimiento = new Dictionary<Object, float>();
            float minDistAlSalir = float.MaxValue, minDistPrimerSegundo = float.MaxValue;
            bool golpe = false;
            for (float t = 0f; t < 25f && !(golpe && nacimiento.Count >= 3); t += Time.deltaTime)
            {
                foreach (var m in Object.FindObjectsByType(Murcielago, FindObjectsSortMode.None))
                {
                    var c = (Component)m;
                    float d = Vector3.Distance(c.transform.position, jugador.transform.position);
                    if (!nacimiento.ContainsKey(m)) { nacimiento[m] = t; minDistAlSalir = Mathf.Min(minDistAlSalir, d); }
                    else if (t - nacimiento[m] < 1f) minDistPrimerSegundo = Mathf.Min(minDistPrimerSegundo, d);
                }
                if (!congelado && nacimiento.Count >= 3)
                {
                    // ya han salido: Camazotz se queda quieto, así la vida que pierda el robot es por un murciélago
                    ((MonoBehaviour)jefe).StopAllCoroutines();
                    ((MonoBehaviour)jefe).enabled = false;
                    congelado = true;
                    antes = (int)vidas.GetValue(salud);
                }
                golpe |= congelado && (int)vidas.GetValue(salud) < antes;
                yield return null;
            }
            Assert.GreaterOrEqual(nacimiento.Count, 3, "no salieron murciélagos en la fase 3");
            Assert.IsEmpty(GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(x => x.name == "Esbirro"), "ya no hay esferas");
            Assert.GreaterOrEqual(minDistAlSalir, 8f, "salen lejos del robot");
            Assert.GreaterOrEqual(minDistPrimerSegundo, 4f, "el primer segundo revolotean junto a la grieta: el robot los ve venir");
            Assert.IsTrue(golpe, "el golpe de un murciélago le quita una vida al robot");
        }
    }
}
