using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD integracion S5a: "Sistema caído" hands the respawn to Integrante 1's PlayerRespawn
    // (lives, fuel and OnPlayerRespawned for the boss) instead of moving the player by hand.
    // FallScreen and Integrante 1's scripts live in Assembly-CSharp, so they are reached by reflection.
    public class FallScreenIntegrationTests
    {
        static readonly Vector3 StartPosition = new Vector3(2f, 2f, 0f);

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        [Test]
        public void Retry_UsesPlayerRespawn_RestoresLivesAndRaisesRespawned()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var start = new GameObject("PlayerStart");
            start.transform.position = StartPosition;

            var player = new GameObject("UNIT-404") { tag = "Player" };
            player.transform.position = new Vector3(50f, -20f, 0f);
            player.AddComponent<Rigidbody>();
            Component health = Add(player, "PlayerHealth");
            Component fuel = Add(player, "FuelSystem");
            Component respawn = Add(player, "PlayerRespawn");
            foreach (Component c in new[] { health, fuel, respawn }) Call(c, "Awake");
            foreach (Component c in new[] { health, fuel, respawn }) Call(c, "Start");
            health.GetType().GetField("lives").SetValue(health, 1);

            Component screen = Add(new GameObject("FallScreen"), "FallScreen");
            var panel = new GameObject("PanelCaida");
            panel.SetActive(false);   // the builder leaves the fall screen closed
            Set(screen, "panel", panel);
            Set(screen, "playerStart", start.transform);
            Set(screen, "checkpoints", new Transform[0]);

            int respawned = 0;
            Action onRespawned = () => respawned++;
            EventInfo evt = Type.GetType("GameEvents, Assembly-CSharp").GetEvent("OnPlayerRespawned");
            evt.AddEventHandler(null, onRespawned);
            try
            {
                Call(screen, "Show", player.transform);
                Assert.IsTrue(panel.activeSelf, "fall screen must open");
                Call(screen, "Retry");
            }
            finally { evt.RemoveEventHandler(null, onRespawned); }

            Assert.AreEqual(1, respawned, "OnPlayerRespawned (boss back to phase 1)");
            Assert.AreEqual(5, (int)health.GetType().GetField("lives").GetValue(health), "lives restored");
            Assert.AreEqual(0f, Vector3.Distance(StartPosition, player.transform.position), 0.0001f, "back at PlayerStart");
            Assert.IsFalse(panel.activeSelf);
            Assert.AreEqual(1f, Time.timeScale);
        }

        static Component Add(GameObject go, string typeName)
        {
            Type type = Type.GetType(typeName + ", Assembly-CSharp");
            Assert.IsNotNull(type, typeName + " not found");
            return go.AddComponent(type);
        }

        static void Call(Component c, string method, params object[] args)
        {
            MethodInfo m = c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m != null) m.Invoke(c, args.Length == 0 ? null : args);
        }

        static void Set(Component c, string field, object value) => c.GetType().GetField(field).SetValue(c, value);
    }
}
