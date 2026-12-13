using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Caverna de Camazotz: estalagmitas y estalactitas de roca volcánica con vetas de lava (no conos grises) y la fase 2,
    /// en la que la caverna se apaga poco a poco (postproceso, antorchas y brillo del suelo) y vuelve al reaparecer.
    /// </summary>
    public class CavernaCamazotzTests
    {
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Ambiente = System.Type.GetType("Unit404.Integrante3.AmbienteArena, Assembly-CSharp");

        static IEnumerator Cargar()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator Picada_SeAnunciaConUnaMarcaBajoElRobot()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;   // que la picada no lo saque de sitio
            jugador.transform.position = new Vector3(140f, 0.5f, 0f);
            var jefe = GameObject.FindWithTag("Jefe").GetComponent(Base);
            Assert.LessOrEqual((float)jefe.GetType().GetField("velocidadPicada").GetValue(jefe), 10f, "la picada sigue igual de rápida");
            Assert.GreaterOrEqual((float)jefe.GetType().GetField("anuncioPicada").GetValue(jefe), 0.7f, "el anuncio es demasiado corto para verlo");

            GameObject marca = null;
            for (float t = 0f; t < 25f && marca == null; t += Time.deltaTime) { marca = GameObject.Find("MarcaPicada"); yield return null; }
            Assert.IsNotNull(marca, "Camazotz se lanzó en picada sin marcar a dónde");
            yield return null;
            Vector3 m = marca.transform.position, r = jugador.transform.position;
            Assert.Less(Vector2.Distance(new Vector2(m.x, m.z), new Vector2(r.x, r.z)), 0.1f, "la marca no está bajo el robot");
            Assert.Less(m.y, r.y, "la marca no está en el suelo");
            var linea = marca.GetComponentsInChildren<LineRenderer>().First(l => l.name == "Linea");
            Assert.Less(Vector3.Distance(linea.GetPosition(0), jefe.transform.position), 0.5f, "la línea no sale del jefe");

            float vida = 0f;
            while (marca != null && vida < 3f) { vida += Time.deltaTime; yield return null; }
            Assert.IsTrue(marca == null, "la marca no desaparece");
            Assert.GreaterOrEqual(vida, 0.5f, "la marca dura muy poco para verla");
        }

        [UnityTest]
        public IEnumerator Estalagmitas_DeRocaConVetasDeLava()
        {
            yield return Cargar();
            var piezas = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => (t.name.StartsWith("Estalagmita_") || t.name.StartsWith("Estalactita_")) && t.GetComponent<Collider>() != null).ToArray();
            Assert.AreEqual(18, piezas.Length, "faltan estalagmitas o estalactitas");
            foreach (var p in piezas)
            {
                var kit = p.Find("Kit_" + p.name);
                Assert.IsNotNull(kit, p.name + " sin su roca");
                var malla = kit.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(2, malla.subMeshCount, p.name + ": sin vetas de lava");
                Assert.Greater(malla.vertexCount, 300, p.name + ": sigue siendo un cono simple");
                Assert.Greater(malla.GetTriangles(1).Length, 0, p.name + ": las vetas están vacías");
                var lava = kit.GetComponent<MeshRenderer>().sharedMaterials[1];
                Assert.IsTrue(lava.IsKeywordEnabled("_EMISSION") && lava.GetColor("_EmissionColor").maxColorComponent > 1f, p.name + ": la lava no brilla");
                var b = kit.GetComponent<Renderer>().bounds;
                Assert.GreaterOrEqual(b.size.y, 3f, p.name + " es pequeña");
                Assert.IsTrue(b.Contains(p.GetComponent<Collider>().bounds.center), p.name + ": el collider no está en la roca");
            }
            var estalagmita = GameObject.Find("Estalagmita_1").GetComponent<Collider>().bounds;
            Assert.LessOrEqual(estalagmita.min.y, 0.1f, "la estalagmita no apoya en el suelo");
            var estalactita = GameObject.Find("Estalactita_1").GetComponent<Collider>().bounds;
            Assert.GreaterOrEqual(estalactita.max.y, 19.5f, "la estalactita no cuelga del techo");
        }

        [UnityTest]
        public IEnumerator Fase2_LaCavernaSeApagaPocoAPoco_YVuelveAlReaparecer()
        {
            yield return Cargar();
            var amb = (Component)Object.FindFirstObjectByType(Ambiente);
            var volumen = (Component)Ambiente.GetField("volumenOscuridad").GetValue(amb);
            float Peso() => (float)volumen.GetType().GetField("weight").GetValue(volumen);
            var suelo = (Renderer[])Ambiente.GetField("brilloSuelo").GetValue(amb);
            Assert.IsNotNull(volumen, "sin postproceso de oscuridad");
            Assert.IsNotEmpty(suelo, "el suelo que brilla no se apaga");
            float Visible() => (float)Ambiente.GetProperty("OscuridadVisible").GetValue(amb);

            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(126f, 1.5f, 0f);
            var jefe = GameObject.FindWithTag("Jefe").GetComponent(Base);
            for (float t = 0f; t < 3f && !(bool)Base.GetProperty("Activo").GetValue(jefe); t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.8f);   // la noche de la arena ya cayó
            Color ambienteFase1 = RenderSettings.ambientLight;
            Assert.AreEqual(0f, Peso(), 0.01f);

            float vida = (float)Base.GetField("vidaMaxima").GetValue(jefe);
            Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vida * 0.4f });
            Assert.AreEqual(2, (int)Base.GetProperty("Fase").GetValue(jefe));
            yield return new WaitForSeconds(0.3f);
            Assert.That(Visible(), Is.InRange(0.05f, 0.7f), "la caverna se apaga de golpe, sin fundido");
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(Peso(), 0.8f, "la caverna no se apaga");
            Assert.Less(RenderSettings.ambientLight.maxColorComponent, ambienteFase1.maxColorComponent * 0.5f, "la luz ambiente no baja");
            var bloque = new MaterialPropertyBlock();
            suelo[0].GetPropertyBlock(bloque);
            Color base0 = suelo[0].sharedMaterial.GetColor("_EmissionColor");
            Assert.Less(bloque.GetColor("_EmissionColor").maxColorComponent, base0.maxColorComponent * 0.4f, "el suelo sigue brillando en la oscuridad");

            System.Type.GetType("GameEvents, Assembly-CSharp").GetMethod("RaisePlayerRespawned").Invoke(null, null);
            yield return new WaitForSeconds(1.6f);
            Assert.Less(Peso(), 0.05f, "al reaparecer la caverna no vuelve a encenderse");
        }
    }
}
