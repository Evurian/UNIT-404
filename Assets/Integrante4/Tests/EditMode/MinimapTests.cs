using System;
using System.Linq;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Unit404.Integrante4.Tests
{
    // ODD S64 / T63 (replaces the T52 dot map): a window of about 50 m that scrolls with the robot over a baked
    // orthographic picture of the real level (side view in levels 1-2, top view in levels 3-4), icons on top
    // (robot arrow, checkpoint flags, pending glyph tablets, boss, portal arch) and a route bar under it.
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

        [TestCase(100f, 0f, 200f, 50f, 75f)]   // centred on the robot
        [TestCase(10f, 0f, 200f, 50f, 0f)]     // clamped at the start
        [TestCase(195f, 0f, 200f, 50f, 150f)]  // clamped at the end
        [TestCase(20f, 0f, 40f, 50f, -5f)]     // world smaller than the window: centred
        public void WindowStart_FollowsTheRobotInsideTheLevel(float player, float min, float max, float window, float expected)
        {
            Assert.AreEqual(expected, MinimapMath.WindowStart(player, min, max, window), 0.0001f);
        }

        [TestCase(1f, 0f, -90f)]   // going right
        [TestCase(0f, 1f, 0f)]     // going up (or +Z in the top view)
        [TestCase(-1f, 0f, 90f)]   // going left
        public void ArrowAngle_PointsWhereTheRobotGoes(float vx, float vv, float expected)
        {
            Assert.AreEqual(expected, MinimapMath.ArrowAngle(vx, vv), 0.001f);
        }

        [TestCase("Nivel1_Mesopotamia", 1, false)]
        [TestCase("Nivel2_Egipto", 2, false)]
        [TestCase("Nivel3_Grecia", 3, true)]
        [TestCase("Nivel4_China", 4, true)]
        public void Level_HasABakedPictureOfItself(string sceneName, int level, bool topView)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Type type = Type.GetType("MinimapSource, Assembly-CSharp");
            Assert.IsNotNull(type, "MinimapSource not found");
            var source = (Component)UnityEngine.Object.FindFirstObjectByType(type);
            Assert.IsNotNull(source, "MinimapSource in the level");
            var map = (Sprite)type.GetField("map").GetValue(source);
            Assert.IsNotNull(map, "baked map sprite");
            Assert.AreEqual("Assets/Integrante4/Art/Minimap/Minimapa_Nivel" + level + ".png", AssetDatabase.GetAssetPath(map));
            Assert.GreaterOrEqual(map.texture.width, 1500, "sharp enough for a 50 m window");
            Assert.AreEqual(topView, (bool)type.GetField("topView").GetValue(source));
            Assert.AreEqual(level, (int)type.GetField("level").GetValue(source));

            var min = (Vector2)type.GetField("worldMin").GetValue(source);
            var max = (Vector2)type.GetField("worldMax").GetValue(source);
            Vector3 start = GameObject.Find("PlayerStart").transform.position, portal = GameObject.Find("PortalLlegada").transform.position;
            Assert.Less(min.x, start.x); Assert.Greater(max.x, portal.x);
            float v(Vector3 p) => topView ? p.z : p.y;
            Assert.Less(min.y, v(start)); Assert.Greater(max.y, v(portal));
            Assert.AreEqual((max.x - min.x) / (max.y - min.y), map.texture.width / (float)map.texture.height, 0.02f, "picture keeps the world's proportions");
        }

        [Test]
        public void HudPrefab_MinimapHasPictureIconsAndRouteBar()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante4/Prefabs/HUD.prefab");
            Type type = Type.GetType("MinimapView, Assembly-CSharp");
            var view = (Component)hud.GetComponentInChildren(type, true);
            Assert.IsNotNull(view);
            Assert.IsNotNull(view.GetComponent<RectMask2D>(), "the window clips the picture");
            Assert.IsNotNull(type.GetField("mapImage").GetValue(view), "picture");
            Assert.IsNotNull(type.GetField("icons").GetValue(view), "icon layer");
            foreach (string sprite in new[] { "arrowSprite", "flagSprite", "tabletSprite", "bossSprite", "archSprite" })
                Assert.IsNotNull(type.GetField(sprite).GetValue(view), sprite);
            Assert.IsNotNull(type.GetField("routeBar").GetValue(view), "route bar");
            Assert.IsNotNull(type.GetField("routeFill").GetValue(view), "route progress");
            Assert.IsNotNull(type.GetField("routeMarker").GetValue(view), "player on the route");
            Assert.AreEqual(50f, (float)type.GetField("windowMeters").GetValue(view), 0.01f);
        }

        [TestCase("Nivel1_Mesopotamia", false)]
        [TestCase("Nivel3_Grecia", true)]
        public void Minimap_ScrollsWithTheRobot_AndShowsTheLevelMarks(string sceneName, bool topView)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Type type = Type.GetType("MinimapView, Assembly-CSharp");
            var view = (Component)UnityEngine.Object.FindFirstObjectByType(type);
            Assert.IsNotNull(view, "MinimapView in the level HUD");
            var refresh = type.GetMethod("Refresh");
            refresh.Invoke(view, null);

            var image = (Image)type.GetField("mapImage").GetValue(view);
            var icons = (RectTransform)type.GetField("icons").GetValue(view);
            Assert.IsNotNull(image.sprite, "the baked picture is shown");
            Assert.AreEqual(1, Icons(icons, "Jugador").Length);
            Assert.AreEqual(2, Icons(icons, "Control").Length);
            Assert.AreEqual(8, Icons(icons, "Glifo").Length);
            Assert.AreEqual(1, Icons(icons, "Jefe").Length);
            Assert.AreEqual(1, Icons(icons, "Portal").Length);

            var route = (RectTransform)type.GetField("routeBar").GetValue(view);
            Assert.AreEqual(2, Icons(route, "Control").Length, "checkpoints on the route bar");
            Assert.AreEqual(1, Icons(route, "Arena").Length);
            Assert.AreEqual(1, Icons(route, "Portal").Length);
            var marker = (RectTransform)type.GetField("routeMarker").GetValue(view);
            float progressBefore = marker.anchorMin.x;

            // the picture moves left as the robot advances: the window follows it
            float before = image.rectTransform.anchoredPosition.x;
            GameObject robot = GameObject.FindGameObjectWithTag("Player");
            robot.transform.position += new Vector3(60f, 0f, 0f);
            refresh.Invoke(view, null);
            Assert.Less(image.rectTransform.anchoredPosition.x, before - 100f, "window scrolled");
            Assert.Greater(marker.anchorMin.x, progressBefore + 0.2f, "route progress advanced");

            // the robot icon stays inside the visible window
            RectTransform player = Icons(icons, "Jugador")[0];
            var viewport = (RectTransform)view.transform;
            float screenX = image.rectTransform.anchoredPosition.x + player.anchoredPosition.x;
            Assert.That(screenX, Is.InRange(0f, viewport.rect.width), "robot visible");

            UnityEngine.Object.DestroyImmediate(GameObject.FindGameObjectsWithTag("Glifo").First());
            refresh.Invoke(view, null);
            Assert.AreEqual(7, Icons(icons, "Glifo").Length, "collected glyphs leave the map");
        }

        static RectTransform[] Icons(RectTransform layer, string name) =>
            layer.Cast<Transform>().Where(t => t.name == name && t.gameObject.activeSelf).Cast<RectTransform>().ToArray();
    }
}
