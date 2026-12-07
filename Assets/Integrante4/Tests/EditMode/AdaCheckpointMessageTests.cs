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
                Assert.IsTrue(Array.Exists(texts, t => t.text == AdaCard.Announcement), cp.name + " announcement");
                Assert.IsTrue(Array.Exists(texts, t => t.text == AdaCard.KeyHint), cp.name + " key hint");
                Assert.IsNotNull(type.GetField("lineText").GetValue(msg), cp.name + " line text");
                Assert.IsNotNull(type.GetField("narrator").GetValue(msg), cp.name + " narrator");
            }
        }

        [Test]
        public void Entering_ShowsTheCard_ThenTHidesItAndAdaGivesTheNextStretchHint()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type viewType = Type.GetType("HudExtrasView, Assembly-CSharp");
            var view = new GameObject("HUD").AddComponent(viewType);
            var adaText = new GameObject("Mensaje").AddComponent<TextMeshProUGUI>();
            viewType.GetField("adaText").SetValue(view, adaText);
            Type narratorType = Type.GetType("LevelNarrator, Assembly-CSharp");
            var narrator = new GameObject("Narrador").AddComponent(narratorType);
            narratorType.GetField("level").SetValue(narrator, 3);
            Call(narrator, "Start");
            string startLine = adaText.text;

            Type type = Type.GetType("AdaCheckpointMessage, Assembly-CSharp");
            var cp = new GameObject("Checkpoint_2");
            var msg = cp.AddComponent(type);
            var card = new GameObject("MensajeAda");
            card.SetActive(false);
            var line = new GameObject("Linea").AddComponent<TextMeshPro>();
            type.GetField("card").SetValue(msg, card);
            type.GetField("lineText").SetValue(msg, line);
            type.GetField("narrator").SetValue(msg, narrator);
            type.GetField("level").SetValue(msg, 3);
            type.GetField("index").SetValue(msg, 2);

            Call(msg, "Show");
            Assert.IsTrue(card.activeSelf);
            Assert.AreEqual(AdaCard.Announcement, line.text, "the card only announces Ada");
            Assert.AreEqual(startLine, adaText.text, "entering does not change the Ada panel");

            Call(msg, "Hide");
            Assert.IsFalse(card.activeSelf);
            Assert.AreEqual(AdaDialogue.CheckpointHint(3, 2), adaText.text, "T reveals the next-stretch hint");
            Call(msg, "Show");
            Assert.IsFalse(card.activeSelf, "once per checkpoint");
        }

        // ODD S67: the card is about 60 % of its old size; its line and diamonds sit inside the sheet margin
        // and clear of the title.
        [TestCase("Nivel1_Mesopotamia", 5.0f)]
        [TestCase("Nivel2_Egipto", 5.0f)]
        [TestCase("Nivel3_Grecia", 3.5f)]
        [TestCase("Nivel4_China", 3.5f)]
        public void Card_IsSmall_AndItsLineAndDiamondsSitInsideTheSheet(string sceneName, float maxWorldWidth)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Type type = Type.GetType("AdaCheckpointMessage, Assembly-CSharp");
            foreach (GameObject cp in GameObject.FindGameObjectsWithTag("Checkpoint"))
            {
                var card = (GameObject)type.GetField("card").GetValue(cp.GetComponent(type));
                var root = (RectTransform)card.transform;
                Assert.LessOrEqual(root.sizeDelta.x * root.lossyScale.x, maxWorldWidth, cp.name + " world width");

                Rect sheet = Local(root, "Hoja");
                Rect band = Local(root, "Banda");
                Rect title = Local(root, "Titulo");
                const float margin = 24f;
                var inner = Rect.MinMaxRect(sheet.xMin + margin, sheet.yMin + margin, sheet.xMax - margin, sheet.yMax - margin);
                Assert.IsTrue(Inside(inner, band), cp.name + " accent line inside the margin");
                Assert.IsFalse(band.Overlaps(title), cp.name + " accent line clear of the title");
                foreach (string diamond in new[] { "DiamanteIzq", "DiamanteDer" })
                {
                    Rect d = Local(root, diamond);
                    Assert.IsTrue(Inside(inner, d), cp.name + " " + diamond + " inside the margin");
                    Assert.IsFalse(d.Overlaps(title), cp.name + " " + diamond + " clear of the title");
                }
            }
        }

        static Rect Local(RectTransform root, string childName)
        {
            var rt = (RectTransform)root.Find(childName);
            Assert.IsNotNull(rt, childName);
            Vector2 size = rt.sizeDelta;
            return new Rect(rt.anchoredPosition - size * 0.5f, size);
        }

        static bool Inside(Rect outer, Rect r) => r.xMin >= outer.xMin && r.xMax <= outer.xMax && r.yMin >= outer.yMin && r.yMax <= outer.yMax;

        static void Call(Component c, string method)
        {
            MethodInfo m = c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(m, c.GetType().Name + "." + method + " not found");
            m.Invoke(c, null);
        }
    }
}
