using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Reglas de los niveles 5 a 8 (misma receta que los niveles 1-4 del Integrante 4).
    /// Comprueban la escena generada por ConstructorNiveles; un nivel aún no generado se ignora.
    /// </summary>
    public class NivelesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };

        static void Abrir(string nivel)
        {
            string ruta = Carpeta + nivel + ".unity";
            if (!System.IO.File.Exists(ruta)) Assert.Ignore(nivel + " aún no está generado");
            EditorSceneManager.OpenScene(ruta);
        }

        static GameObject[] ConTag(string tag) => GameObject.FindGameObjectsWithTag(tag);

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneOchoGlifos(string nivel)
        {
            Abrir(nivel);
            var g = ConTag("Glifo");
            Assert.AreEqual(8, g.Length);
            Assert.IsTrue(g.All(x => x.GetComponent<Collider>().isTrigger));
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneDosPuntosDeControlConLosNombresDelIntegrante1(string nivel)
        {
            Abrir(nivel);
            var cp = ConTag("Checkpoint").OrderBy(c => c.transform.position.x).ToArray();
            Assert.AreEqual(new[] { "Checkpoint_1", "Checkpoint_2" }, cp.Select(c => c.name).ToArray());
            Assert.IsTrue(cp.All(c => c.GetComponent<Collider>().isTrigger));
            Assert.Less(cp[1].transform.position.x, 125f, "Checkpoint_2 va en la puerta de la arena");
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TienePortalSolidoAlFinal(string nivel)
        {
            Abrir(nivel);
            var portal = GameObject.Find("PortalLlegada");
            Assert.IsNotNull(portal);
            Assert.AreEqual("Plataforma", portal.tag);
            Assert.IsFalse(portal.GetComponent<Collider>().isTrigger);
            Assert.Greater(portal.transform.position.x, 160f);
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneUnJefeEnLaArenaConModelo(string nivel)
        {
            Abrir(nivel);
            var jefes = ConTag("Jefe");
            Assert.AreEqual(1, jefes.Length);
            float x = jefes[0].transform.position.x;
            Assert.That(x, Is.InRange(120f, 160f));
            Assert.IsNotNull(jefes[0].GetComponent<Collider>());
            Assert.Greater(jefes[0].GetComponentsInChildren<Renderer>().Length, 0, "el jefe lleva su modelo");
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneElRobotDelIntegrante1EnModo3D(string nivel)
        {
            Abrir(nivel);
            var inicio = GameObject.Find("PlayerStart");
            Assert.IsNotNull(inicio);
            Assert.IsNotNull(Camera.main);
            var jugadores = ConTag("Player");
            Assert.AreEqual(1, jugadores.Length, "un solo Player (sin cubo de prueba)");
            Assert.IsNotNull(jugadores[0].GetComponent(System.Type.GetType("PlayerController, Assembly-CSharp")), "el Player es el robot del Integrante 1");
            Assert.Less(Vector3.Distance(jugadores[0].transform.position, inicio.transform.position), 0.1f);
            Assert.IsNull(GameObject.Find("JugadorTemporal"));

            var ajustes = Object.FindFirstObjectByType(System.Type.GetType("LevelSettings, Assembly-CSharp"));
            Assert.IsNotNull(ajustes, "falta LevelSettings");
            Assert.AreEqual("Mode3D", ajustes.GetType().GetField("mode").GetValue(ajustes).ToString());
            Assert.AreEqual(nivel[5] - '0', (int)ajustes.GetType().GetField("levelNumber").GetValue(ajustes));
            Assert.IsNotNull(Camera.main.GetComponent(System.Type.GetType("CameraFollow, Assembly-CSharp")));
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneHudMenuDePausaYResumen(string nivel)
        {
            Abrir(nivel);
            Assert.IsNotNull(Object.FindFirstObjectByType(System.Type.GetType("HudView, Assembly-CSharp")), "falta el HUD del Integrante 4");
            Assert.IsNotNull(Object.FindFirstObjectByType(System.Type.GetType("PauseMenu, Assembly-CSharp")), "falta el menú de pausa");
            var narrador = Object.FindFirstObjectByType(System.Type.GetType("LevelNarrator, Assembly-CSharp"));
            Assert.IsNotNull(narrador, "falta la tarjeta de fin de nivel");
            Assert.IsNotNull(narrador.GetType().GetField("transition").GetValue(narrador) as Object, "transición de cultura, como en los niveles 1-4");
        }

        // Paridad con los niveles 1-4 del Integrante 4: zona de llegada, mensajes de Ada, anillos con PropulsorRing,
        // pantalla "Sistema caído", barra del jefe, minimapa y vida ambiental.
        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneLaIntegracionDeLosNiveles1a4(string nivel)
        {
            Abrir(nivel);
            System.Type T(string n) => System.Type.GetType(n + ", Assembly-CSharp");
            var llegada = Object.FindFirstObjectByType(T("ArrivalZone")) as Component;
            Assert.IsNotNull(llegada, "zona de llegada");
            Assert.IsTrue(llegada.GetComponent<Collider>().isTrigger);
            Assert.Less(Mathf.Abs(llegada.transform.position.x - GameObject.Find("PortalLlegada").transform.position.x), 0.1f, "sobre el portal");
            Assert.AreEqual(2, Object.FindObjectsByType(T("AdaCheckpointMessage"), FindObjectsSortMode.None).Length, "Ada en los dos puntos de control");
            foreach (var anillo in ConTag("Propulsor"))
            {
                Assert.IsNotNull(anillo.GetComponent(T("PropulsorRing")), anillo.name + " sin PropulsorRing");
                Assert.IsInstanceOf<SphereCollider>(anillo.GetComponent<Collider>(), anillo.name);
            }
            Assert.IsNotNull(Object.FindFirstObjectByType(T("FallScreen")), "pantalla Sistema caído");
            Assert.IsNotNull(Object.FindFirstObjectByType(T("BossBarView")), "barra del jefe");
            Assert.IsNotNull(Object.FindFirstObjectByType(T("MinimapSource")), "minimapa");
            Assert.Greater(Object.FindObjectsByType(T("AmbientDrift"), FindObjectsSortMode.None).Length, 0, "vida ambiental");
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TieneCombustibleAnillosYObstaculosMoviles(string nivel)
        {
            Abrir(nivel);
            Assert.GreaterOrEqual(ConTag("Fragmento").Length, 15);
            Assert.GreaterOrEqual(ConTag("Propulsor").Length, 6);
            int moviles = ConTag("Obstaculo").Count(o => o.GetComponentInParent(System.Type.GetType("Unit404.Integrante3.ObstaculoMovil, Assembly-CSharp")) != null
                                                     || o.GetComponentInParent(System.Type.GetType("Unit404.Integrante3.ObstaculoPendulo, Assembly-CSharp")) != null);
            Assert.GreaterOrEqual(moviles, 2, "desde el nivel 3 hay obstáculos en movimiento");
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_EstaCerradoPorSeisLimitesYZonaDeCaida(string nivel)
        {
            Abrir(nivel);
            string[] lados = { "Inicio", "Fin", "Izquierda", "Derecha", "Techo", "Suelo" };
            foreach (var l in lados) Assert.IsNotNull(GameObject.Find("Limites_" + l), "falta Limites_" + l);
            var zona = GameObject.Find("ZonaCaida");
            Assert.IsNotNull(zona);
            Assert.IsTrue(zona.GetComponent<Collider>().isTrigger);
            float sueloMasBajo = GameObject.Find("Nivel").GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).Min(c => c.bounds.min.y);
            Assert.Less(zona.GetComponent<Collider>().bounds.max.y, sueloMasBajo);
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_RecorridoDeUnos190Metros(string nivel)
        {
            Abrir(nivel);
            var cols = GameObject.Find("Nivel").GetComponentsInChildren<Collider>();
            Assert.LessOrEqual(cols.Min(c => c.bounds.min.x), 1f);
            Assert.GreaterOrEqual(cols.Max(c => c.bounds.max.x), 185f);
        }
    }
}
