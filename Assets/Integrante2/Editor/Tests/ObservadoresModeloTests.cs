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
        Assert.LessOrEqual(vis.cuerpo.GetComponent<SkinnedMeshRenderer>().sharedMesh.triangles.Length / 3, 7000);
    }

    [TestCase("Guardia_Meso")]
    [TestCase("Sacerdote_Egipcio")]
    [TestCase("Arquero_Egipcio")]
    public void Prefab_DePieYMirandoAlJugador(string n)
    {
        GameObject p = Object.Instantiate(Prefab(n));
        try
        {
            Transform frente = p.GetComponentsInChildren<Transform>(true).First(t => t.name == "Frente");
            Vector3 d = frente.position - p.transform.position;
            d.y = 0f;
            Assert.Greater(Vector3.Dot(d.normalized, Vector3.left), 0.95f, "mira a -X, por donde llega UNIT-404");
            var smr = p.GetComponentInChildren<SkinnedMeshRenderer>();
            Bounds b = smr.bounds;
            Assert.AreEqual(0f, b.min.y, 0.08f, "pies en el suelo");
            Assert.That(b.max.y, Is.InRange(1.65f, 2.5f), "alto de una persona (la lanza llega mas arriba)");
        }
        finally { Object.DestroyImmediate(p); }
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
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", "Sacerdote_Egipcio", 2)]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity", "Arquero_Egipcio", 1)]
    public void Nivel_CapsulasConPersonajeYVision(string escena, string personaje, int cuantos)
    {
        Prefab(personaje);
        EditorSceneManager.OpenScene(escena);
        var capsulas = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.CompareTag(Tags.Observador) && t.GetComponent<Observador>() == null)
            .Where(t => CrearObservadores.PersonajePara(escena.Contains("Nivel1") ? 1 : 2, t.name) == personaje).ToArray();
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
            Assert.AreEqual(Tags.Observador, obs.tag);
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
