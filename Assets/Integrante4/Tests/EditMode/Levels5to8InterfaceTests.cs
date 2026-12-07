using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Unit404.Integrante4.Tests
{
    // ODD integracion S6 (T11): levels 5-8 of Integrante 3 carry Integrante 4's minimap, "Sistema caído" screen and
    // boss life bar. The runtime classes live in Assembly-CSharp, so they are reached by reflection.
    public class Levels5to8InterfaceTests
    {
        static readonly string[] Levels = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };

        static string ScenePath(string name) => AssetDatabase.FindAssets(name + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
            .First(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);

        static MonoBehaviour Find(string typeName) => UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .FirstOrDefault(m => m != null && m.GetType().Name == typeName);

        [TestCase("Nivel5_Mayas", 5)]
        [TestCase("Nivel6_Aztecas", 6)]
        [TestCase("Nivel7_Incas", 7)]
        [TestCase("Nivel8_Archivo", 8)]
        public void Level_HasMinimapFallScreenAndBossBar(string scene, int level)
        {
            EditorSceneManager.OpenScene(ScenePath(scene));
            var source = Find("MinimapSource");
            Assert.IsNotNull(source, "minimap source");
            Type sourceType = source.GetType();
            Assert.AreEqual(level, sourceType.GetField("level").GetValue(source));
            Assert.IsNotNull(sourceType.GetField("map").GetValue(source), "baked picture");

            var fall = Find("FallScreen");
            Assert.IsNotNull(fall, "Sistema caído screen");
            Type fallType = fall.GetType();
            Assert.IsNotNull(fallType.GetField("playerStart").GetValue(fall), "player start");
            Assert.IsNotNull(fallType.GetField("arenaDoor").GetValue(fall), "arena door");
            Assert.AreEqual(2, ((Transform[])fallType.GetField("checkpoints").GetValue(fall)).Length, "checkpoints");
            Assert.AreSame(fall, Find("PauseMenu").GetType().GetField("fallScreen").GetValue(Find("PauseMenu")), "pause menu retry");

            var bar = Find("BossBarView");
            Assert.IsNotNull(bar, "boss bar");
            Assert.IsNotNull(bar.GetType().GetField("fill").GetValue(bar), "bar fill");
            Assert.IsNotNull(bar.GetType().GetField("interfaceGroup").GetValue(bar), "HUD group to erase");
        }

        // ODD integracion S12 (T17): in 3D the glyph tablets face along the route like the ring hoops.
        [TestCase("Nivel5_Mayas")]
        [TestCase("Nivel6_Aztecas")]
        [TestCase("Nivel7_Incas")]
        [TestCase("Nivel8_Archivo")]
        public void Glyphs_FaceAlongTheRoute(string scene)
        {
            EditorSceneManager.OpenScene(ScenePath(scene));
            var glyphs = GameObject.FindGameObjectsWithTag("Glifo");
            Assert.AreEqual(8, glyphs.Length, "glyphs of the level");
            foreach (var glyph in glyphs)
                Assert.AreEqual(90f, glyph.transform.eulerAngles.y, 0.01f, glyph.name + " must face along the route (+X)");
        }

        [Test]
        public void BossBar_FollowsTheBossLifeAndErasesTheInterface()
        {
            EditorSceneManager.OpenScene(ScenePath("Nivel8_Archivo"));
            var bar = Find("BossBarView");
            Type type = bar.GetType();
            var fill = (Image)type.GetField("fill").GetValue(bar);
            var group = (CanvasGroup)type.GetField("interfaceGroup").GetValue(bar);
            type.GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(bar, null);
            try
            {
                var boss = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "JefeOlvido");
                var bossType = boss.GetType();
                // edit mode does not run Awake: it gives the boss its full life
                bossType.GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(boss, null);
                type.GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(bar, null);
                var raise = bossType.GetMethod("DanoDirecto");
                float max = (float)bossType.GetField("vidaMaxima").GetValue(boss);
                Assert.AreEqual(1f, fill.fillAmount, 0.001f);
                // the boss only takes damage once the fight is active
                bossType.BaseType.GetProperty("Activo").GetSetMethod(true).Invoke(boss, new object[] { true });
                raise.Invoke(boss, new object[] { max / 4f });
                Assert.AreEqual(0.75f, fill.fillAmount, 0.001f, "the bar follows OnVidaCambiada");

                var erase = bossType.GetField("OnBorrarInterfaz", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var handler = (Action<float>)erase.GetValue(null);
                handler.Invoke(1f);
                Assert.Less(group.alpha, 0.2f, "interface erased");
                handler.Invoke(0f);
                Assert.AreEqual(1f, group.alpha, 0.001f, "interface back");
            }
            finally { type.GetMethod("OnDisable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(bar, null); }
        }

        [TestCase(30f, 60f, 0.5f)]
        [TestCase(0f, 60f, 0f)]
        [TestCase(90f, 60f, 1f)]
        [TestCase(10f, 0f, 0f)]
        public void BossBar_ShareIsTheLifeFractionClamped(float life, float max, float expected)
        {
            Type type = Type.GetType("BossBarView, Assembly-CSharp");
            Assert.AreEqual(expected, (float)type.GetMethod("Share").Invoke(null, new object[] { life, max }), 0.001f);
        }
    }
}
