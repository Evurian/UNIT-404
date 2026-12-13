using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Enemigos de los niveles 5-8 (Assets/Integrante3/Enemigos, CrearEnemigos): mismos rig, clips y lógica que los
    /// Observadores del Integrante 2 (EnemigoHumano, Observador, ObservadorVisual) con trajes de cada cultura.
    /// </summary>
    public class EnemigosTests
    {
        const string Prefabs = "Assets/Integrante3/Enemigos/Prefabs/";
        const string Escenas = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Humanos =
        {
            "Guerrero_Atlatl", "Guerrero_Atlatl_Mujer", "Guerrero_Aguila", "Guerrero_Aguila_Mujer",
            "Guerrero_Jaguar", "Guerrero_Jaguar_Mujer", "Guerrero_Honda", "Guerrero_Honda_Mujer",
        };
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };

        static System.Type T(string n) => System.Type.GetType(n + ", Assembly-CSharp");

        static GameObject Prefab(string n)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + n + ".prefab");
            if (p == null) Assert.Ignore("Falta el prefab " + n + " (CrearEnemigos.Crear)");
            return p;
        }

        [TestCaseSource(nameof(Humanos))]
        public void Humano_UnaMallaConAtlasOjosYPielDeSuCultura(string n)
        {
            var smr = Prefab(n).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(1, smr.Length, "una sola malla por personaje, como los del Integrante 2");
            var mats = smr[0].sharedMaterials.Select(m => m.name).ToArray();
            string cultura = n.StartsWith("Guerrero_Atlatl") ? "Maya" : n.StartsWith("Guerrero_Honda") ? "Inca" : "Azteca";
            string sexo = n.EndsWith("_Mujer") ? "Mujer" : "Hombre";
            CollectionAssert.AreEquivalent(new[] { "MAT_Enemigos58_Atlas", "MAT_Enemigos58_Ojos", "MAT_Piel_" + sexo + "_" + cultura }, mats);
            Assert.AreEqual(21, smr[0].bones.Length, "rig de 21 huesos del Integrante 2");
            Assert.IsTrue(smr[0].bones.Any(b => b.name == "Arma"));
        }

        [TestCaseSource(nameof(Humanos))]
        public void Humano_TieneLosSeisClipsConLosRangosDelIntegrante2(string n)
        {
            var fbx = "Assets/Integrante3/Enemigos/Modelos/" + n + ".fbx";
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            var esperado = new[] { ("Quieto", 1, 97, true), ("Patrulla", 101, 133, true), ("Alerta", 141, 176, false),
                                   ("Golpe", 181, 194, false), ("Caida", 201, 246, false), ("Ataque", 251, 275, false) };
            Assert.AreEqual(esperado.Length, mi.clipAnimations.Length);
            foreach (var (nombre, desde, hasta, bucle) in esperado)
            {
                var c = mi.clipAnimations.Single(x => x.name == nombre);
                Assert.AreEqual(desde, c.firstFrame, 0.01f, nombre);
                Assert.AreEqual(hasta, c.lastFrame, 0.01f, nombre);
                Assert.AreEqual(bucle, c.loopTime, nombre);
            }
            var anim = Prefab(n).GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim.runtimeAnimatorController);
            Assert.AreEqual(6, anim.runtimeAnimatorController.animationClips.Distinct().Count());
            var vis = Prefab(n).GetComponent(T("ObservadorVisual"));
            Assert.IsNotNull(vis);
        }

        [Test]
        public void OjoDeTinta_FlotaMiraYEnciendeElIris()
        {
            var p = Prefab("Ojo_Tinta");
            var tipoOjo = T("Unit404.Integrante3.OjoTinta");
            var ojo = p.GetComponent(tipoOjo);
            Assert.IsNotNull(ojo);
            Assert.IsNotNull(tipoOjo.GetField("globo").GetValue(ojo) as Transform, "falta el globo ocular");
            Assert.IsNotNull(tipoOjo.GetField("frente").GetValue(ojo) as Transform, "falta el vacío Frente");
            var vis = p.GetComponent(T("ObservadorVisual"));
            var cuerpo = (Renderer)T("ObservadorVisual").GetField("cuerpo").GetValue(vis);
            int ranura = (int)T("ObservadorVisual").GetField("ranuraOjos").GetValue(vis);
            Assert.AreEqual("MAT_OjoTinta_Iris", cuerpo.sharedMaterials[ranura].name);
            Assert.IsTrue(cuerpo.sharedMaterials[ranura].IsKeywordEnabled("_EMISSION"));
            Assert.IsNull(p.GetComponentInChildren<Animator>(), "el ojo se anima por código");
        }

        [TestCaseSource(nameof(Niveles))]
        public void Nivel_TodosLosObservadoresTienenPersonajeVisionYLogica(string nivel)
        {
            string ruta = Escenas + nivel + ".unity";
            if (!System.IO.File.Exists(ruta)) Assert.Ignore(nivel + " aún no está generado");
            EditorSceneManager.OpenScene(ruta);
            var obs = GameObject.FindGameObjectsWithTag("Observador");
            Assert.GreaterOrEqual(obs.Length, 5, "pocos enemigos en " + nivel);
            var suelos = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => !c.isTrigger && !c.CompareTag("Observador") && c.transform.root.name != "Limites").ToArray();
            foreach (var g in obs)
            {
                var personaje = g.transform.Find("Personaje");
                Assert.IsNotNull(personaje, g.name + " sigue siendo una cápsula");
                var origen = PrefabUtility.GetCorrespondingObjectFromSource(personaje.gameObject);
                Assert.IsNotNull(origen, g.name + ": el personaje no es un prefab");
                StringAssert.StartsWith(Prefabs, AssetDatabase.GetAssetPath(origen), g.name + " usa un prefab de otra carpeta");
                Assert.IsFalse(g.GetComponent<MeshRenderer>().enabled, g.name + ": la cápsula roja se ve");
                var vision = g.transform.Find("Vision");
                Assert.IsNotNull(vision);
                Assert.IsNotNull(vision.GetComponent(T("Observador")));
                Assert.AreEqual("Untagged", vision.tag, "el cono no lleva el tag Observador (LevelSceneTests)");
                Assert.Less(g.transform.position.x, 120f, g.name + " está en la arena del jefe");

                var enemigo = g.GetComponent(T("EnemigoHumano"));
                if (nivel == "Nivel8_Archivo")
                {
                    Assert.IsNull(enemigo, "los ojos de tinta solo vigilan");
                    var ot = personaje.GetComponent(T("Unit404.Integrante3.OjoTinta"));
                    Assert.IsNotNull(ot);
                    var te = T("Unit404.Integrante3.OjoTintaEnemigo");
                    var oe = g.GetComponent(te);
                    Assert.IsNotNull(oe, g.name + ": el ojo no patrulla ni ataca");
                    Assert.AreSame(vision.GetComponent(T("Observador")), te.GetField("observador").GetValue(oe), g.name + ": otra visión");
                    Assert.AreSame(ot, te.GetField("ojo").GetValue(oe));
                    Assert.AreSame(personaje, te.GetField("personaje").GetValue(oe));
                    continue;
                }
                Assert.IsNotNull(enemigo, g.name + " sin EnemigoHumano");
                string tipo = T("EnemigoHumano").GetField("tipo").GetValue(enemigo).ToString();
                Assert.AreEqual(nivel == "Nivel6_Aztecas" ? "Lancero" : "Arquero", tipo, g.name);
                Assert.AreEqual(nivel == "Nivel7_Incas", g.GetComponent(T("Unit404.Integrante3.PiedraHonda")) != null, g.name + ": solo la honda lanza piedras");
                // de pie sobre algo: un collider sólido justo bajo los pies
                var cap = g.GetComponent<CapsuleCollider>();
                Vector3 pies = g.transform.TransformPoint(cap.center - Vector3.up * cap.height * 0.5f);
                Assert.IsTrue(suelos.Any(c => Mathf.Abs(c.bounds.max.y - pies.y) < 0.3f
                                              && pies.x >= c.bounds.min.x && pies.x <= c.bounds.max.x
                                              && pies.z >= c.bounds.min.z && pies.z <= c.bounds.max.z), g.name + " flota");
            }
        }
    }
}
