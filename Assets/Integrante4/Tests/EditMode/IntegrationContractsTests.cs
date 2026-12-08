using System;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD integracion-4-integrantes S5 (T8): the events one member raises reach the member who shows them.
    // Anomalia, AchievementToast and GameEvents live in Assembly-CSharp, so they are reached by reflection.
    public class IntegrationContractsTests
    {
        static Type Find(string name)
        {
            Type type = Type.GetType(name + ", Assembly-CSharp");
            Assert.IsNotNull(type, name + " not found");
            return type;
        }

        // Integrante 2's Observers feed `Anomalia`; Integrante 4's HUD bar listens to `GameEvents.OnAnomalyChanged`.
        [Test]
        public void Anomaly_FromTheObservers_ReachesTheHudThroughGameEvents()
        {
            Type anomalia = Find("Anomalia"), events = Find("GameEvents");
            var received = new System.Collections.Generic.List<float>();
            Action<float> handler = v => received.Add(v);
            var ev = events.GetEvent("OnAnomalyChanged");
            ev.AddEventHandler(null, handler);
            try
            {
                anomalia.GetMethod("Reiniciar").Invoke(null, null);
                anomalia.GetMethod("Sumar").Invoke(null, new object[] { 30f });
                Assert.Contains(30f, received, "the HUD must see the new anomaly value");
                anomalia.GetMethod("Reiniciar").Invoke(null, null);
                Assert.AreEqual(0f, received[received.Count - 1], "and the reset");
            }
            finally { ev.RemoveEventHandler(null, handler); anomalia.GetMethod("Reiniciar").Invoke(null, null); }
        }

        // Integrante 1's achievement tracker raises `OnAchievementUnlocked`; Integrante 4's toast shows the badge.
        [Test]
        public void AchievementUnlocked_ShowsTheToastBadge()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type toastType = Find("AchievementToast"), events = Find("GameEvents");
            var go = new GameObject("Toast");
            var toast = go.AddComponent(toastType);
            var badge = new GameObject("Insignia", typeof(RectTransform)).GetComponent<RectTransform>();
            var label = new GameObject("Texto").AddComponent<TextMeshProUGUI>();
            toastType.GetField("badge").SetValue(toast, badge);
            toastType.GetField("label").SetValue(toast, label);
            badge.gameObject.SetActive(false);
            toastType.GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(toast, null);
            try
            {
                events.GetMethod("RaiseAchievementUnlocked").Invoke(null, new object[] { "Coleccionista" });
                Assert.AreEqual("Coleccionista", label.text);
                Assert.IsTrue(badge.gameObject.activeSelf, "badge slides in");
            }
            finally { toastType.GetMethod("OnDisable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(toast, null); UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
