using System;
using System.Linq;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD S54 / T52: schematic minimap with the player, checkpoints, boss arena, portal and pending glyphs;
    // side view (X-Y) in levels 1-2, top view (X-Z, with side paths) in levels 3-4.
    public class MinimapTests
    {
        [TestCase(0f, 0f, 200f, 0f)]
        [TestCase(50f, 0f, 200f, 0.25f)]
        [TestCase(-10f, 0f, 200f, 0f)]
        [TestCase(300f, 0f, 200f, 1f)]
        [TestCase(5f, 5f, 5f, 0.5f)] // empty range: centred
        public void Fraction_IsThePlaceInsideTheRangeClamped(float value, float min, float max, float expected)
        {
            Assert.AreEqual(expected, MinimapMath.Fraction(value, min, max), 0.0001f);
        }

        [TestCase("Nivel1_Mesopotamia", false)]
        [TestCase("Nivel2_Egipto", false)]
        [TestCase("Nivel3_Grecia", true)]
        [TestCase("Nivel4_China", true)]
        public void Minimap_ShowsPlayerCheckpointsArenaPortalAndPendingGlyphs(string sceneName, bool topView)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Type type = Type.GetType("MinimapView, Assembly-CSharp");
            Assert.IsNotNull(type, "MinimapView not found");
            var map = (Component)UnityEngine.Object.FindFirstObjectByType(type);
            Assert.IsNotNull(map, "MinimapView in the level HUD");
            Assert.AreEqual("Marco", map.name);
            var refresh = type.GetMethod("Refresh");
            refresh.Invoke(map, null);

            Assert.AreEqual(1, Marks(map, "Jugador").Length);
            Assert.AreEqual(2, Marks(map, "Control").Length);
            Assert.AreEqual(1, Marks(map, "Arena").Length);
            Assert.AreEqual(1, Marks(map, "Portal").Length);
            Assert.AreEqual(8, Marks(map, "Glifo").Length);
            Assert.AreEqual(topView, Marks(map, "Sendero").Length >= 2, "side paths only in the top view");

            RectTransform player = Marks(map, "Jugador")[0], portal = Marks(map, "Portal")[0], arena = Marks(map, "Arena")[0];
            Assert.Less(player.anchorMin.x, arena.anchorMin.x, "start is left of the arena");
            Assert.Less(arena.anchorMax.x, portal.anchorMin.x + 0.001f, "arena before the portal");

            // the dot follows the robot: depth (Z) in the top view, height (Y) in the side view
            GameObject robot = GameObject.FindGameObjectWithTag("Player");
            float before = player.anchorMin.y;
            robot.transform.position += topView ? new Vector3(40f, 0f, 9f) : new Vector3(40f, 8f, 0f);
            refresh.Invoke(map, null);
            Assert.Greater(player.anchorMin.y, before + 0.2f);
            Assert.Greater(player.anchorMin.x, 0.15f);

            UnityEngine.Object.DestroyImmediate(GameObject.FindGameObjectsWithTag("Glifo").First());
            refresh.Invoke(map, null);
            Assert.AreEqual(7, Marks(map, "Glifo").Length, "collected glyphs leave the map");
        }

        // Visible marks of one kind, by name.
        static RectTransform[] Marks(Component map, string name) =>
            map.transform.Cast<Transform>().Where(t => t.name == name && t.gameObject.activeSelf).Cast<RectTransform>().ToArray();
    }
}
