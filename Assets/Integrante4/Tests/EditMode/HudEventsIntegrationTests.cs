using System;
using System.Reflection;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Unit404.Integrante4.Tests
{
    // ODD integracion S5c: the full HUD listens to Integrante 1's chip, lock-on and glyph events
    // (GameEvents, ACUERDOS §5) and stops listening in OnDisable.
    // HudExtrasView and GameEvents live in Assembly-CSharp, so they are reached by reflection.
    public class HudEventsIntegrationTests
    {
        Component view;
        Text glyphText;
        Text[] labels;
        Image[] overlays;
        GameObject lockOn;

        [SetUp]
        public void BuildHud()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type viewType = Type.GetType("HudExtrasView, Assembly-CSharp");
            Assert.IsNotNull(viewType, "HudExtrasView not found");
            view = new GameObject("HUD").AddComponent(viewType);

            glyphText = new GameObject("Glifos").AddComponent<Text>();
            lockOn = new GameObject("MarcaObjetivo");
            Type slotType = viewType.GetNestedType("ChipSlot");
            Array slots = Array.CreateInstance(slotType, 3);
            labels = new Text[3];
            overlays = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                labels[i] = new GameObject("Chip" + i).AddComponent<Text>();
                overlays[i] = new GameObject("Recarga" + i).AddComponent<Image>();
                object slot = Activator.CreateInstance(slotType);
                slotType.GetField("label").SetValue(slot, labels[i]);
                slotType.GetField("cooldownOverlay").SetValue(slot, overlays[i]);
                slots.SetValue(slot, i);
            }
            viewType.GetField("glyphText").SetValue(view, glyphText);
            viewType.GetField("lockOnMarker").SetValue(view, lockOn);
            viewType.GetField("chipSlots").SetValue(view, slots);
            Call(view, "OnEnable");   // edit mode does not run OnEnable for plain MonoBehaviours
        }

        [TearDown]
        public void Unsubscribe() => Call(view, "OnDisable");

        [Test]
        public void ChipSlotChanged_ShowsNameAndFuelCost()
        {
            Raise("RaiseChipSlotChanged", 0, "Embestida", 2);
            Raise("RaiseChipSlotChanged", 2, "", 0);
            Assert.AreEqual(HudExtras.ChipLabel("Embestida", 2), labels[0].text);
            Assert.AreEqual(HudExtras.ChipLabel("", 0), labels[2].text);
        }

        [Test]
        public void ChipUsed_FillsCooldownAndDrainsOverTime()
        {
            Raise("RaiseChipSlotChanged", 1, "Vision", 1);
            Raise("RaiseChipUsed", 1, 4f);
            Assert.AreEqual(1f, overlays[1].fillAmount, 0.0001f);
            Call(view, "Tick", 1f);
            Assert.AreEqual(0.75f, overlays[1].fillAmount, 0.0001f);
            Call(view, "Tick", 10f);
            Assert.AreEqual(0f, overlays[1].fillAmount, 0.0001f);
            Assert.AreEqual(HudExtras.ChipLabel("Vision", 1), labels[1].text, "label kept while cooling down");
        }

        [Test]
        public void ChipObtained_PulsesTheSlotItLandsIn()
        {
            Raise("RaiseChipObtained", "Reparacion");   // ChipLoadout.Grant raises this before equipping
            Raise("RaiseChipSlotChanged", 0, "Embestida", 2);
            Raise("RaiseChipSlotChanged", 1, "Reparacion", 3);
            Assert.AreEqual(1, (int)view.GetType().GetProperty("LastPulsedSlot").GetValue(view));
        }

        [Test]
        public void LockOnAndGlyphEvents_UpdateTheHud()
        {
            Raise("RaiseLockOnChanged", true);
            Assert.IsTrue(lockOn.activeSelf);
            Raise("RaiseLockOnChanged", false);
            Assert.IsFalse(lockOn.activeSelf);
            Raise("RaiseGlyphsChanged", 3, 8);
            Assert.AreEqual("Glifos " + HudExtras.FormatGlyphs(3, 8), glyphText.text);
        }

        [Test]
        public void OnDisable_StopsListening()
        {
            Call(view, "OnDisable");
            Raise("RaiseGlyphsChanged", 5, 8);
            Raise("RaiseChipSlotChanged", 0, "Embestida", 2);
            Assert.AreEqual("Glifos " + HudExtras.FormatGlyphs(0, 8), glyphText.text);
            Assert.AreEqual(HudExtras.ChipLabel(null, 0), labels[0].text);
            Call(view, "OnEnable");   // TearDown unsubscribes again
        }

        static void Raise(string method, params object[] args)
        {
            Type events = Type.GetType("GameEvents, Assembly-CSharp");
            events.GetMethod(method, BindingFlags.Static | BindingFlags.Public).Invoke(null, args);
        }

        static void Call(Component c, string method, params object[] args)
        {
            MethodInfo m = c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(m, c.GetType().Name + "." + method + " not found");
            m.Invoke(c, args.Length == 0 ? null : args);
        }
    }
}
