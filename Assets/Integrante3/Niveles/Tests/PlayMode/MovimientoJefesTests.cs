using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Arreglos de MEJORAS_JEFES.md (0.1 y 0.2): con el robot quieto en el suelo de la arena, el jefe no se mete dentro del
    /// robot, no se sale de la arena, no se hunde en el suelo y, si no vuela, no se queda flotando (más de 2 s seguidos:
    /// los saltos de El Olvido son legítimos).
    /// </summary>
    public class MovimientoJefesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        [UnityTest]
        public IEnumerator Jefe_NoAtraviesaAlRobotNiSeSaleNiFlota([ValueSource(nameof(Niveles))] string nivel) => Probar(nivel, 2);

        [UnityTest]
        public IEnumerator Jefe_EnFase3TampocoSeSaleNiFlota([ValueSource(nameof(Niveles))] string nivel) => Probar(nivel, 3);

        IEnumerator Probar(string nivel, int fase)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                Carpeta + nivel + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var jugador = GameObject.FindWithTag("Player");
            var jefeGo = GameObject.FindWithTag("Jefe");
            var jefe = jefeGo.GetComponent(Base);
            bool vuela = jefe.GetType().Name == "JefeCamazotz";
            var campoRadio = Base.GetField("radio");
            float radio = campoRadio != null ? (float)campoRadio.GetValue(jefe) : 1.2f;
            float x0 = (float)Base.GetField("arenaInicioX").GetValue(jefe), x1 = (float)Base.GetField("arenaFinX").GetValue(jefe);
            float medioZ = (float)Base.GetField("arenaMedioZ").GetValue(jefe);
            int entorno = LayerMask.GetMask("Entorno");

            // el robot quieto, apoyado en el suelo de la arena, sin colliders (que los golpes no lo hagan reaparecer)
            var rb = jugador.GetComponent<Rigidbody>();
            rb.isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            Vector3 pos = new Vector3(x0 + 3f, jefeGo.transform.position.y + 1f, 0.5f);   // al principio de la arena: en el nivel 6 es la escalinata, más baja que la cima
            if (Physics.Raycast(new Vector3(pos.x, pos.y + 20f, pos.z), Vector3.down, out RaycastHit h, 40f, entorno, QueryTriggerInteraction.Ignore)) pos.y = h.point.y + 1f;
            jugador.transform.position = pos;

            // que arranque y pase a la fase 2: ahí están las embestidas largas (jaguar) y los saltos (El Olvido)
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;
            float vidaMax = (float)Base.GetField("vidaMaxima").GetValue(jefe);
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vidaMax * (fase == 2 ? 0.4f : 0.72f) });
            Assert.AreEqual(fase, (int)Base.GetProperty("Fase").GetValue(jefe));
            var campoLibro = jefe.GetType().GetField("zonaLibro");
            Bounds libro = campoLibro != null ? (Bounds)campoLibro.GetValue(jefe) : default;

            float flotando = 0f, peorFlotando = 0f, peorDentro = float.MaxValue, fueraDelLibro = 0f;
            for (float t = 0f; t < 16f; t += Time.deltaTime)
            {
                Vector3 p = jefeGo.transform.position;
                Assert.That(p.x, Is.InRange(x0 - 0.6f, x1 + 0.6f), nivel + ": el jefe se salió de la arena en X");
                Assert.That(Mathf.Abs(p.z), Is.LessThanOrEqualTo(medioZ + 0.6f), nivel + ": el jefe se salió de la arena en Z");
                if (libro.size.x > 0f)
                {
                    // en la fase 2 la picada de Camazotz sale del Libro hasta el robot y vuelve; en la fase 3 no se baja nunca
                    bool encima = p.x >= libro.min.x - 0.3f && p.x <= libro.max.x + 0.3f && Mathf.Abs(p.z) <= libro.max.z + 0.3f;
                    fueraDelLibro = encima ? 0f : fueraDelLibro + Time.deltaTime;
                    Assert.Less(fueraDelLibro, fase == 2 ? 4f : 0.01f, nivel + ": El Olvido se bajó del Libro y no volvió");
                }
                Vector3 d = jugador.transform.position - p;
                float alto = d.y; d.y = 0f;
                if (alto > -1f && alto < 3f) peorDentro = Mathf.Min(peorDentro, d.magnitude);
                if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit s, 60f, entorno, QueryTriggerInteraction.Ignore))
                {
                    Assert.GreaterOrEqual(p.y, s.point.y - 0.15f, nivel + ": el jefe se hundió en el suelo");
                    flotando = p.y - s.point.y > 0.6f ? flotando + Time.deltaTime : 0f;
                    peorFlotando = Mathf.Max(peorFlotando, flotando);
                }
                yield return null;
            }
            Assert.GreaterOrEqual(peorDentro, radio * 0.75f, nivel + ": el jefe se metió dentro del robot");
            if (!vuela) Assert.Less(peorFlotando, 2f, nivel + ": el jefe se quedó flotando");
        }
    }
}
