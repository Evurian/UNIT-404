using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// En los niveles 5 a 8 Ada habla en su panel del HUD: la misión del nivel al empezar, la pista al cerrar (T) el
    /// cartel de un punto de control, los avisos del jefe en cada fase y la frase final (no la genérica del Integrante 4).
    /// </summary>
    public class AdaNivelesTests
    {
        static System.Type T(string n) => System.Type.GetType(n + ", Assembly-CSharp");
        static readonly System.Type Dialogos = T("Unit404.Integrante3.DialogosAda");
        const string Generica = "Ada: Sigamos adelante, UNIT-404.";

        static string Linea(string metodo, params object[] args) =>
            (string)Dialogos.GetMethod(metodo).Invoke(null, args);

        static string TextoAda()
        {
            var hud = (Component)Object.FindFirstObjectByType(T("HudExtrasView"));
            var texto = hud.GetType().GetField("adaText").GetValue(hud);
            return (string)texto.GetType().GetProperty("text").GetValue(texto);
        }

        [UnityTest]
        public IEnumerator Ada_HablaEnCadaMomentoDelNivel([Values(5, 6, 7, 8)] int nivel)
        {
            string escena = new[] { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" }[nivel - 5];
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/" + escena + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType(T("Unit404.Integrante3.AdaNiveles")), "el nivel no tiene AdaNiveles");

            Assert.AreEqual(Linea("Inicio", nivel), TextoAda(), "al empezar Ada no da la misión del nivel");
            Assert.AreNotEqual(Generica, TextoAda());

            // T en el cartel del segundo punto de control
            var puntos = Object.FindObjectsByType(T("AdaCheckpointMessage"), FindObjectsSortMode.None).Cast<Component>().ToArray();
            Assert.AreEqual(2, puntos.Length);
            var segundo = puntos.First(p => (int)p.GetType().GetField("index").GetValue(p) == 2);
            segundo.GetType().GetMethod("Show").Invoke(segundo, null);
            yield return null;
            segundo.GetType().GetMethod("Hide").Invoke(segundo, null);
            yield return null; yield return null;
            Assert.AreEqual(Linea("Pista", nivel, 2), TextoAda(), "al pulsar T Ada no da la pista del tramo");

            // el jefe cambia a la fase 3
            var jefe = (Component)GameObject.FindWithTag("Jefe").GetComponent(T("Unit404.Integrante3.Jefes.JefeBase"));
            var evento = (System.Delegate)T("Unit404.Integrante3.Jefes.JefeBase")
                .GetField("OnFaseCambiada", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jefe);
            Assert.IsNotNull(evento, "nadie escucha los cambios de fase del jefe");
            evento.DynamicInvoke(3);
            Assert.AreEqual(Linea("Jefe", nivel, 3), TextoAda(), "Ada no avisa de la fase 3");

            var eventos = T("GameEvents");
            eventos.GetMethod("RaiseBossDefeated").Invoke(null, null);
            Assert.AreEqual(Linea("Derrota", nivel), TextoAda());
            eventos.GetMethod("RaiseLevelCompleted").Invoke(null, null);
            Assert.AreEqual(Linea("Fin", nivel), TextoAda(), "la frase final no es la del nivel");
        }

        [Test]
        public void Dialogos_TodosLosNivelesTienenSusFrases()
        {
            for (int n = 5; n <= 8; n++)
            {
                var frases = new[] { Linea("Inicio", n), Linea("Pista", n, 1), Linea("Pista", n, 2), Linea("Jefe", n, 1),
                                     Linea("Jefe", n, 2), Linea("Jefe", n, 3), Linea("Derrota", n), Linea("Fin", n) };
                foreach (var f in frases)
                {
                    Assert.AreNotEqual(Generica, f, "nivel " + n);
                    Assert.IsTrue(f.StartsWith("Ada: "), f);
                    Assert.LessOrEqual(f.Length, 120, "demasiado larga para el panel: " + f);
                }
                Assert.AreEqual(frases.Length, frases.Distinct().Count(), "frases repetidas en el nivel " + n);
            }
        }
    }
}
