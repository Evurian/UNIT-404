using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Observadores con los personajes de Blender (CrearObservadores): prefabs bien armados (animaciones,
// ojos que brillan, mirando al jugador) y colocados en las capsulas de los niveles 1 y 2 con su
// campo de vision.
// Ejecutar: Window > General > Test Runner > EditMode > ObservadoresModeloTests.
public class ObservadoresModeloTests
{
    static GameObject Prefab(string n)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(CrearObservadores.CarpetaPrefabs + "/" + n + ".prefab");
        if (p == null) Assert.Ignore("Falta el prefab " + n + " (UNIT-404 > Integrante 2 > Crear Observadores).");
        return p;
    }

    [TestCase("Guardia_Meso")]
    [TestCase("Sacerdote_Meso")]
    [TestCase("Sacerdote_Egipcio")]
    [TestCase("Arquero_Egipcio")]
    [TestCase("Guardia_Meso_Mujer")]
    [TestCase("Sacerdote_Meso_Mujer")]
    [TestCase("Sacerdote_Egipcio_Mujer")]
    [TestCase("Arquero_Egipcio_Mujer")]
    [TestCase("Ballestero_Han")]
    [TestCase("Ballestero_Han_Mujer")]
    [TestCase("Alabardero_Han")]
    [TestCase("Alabardero_Han_Mujer")]
    [TestCase("Hoplita_Griego")]
    [TestCase("Hoplita_Griego_Mujer")]
    public void Prefab_TieneAnimacionesYOjos(string n)
    {
        GameObject p = Prefab(n);
        var vis = p.GetComponent<ObservadorVisual>();
        Assert.IsNotNull(vis);
        Assert.IsNotNull(vis.animator);
        var ctrl = vis.animator.runtimeAnimatorController as AnimatorController;
        Assert.IsNotNull(ctrl, "controller");
        string[] estados = ctrl.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        foreach (var c in CrearObservadores.Clips)
        {
            Assert.Contains(c.nombre, estados);
            Assert.IsNotNull(ctrl.layers[0].stateMachine.states.First(s => s.state.name == c.nombre).state.motion, c.nombre + " con clip");
        }
        Assert.AreEqual("Quieto", ctrl.layers[0].stateMachine.defaultState.name);
        Assert.IsNotNull(vis.cuerpo, "malla");
        Assert.GreaterOrEqual(vis.ranuraOjos, 0);
        Material ojos = vis.cuerpo.sharedMaterials[vis.ranuraOjos];
        Assert.IsTrue(ojos.IsKeywordEnabled("_EMISSION"), "los ojos pueden brillar");
        Assert.IsTrue(vis.cuerpo.sharedMaterials.All(m => m != null), "sin materiales vacios");
        // cuerpo realista (~7,5k tris) + vestuario: presupuesto de NPC de fondo
        Assert.LessOrEqual(vis.cuerpo.GetComponent<SkinnedMeshRenderer>().sharedMesh.triangles.Length / 3, 12500);
        Assert.IsTrue(vis.cuerpo.sharedMaterials.Any(m => m.name.StartsWith("MAT_Piel_")), "piel realista");
    }

    [TestCase("Guardia_Meso")]
    [TestCase("Sacerdote_Egipcio")]
    [TestCase("Arquero_Egipcio")]
    [TestCase("Guardia_Meso_Mujer")]
    [TestCase("Sacerdote_Egipcio_Mujer")]
    [TestCase("Arquero_Egipcio_Mujer")]
    [TestCase("Ballestero_Han")]
    [TestCase("Alabardero_Han_Mujer")]
    [TestCase("Hoplita_Griego")]
    [TestCase("Hoplita_Griego_Mujer")]
    public void Prefab_DePieYMirandoAlJugador(string n)
    {
        GameObject p = Object.Instantiate(Prefab(n));
        try
        {
            Transform frente = p.GetComponentsInChildren<Transform>(true).First(t => t.name == "Frente");
            Vector3 d = frente.position - p.transform.position;
            d.y = 0f;
            Assert.Greater(Vector3.Dot(d.normalized, Vector3.left), 0.95f, "mira a -X, por donde llega UNIT-404");
            // La malla en su pose (smr.bounds es una caja holgada que Unity agranda para las animaciones)
            var smr = p.GetComponentInChildren<SkinnedMeshRenderer>();
            var malla = new Mesh();
            smr.BakeMesh(malla, true);
            float[] ys = malla.vertices.Select(v => smr.transform.TransformPoint(v).y).ToArray();
            Object.DestroyImmediate(malla);
            Assert.AreEqual(0f, ys.Min(), 0.03f, "pies en el suelo");
            Assert.That(ys.Max(), Is.InRange(1.6f, 2.6f), "alto de una persona (la lanza llega mas arriba; la dory del hoplita, a 2,55)");
        }
        finally { Object.DestroyImmediate(p); }
    }

    // Enemigos repartidos por el recorrido (no solo en x 40-80) y ninguno en la arena del jefe.
    // Nivel 4: LevelSceneBuilder pone 4 en x 20-70 (torres y puertas); los de las torres bajan al pie de ellas
    // (x 44 y 74,5) y el 5.o se lleva al adarve.
    // Nivel 3: 4 hoplitas en el agora (x 46-73); el 5.o, del altar de la arena al sendero lateral de la ladera.
    [TestCase("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", 5, 2)]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", 5, 2)]
    [TestCase("Assets/Integrante4/Scenes/Nivel3_Grecia.unity", 5, 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel4_China.unity", 5, 1)]
    public void Nivel_EnemigosRepartidosFueraDeLaArena(string escena, int cuantos, int antesDeLaArena)
    {
        EditorSceneManager.OpenScene(escena);
        float[] xs = Object.FindObjectsByType<EnemigoHumano>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(e => e.transform.position.x).OrderBy(x => x).ToArray();
        Assert.AreEqual(cuantos, xs.Length, "enemigos en el nivel");
        Assert.IsTrue(xs.All(x => x < CrearObservadores.InicioArena), "ninguno en la arena del jefe: " + string.Join(", ", xs));
        Assert.GreaterOrEqual(xs.Count(x => x >= 40f && x < 80f), 1, "en la ciudad / el patio");
        Assert.GreaterOrEqual(xs.Count(x => x >= 80f && x < 120f), antesDeLaArena, "en el tramo antes de la arena");
        Assert.LessOrEqual(xs.Count(x => x < 40f), 1, "el tutorial casi libre");
    }

    [Test]
    public void Niveles_AlternanHombreYMujer()
    {
        Assert.AreEqual("Guardia_Meso", CrearObservadores.PersonajePara(1, "Guardia_1"));
        Assert.AreEqual("Guardia_Meso_Mujer", CrearObservadores.PersonajePara(1, "Guardia_2"));
        Assert.AreEqual("Sacerdote_Egipcio_Mujer", CrearObservadores.PersonajePara(2, "Sacerdote_1"));
        Assert.AreEqual("Sacerdote_Egipcio", CrearObservadores.PersonajePara(2, "Sacerdote_2"));
        Assert.AreEqual("Arquero_Egipcio_Mujer", CrearObservadores.PersonajePara(2, "Arquero_1"));
        Assert.AreEqual(TipoEnemigo.Lancero, CrearObservadores.TipoPara("Guardia_Meso_Mujer"));
        Assert.AreEqual(TipoEnemigo.Arquero, CrearObservadores.TipoPara("Arquero_Egipcio_Mujer"));
        Assert.AreEqual(TipoEnemigo.Sacerdote, CrearObservadores.TipoPara("Sacerdote_Meso_Mujer"));
        // nivel 4: ballesteros al pie de las torres, alabarderos (ji) en las puertas y el adarve
        Assert.AreEqual("Ballestero_Han_Mujer", CrearObservadores.PersonajePara(4, "Ballestero_1"));
        Assert.AreEqual("Ballestero_Han", CrearObservadores.PersonajePara(4, "Ballestero_2"));
        Assert.AreEqual("Alabardero_Han_Mujer", CrearObservadores.PersonajePara(4, "Ballestero_3"));
        Assert.AreEqual("Alabardero_Han", CrearObservadores.PersonajePara(4, "Ballestero_4"));
        Assert.AreEqual(TipoEnemigo.Arquero, CrearObservadores.TipoPara("Ballestero_Han"));
        Assert.AreEqual(TipoEnemigo.Lancero, CrearObservadores.TipoPara("Alabardero_Han_Mujer"));
        // nivel 3: hoplitas (lanceros)
        Assert.AreEqual("Hoplita_Griego", CrearObservadores.PersonajePara(3, "Hoplita_1"));
        Assert.AreEqual("Hoplita_Griego_Mujer", CrearObservadores.PersonajePara(3, "Hoplita_2"));
        Assert.AreEqual(TipoEnemigo.Lancero, CrearObservadores.TipoPara("Hoplita_Griego_Mujer"));
    }

    [Test]
    public void Visual_SeAlertaAlVerAlJugador()
    {
        GameObject p = Object.Instantiate(Prefab("Guardia_Meso"));
        var vision = new GameObject("Vision");
        try
        {
            vision.AddComponent<SphereCollider>();
            var obs = vision.AddComponent<Observador>();
            var vis = p.GetComponent<ObservadorVisual>();
            vis.observador = obs;
            MethodInfo update = typeof(ObservadorVisual).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
            update.Invoke(vis, null);
            Assert.IsFalse(vis.EnAlerta);
            typeof(Observador).GetField("ultimaVezVisto", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obs, Time.time);
            update.Invoke(vis, null);
            Assert.IsTrue(vis.EnAlerta, "al ver al jugador se pone alerta");
        }
        finally { Object.DestroyImmediate(p); Object.DestroyImmediate(vision); }
    }

    [TestCase("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", "Guardia_Meso", 2)]
    [TestCase("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", "Guardia_Meso_Mujer", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", "Sacerdote_Meso", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", "Sacerdote_Meso_Mujer", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", "Sacerdote_Egipcio", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", "Sacerdote_Egipcio_Mujer", 2)]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", "Arquero_Egipcio_Mujer", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", "Arquero_Egipcio", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel3_Grecia.unity", "Hoplita_Griego", 3)]
    [TestCase("Assets/Integrante4/Scenes/Nivel3_Grecia.unity", "Hoplita_Griego_Mujer", 2)]
    [TestCase("Assets/Integrante4/Scenes/Nivel4_China.unity", "Ballestero_Han", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel4_China.unity", "Ballestero_Han_Mujer", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel4_China.unity", "Alabardero_Han", 1)]
    [TestCase("Assets/Integrante4/Scenes/Nivel4_China.unity", "Alabardero_Han_Mujer", 2)]
    public void Nivel_CapsulasConPersonajeYVision(string escena, string personaje, int cuantos)
    {
        Prefab(personaje);
        EditorSceneManager.OpenScene(escena);
        var capsulas = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.CompareTag(Tags.Observador) && t.GetComponent<Observador>() == null)
            .Where(t => CrearObservadores.PersonajePara(InsertarJefes.NumeroNivel(System.IO.Path.GetFileNameWithoutExtension(escena)), t.name) == personaje).ToArray();
        Assert.AreEqual(cuantos, capsulas.Length, personaje);
        foreach (Transform c in capsulas)
        {
            Transform p = c.Find("Personaje");
            Assert.IsNotNull(p, c.name + " con personaje");
            Assert.AreEqual(personaje, PrefabUtility.GetCorrespondingObjectFromSource(p.gameObject).name);
            Assert.IsFalse(c.GetComponent<MeshRenderer>().enabled, c.name + ": la capsula ya no se ve");
            var obs = c.GetComponentInChildren<Observador>();
            Assert.IsNotNull(obs, c.name + " vigila");
            Assert.IsTrue(obs.conoVertical);
            Assert.AreEqual("Untagged", obs.tag, "el tag Observador es del cuerpo, no del cono (carriles de las puertas)");
            Assert.AreSame(obs, p.GetComponent<ObservadorVisual>().observador);
            Assert.Greater(Vector3.Dot(obs.transform.forward, Vector3.left), 0.99f, "mira al jugador");
            var cap = c.GetComponent<CapsuleCollider>();
            Assert.AreEqual(CrearObservadores.Alto, cap.height * c.lossyScale.y, 0.05f, "collider del tamano de una persona");
            Assert.AreEqual(Vector3.one, p.lossyScale, "el personaje no se deforma con la escala de la capsula");
            float pies = p.position.y;
            float baseCap = c.TransformPoint(cap.center - Vector3.up * cap.height * 0.5f).y;
            Assert.AreEqual(baseCap, pies, 0.02f, "pies en la base del collider");
        }
    }
}
