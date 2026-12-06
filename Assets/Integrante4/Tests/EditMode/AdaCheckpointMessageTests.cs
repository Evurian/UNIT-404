using System;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Unit404.Integrante4.Tests
{
    // ODD S61 / T60: entering a checkpoint shows a pulsing "Mensaje de Ada" card above it, once;
    // T hides it. E stays Integrante 1's (terminal + chip folder).
    public class AdaCheckpointMessageTests
    {
        [Test]
        public void Card_ShowsOncePerCheckpoint_AndHidesOnDismiss()
        {
            var card = new AdaCard();
            Assert.IsFalse(card.Visible);
            Assert.IsTrue(card.Enter(), "first entry shows it");
            Assert.IsTrue(card.Visible);
            card.Dismiss();
            Assert.IsFalse(card.Visible);
            Assert.IsFalse(card.Enter(), "never again for the same checkpoint");
            Assert.IsFalse(card.Visible);
        }

        [Test]
        public void Card_LeavingWithoutDismiss_KeepsItVisible()
        {
            var card = new AdaCard();
            card.Enter();
            Assert.IsFalse(card.Enter());
            Assert.IsTrue(card.Visible, "only T hides it");
        }

        [Test]
        public void Pulse_StaysBetweenMinAndMax()
        {
            for (float t = 0f; t < 3f; t += 0.05f)
            {
                float s = AdaCard.Pulse(t);
                Assert.That(s, Is.InRange(AdaCard.PulseMin, AdaCard.PulseMax));
            }
            Assert.AreNotEqual(AdaCard.Pulse(0f), AdaCard.Pulse(0.2f), "it moves");
        }

        [TestCase("Ada: Punto de control guardado.", "Punto de control guardado.")]
        [TestCase("Sin prefijo", "Sin prefijo")]
        public void Body_DropsTheSpeakerPrefix(string line, string body)
        {
            Assert.AreEqual(body, AdaCard.Body(line));
        }

        [TestCase("Nivel1_Mesopotamia", 1)]
        [TestCase("Nivel2_Egipto", 2)]
        [TestCase("Nivel3_Grecia", 3)]
        [TestCase("Nivel4_China", 4)]
        public void EveryCheckpoint_HasAHiddenAdaCardAboveIt(string sceneName, int level)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Type type = Type.GetType("AdaCheckpointMessage, Assembly-CSharp");
            Assert.IsNotNull(type, "AdaCheckpointMessage not found");
            GameObject[] checkpoints = GameObject.FindGameObjectsWithTag("Checkpoint");
            Assert.AreEqual(2, checkpoints.Length);
            foreach (GameObject cp in checkpoints)
            {
                Component msg = cp.GetComponent(type);
                Assert.IsNotNull(msg, cp.name + " AdaCheckpointMessage");
                var card = (GameObject)type.GetField("card").GetValue(msg);
                Assert.IsNotNull(card, cp.name + " card");
                Assert.IsFalse(card.activeSelf, cp.name + " card hidden at start");
                Assert.Greater(card.transform.position.y, cp.GetComponent<Collider>().bounds.max.y, cp.name + " card above the terminal");
                Canvas canvas = card.GetComponentInParent<Canvas>(true);
                Assert.AreEqual(RenderMode.WorldSpace, canvas.renderMode, cp.name + " world-space card");
                Assert.AreEqual(KeyCode.T, (KeyCode)type.GetField("dismissKey").GetValue(msg));
                Assert.AreEqual(level, (int)type.GetField("level").GetValue(msg));
                var texts = card.GetComponentsInChildren<TMP_Text>(true);
                Assert.IsTrue(Array.Exists(texts, t => t.text == "Mensaje de Ada"), cp.name + " title");
                Assert.IsTrue(Array.Exists(texts, t => t.text.Contains("[T]")), cp.name + " key hint");
                Assert.IsNotNull(type.GetField("lineText").GetValue(msg), cp.name + " line text");
                Assert.IsNotNull(type.GetField("narrator").GetValue(msg), cp.name + " narrator");
            }
        }

        [Test]
        public void Entering_ShowsTheCardAndAdaSpeaks_ThenTHidesIt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type viewType = Type.GetType("HudExtrasView, Assembly-CSharp");
            var view = new GameObject("HUD").AddComponent(viewType);
            var adaText = new GameObject("Mensaje").AddComponent<Text>();
            viewType.GetField("adaText").SetValue(view, adaText);
            Type narratorType = Type.GetType("LevelNarrator, Assembly-CSharp");
            var narrator = new GameObject("Narrador").AddComponent(narratorType);
            narratorType.GetField("level").SetValue(narrator, 3);
            Call(narrator, "Start");

            Type type = Type.GetType("AdaCheckpointMessage, Assembly-CSharp");
            var cp = new GameObject("Checkpoint_1");
            var msg = cp.AddComponent(type);
            var card = new GameObject("MensajeAda");
            card.SetActive(false);
            var line = new GameObject("Linea").AddComponent<TextMeshPro>();
            type.GetField("card").SetValue(msg, card);
            type.GetField("lineText").SetValue(msg, line);
            type.GetField("narrator").SetValue(msg, narrator);
            type.GetField("level").SetValue(msg, 3);

            Call(msg, "Show");
            Assert.IsTrue(card.activeSelf);
            Assert.AreEqual(AdaCard.Body(AdaDialogue.Checkpoint(3)), line.text);
            Assert.AreEqual(AdaDialogue.Checkpoint(3), adaText.text, "also in the Ada panel");

            Call(msg, "Hide");
            Assert.IsFalse(card.activeSelf);
            Call(msg, "Show");
            Assert.IsFalse(card.activeSelf, "once per checkpoint");
        }

        static void Call(Component c, string method)
        {
            MethodInfo m = c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(m, c.GetType().Name + "." + method + " not found");
            m.Invoke(c, null);
        }
    }
}
