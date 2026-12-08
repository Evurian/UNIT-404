using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD S62 / T61: reaching the middle of the arrival temple shows the summary, with no speed or tilt condition.
    public class ArrivalZoneTests
    {
        [TestCase("Nivel1_Mesopotamia")]
        [TestCase("Nivel2_Egipto")]
        [TestCase("Nivel3_Grecia")]
        [TestCase("Nivel4_China")]
        public void Level_HasAMarkedArrivalZoneOverThePortal(string sceneName)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            GameObject portal = GameObject.Find("PortalLlegada");
            Assert.IsNotNull(portal);
            Bounds pad = portal.GetComponent<Collider>().bounds;

            GameObject zone = GameObject.Find("ZonaLlegada");
            Assert.IsNotNull(zone, "ZonaLlegada");
            var box = zone.GetComponent<BoxCollider>();
            Assert.IsTrue(box != null && box.isTrigger, "trigger box");
            Assert.IsNotNull(zone.GetComponent(Type.GetType("ArrivalZone, Assembly-CSharp")), "ArrivalZone");
            Bounds b = box.bounds;
            Vector3 standing = new Vector3(pad.center.x, pad.max.y + 0.5f, pad.center.z);
            Assert.IsTrue(b.Contains(standing), "covers the robot standing on the pad");
            Assert.IsTrue(b.Contains(standing + Vector3.up * 2.5f), "also when hovering over it");
            Assert.GreaterOrEqual(b.size.x, pad.size.x, "as wide as the pad");

            GameObject circle = GameObject.Find("CirculoLlegada");
            Assert.IsNotNull(circle, "glowing circle marks the spot");
            Assert.IsNull(circle.GetComponent<Collider>(), "the circle is only a mark");
            Assert.AreEqual(pad.center.x, circle.transform.position.x, 0.01f);
        }

        [Test]
        public void EnteringTheZone_CompletesTheLevelOnce()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type events = Type.GetType("GameEvents, Assembly-CSharp");
            EventInfo completed = events.GetEvent("OnLevelCompleted");
            int count = 0;
            Action handler = () => count++;
            completed.AddEventHandler(null, handler);
            try
            {
                Type type = Type.GetType("ArrivalZone, Assembly-CSharp");
                var zone = new GameObject("ZonaLlegada").AddComponent(type);
                MethodInfo arrive = type.GetMethod("Arrive");
                arrive.Invoke(zone, null);
                arrive.Invoke(zone, null);
                Assert.AreEqual(1, count);
            }
            finally { completed.RemoveEventHandler(null, handler); }
        }

        [Test]
        public void Narrator_CompletesOnlyOnce_WhenTheLandingAlsoFires()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type narratorType = Type.GetType("LevelNarrator, Assembly-CSharp");
            var narrator = new GameObject("Narrador").AddComponent(narratorType);
            var card = new GameObject("Tarjeta");
            narratorType.GetField("summaryCard").SetValue(narrator, card);
            MethodInfo complete = narratorType.GetMethod("Complete", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            complete.Invoke(narrator, null);
            Assert.IsTrue(card.activeSelf);
            Assert.IsTrue((bool)narratorType.GetProperty("Completed").GetValue(narrator));
            card.SetActive(false);
            complete.Invoke(narrator, null);   // Integrante 1's landing raises the event again
            Assert.IsFalse(card.activeSelf, "second completion is ignored");
        }
    }
}
