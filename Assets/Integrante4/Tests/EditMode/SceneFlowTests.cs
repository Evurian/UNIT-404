using System.IO;
using System.Linq;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD S31 / T33: my scenes are wired in one flow on integrante-4.
    public class SceneFlowTests
    {
        const string Folder = "Assets/Integrante4/Scenes/";

        [TestCase("Inicio", "Introduccion")]
        [TestCase("Introduccion", "Transicion1_Mesopotamia")]
        [TestCase("Transicion1_Mesopotamia", "Nivel1_Mesopotamia")]
        [TestCase("Nivel1_Mesopotamia", "Transicion2_Egipto")]
        [TestCase("Transicion2_Egipto", "Nivel2_Egipto")]
        [TestCase("Nivel2_Egipto", "Transicion3_Grecia")]
        [TestCase("Transicion3_Grecia", "Nivel3_Grecia")]
        [TestCase("Nivel3_Grecia", "Transicion4_China")]
        [TestCase("Transicion4_China", "Nivel4_China")]
        [TestCase("Nivel4_China", "Transicion5_Mayas")]
        [TestCase("Transicion5_Mayas", "Nivel5_Mayas")]
        [TestCase("Nivel5_Mayas", "Transicion6_Aztecas")]
        [TestCase("Transicion6_Aztecas", "Nivel6_Aztecas")]
        [TestCase("Nivel6_Aztecas", "Transicion7_Incas")]
        [TestCase("Transicion7_Incas", "Nivel7_Incas")]
        [TestCase("Nivel7_Incas", "Transicion8_Archivo")]
        [TestCase("Transicion8_Archivo", "Nivel8_Archivo")]
        [TestCase("Nivel8_Archivo", "Despedida")]
        [TestCase("Despedida", "Creditos")]
        [TestCase("Creditos", "Cierre")]
        [TestCase("Cierre", "Inicio")]
        public void SceneFlow_NextFollowsTheStory(string current, string expected)
        {
            Assert.AreEqual(expected, SceneFlow.Next(current));
        }

        [Test]
        public void SceneFlow_UnknownSceneGoesBackToStart()
        {
            Assert.AreEqual(SceneFlow.Start, SceneFlow.Next("SampleScene"));
        }

        [Test]
        public void BuildSettings_StartAtInicioAndHoldEveryFlowSceneInOrder()
        {
            string[] enabled = EditorBuildSettings.scenes.Where(s => s.enabled)
                .Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray();
            CollectionAssert.AreEqual(SceneFlow.BuildOrder, enabled);
            Assert.AreEqual("Inicio", enabled[0]);
            foreach (var s in EditorBuildSettings.scenes.Where(s => s.enabled))
                Assert.IsTrue(File.Exists(s.path), s.path + " missing");
        }

        // Levels 5-8 live in Integrante 3's folder: find the scene by name.
        static string ScenePath(string name)
        {
            if (File.Exists(Folder + name + ".unity")) return Folder + name + ".unity";
            return AssetDatabase.FindAssets(name + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
                .First(p => Path.GetFileNameWithoutExtension(p) == name);
        }

        [TestCase("Introduccion")]
        [TestCase("Despedida")]
        [TestCase("Creditos")]
        [TestCase("Cierre")]
        [TestCase("Nivel1_Mesopotamia")]
        [TestCase("Nivel2_Egipto")]
        [TestCase("Nivel3_Grecia")]
        [TestCase("Nivel4_China")]
        [TestCase("Nivel5_Mayas")]
        [TestCase("Nivel6_Aztecas")]
        [TestCase("Nivel7_Incas")]
        [TestCase("Nivel8_Archivo")]
        public void Scene_NextSceneMatchesTheFlow(string sceneName)
        {
            EditorSceneManager.OpenScene(ScenePath(sceneName));
            var owner = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .First(m => m.GetType().Name == "StoryScene" || m.GetType().Name == "LevelNarrator");
            Assert.AreEqual(SceneFlow.Next(sceneName), owner.GetType().GetField("nextScene").GetValue(owner));
        }
    }
}
