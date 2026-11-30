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
        public void Nivel_TieneInicioCamaraYJugador(string nivel)
        {
            Abrir(nivel);
            Assert.IsNotNull(GameObject.Find("PlayerStart"));
            Assert.IsNotNull(Camera.main);
            Assert.AreEqual(1, ConTag("Player").Length);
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
