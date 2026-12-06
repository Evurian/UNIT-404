using System;
using System.Linq;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD S51, S55, S56: fewer Propulsor rings, pushing where the player is going, hoop facing the route.
    public class RingTests
    {
        [TestCase(3f, 4f, 0f, 0.6f, 0.8f, 0f)]
        [TestCase(-5f, 0f, 0f, -1f, 0f, 0f)]
        [TestCase(0f, 0f, 6f, 0f, 0f, 1f)]
        [TestCase(0.1f, 0.1f, 0f, 1f, 0f, 0f)] // almost still: level forward
        [TestCase(3f, -4f, 0f, 1f, 0f, 0f)]    // falling: never push down (L103)
        [TestCase(-5f, -5f, 0f, -1f, 0f, 0f)]
        [TestCase(0f, -9f, 0f, 1f, 0f, 0f)]    // falling straight: level forward
        public void PushDirection_FollowsTheTravelDirection(float vx, float vy, float vz, float ex, float ey, float ez)
        {
            RingMath.PushDirection(vx, vy, vz, out float x, out float y, out float z);
            Assert.AreEqual(ex, x, 0.001f);
            Assert.AreEqual(ey, y, 0.001f);
            Assert.AreEqual(ez, z, 0.001f);
        }

        // ODD S59: the ring takes back part of Integrante 1's impulse so the net push is softer.
        [TestCase(12f, 0.6f, 4.8f)]
        [TestCase(12f, 1f, 0f)]
        [TestCase(12f, 0f, 12f)]
        [TestCase(12f, 1.5f, 0f)]   // strength clamped to 0-1
        [TestCase(12f, -1f, 12f)]
        public void CounterImpulse_LeavesStrengthOfTheRingImpulse(float impulse, float strength, float expected)
        {
            Assert.AreEqual(expected, RingMath.CounterImpulse(impulse, strength), 0.001f);
        }

        [Test]
        public void PropulsorRing_DefaultsToSixtyPercentPush()
        {
            Type ringType = Type.GetType("PropulsorRing, Assembly-CSharp");
            var go = new GameObject("ring");
            try
            {
                Component ring = go.AddComponent(ringType);
                Assert.AreEqual(0.6f, (float)ringType.GetField("strength").GetValue(ring), 0.001f);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        // S56 kept 4 rings per level; S60 moved them to clear spots.
        [TestCase("Nivel1_Mesopotamia", new[] { 12f, 62f, 99f, 132f })]
        [TestCase("Nivel2_Egipto", new[] { 26f, 62f, 102f, 142f })]
        [TestCase("Nivel3_Grecia", new[] { 31f, 62f, 107f, 134f })]
        [TestCase("Nivel4_China", new[] { 26f, 60f, 104f, 142f })]
        public void Level_HasFourRings_AtTheApprovedSpots(string sceneName, float[] xs)
        {
            CollectionAssert.AreEqual(xs, Rings(sceneName).Select(r => r.transform.position.x).OrderBy(x => x).ToArray());
        }

        const float HoopRadius = 1.25f;

        // ODD S60: the hoop keeps >= 1.5 m from any solid, guard or boss and >= 2.5 m from any fragment or glyph.
        // Play-area bounds (Limites_*) and other trigger zones (wind, checkpoints, fall) are not obstacles.
        [TestCase("Nivel1_Mesopotamia")]
        [TestCase("Nivel2_Egipto")]
        [TestCase("Nivel3_Grecia")]
        [TestCase("Nivel4_China")]
        public void Rings_SitInClearSpots(string sceneName)
        {
            GameObject[] rings = Rings(sceneName);
            Physics.SyncTransforms();
            Collider[] all = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            foreach (GameObject ring in rings)
            {
                Vector3 c = ring.transform.position;
                foreach (Collider col in all)
                {
                    if (col.transform.IsChildOf(ring.transform) || col.name.StartsWith("Limites")) continue;
                    bool pickup = col.CompareTag("Fragmento") || col.CompareTag("Glifo");
                    bool person = col.CompareTag("Observador") || col.CompareTag("Jefe") || col.CompareTag("Enemigo");
                    if (col.isTrigger && !pickup && !person) continue;
                    bool exact = !(col is MeshCollider mesh) || mesh.convex;
                    Vector3 closest = exact ? col.ClosestPoint(c) : col.bounds.ClosestPoint(c);
                    float gap = Vector3.Distance(closest, c) - HoopRadius;
                    Assert.GreaterOrEqual(gap, pickup ? 2.5f : 1.5f, ring.name + " too close to " + col.name);
                }
                Assert.IsTrue(Physics.Raycast(c, Vector3.down, 12f), ring.name + " has ground within 12 m below");
            }
        }

        [TestCase("Nivel1_Mesopotamia", false)]
        [TestCase("Nivel2_Egipto", false)]
        [TestCase("Nivel3_Grecia", true)]
        [TestCase("Nivel4_China", true)]
        public void Rings_TurnThePushOnly_NeverTheHoop(string sceneName, bool threeD)
        {
            Type ringType = Type.GetType("PropulsorRing, Assembly-CSharp");
            Assert.IsNotNull(ringType, "PropulsorRing not found");
            foreach (GameObject ring in Rings(sceneName))
            {
                Component push = ring.GetComponent(ringType);
                Assert.IsNotNull(push, ring.name + " PropulsorRing");
                var trigger = ring.GetComponent<SphereCollider>();
                Assert.IsTrue(trigger != null && trigger.isTrigger, ring.name + " sphere trigger");
                Transform hoop = ring.transform.Find("AroVisual");
                Assert.IsNotNull(hoop, ring.name + " AroVisual");
                // 2.5D: the hoop faces the side camera; 3D: it faces along the route.
                Vector3 axis = threeD ? Vector3.right : Vector3.forward;
                Assert.AreEqual(1f, Mathf.Abs(Vector3.Dot(hoop.up, axis)), 0.001f, ring.name + " hoop facing");
                Assert.Less(Vector3.Angle(ring.transform.up, Vector3.right), 0.1f, ring.name + " pushes forward by default");

                Quaternion before = hoop.rotation;
                ringType.GetMethod("Aim").Invoke(push, new object[] { new Vector3(0f, 5f, 0f) });
                Assert.Less(Vector3.Angle(ring.transform.up, Vector3.up), 0.1f, ring.name + " push follows the player");
                Assert.Less(Quaternion.Angle(before, hoop.rotation), 0.1f, ring.name + " hoop does not turn");
            }
        }

        static GameObject[] Rings(string sceneName)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            return GameObject.FindGameObjectsWithTag("Propulsor");
        }
    }
}
