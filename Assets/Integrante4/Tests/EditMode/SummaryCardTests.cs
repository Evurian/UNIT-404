using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Unit404.Integrante4.Tests
{
    // ODD S63 / T62: the level summary is a parchment sheet in the game style: Metamorphous title "Nivel N — Cultura",
    // icon rows (score, 8 tablet marks, fuel bar), achievements as medallions, styled Continue button, entrance animation.
    public class SummaryCardTests
    {
        [TestCase(1, "Nivel 1 — Mesopotamia")]
        [TestCase(4, "Nivel 4 — China")]
        public void Title_NamesLevelAndCulture(int level, string title)
        {
            Assert.AreEqual(title, LevelSummary.Title(level));
        }

        [Test]
        public void PopScale_GrowsFromSmall_OvershootsAndSettlesAtOne()
        {
            Assert.AreEqual(UiAnimation.PopStart, UiAnimation.PopScale(0f, 0.5f), 0.001f);
            Assert.AreEqual(1f, UiAnimation.PopScale(0.5f, 0.5f), 0.001f);
            Assert.AreEqual(1f, UiAnimation.PopScale(3f, 0.5f), 0.001f, "rests at 1 afterwards");
            float peak = 0f;
            for (float t = 0f; t <= 0.5f; t += 0.01f) peak = Mathf.Max(peak, UiAnimation.PopScale(t, 0.5f));
            Assert.Greater(peak, 1f, "small overshoot");
            Assert.Less(peak, 1.1f);
            Assert.AreEqual(1f, UiAnimation.PopScale(0.2f, 0f), 0.001f, "zero duration shows it at once");
        }

        [Test]
        public void View_FillsTitleRowsMarksBarAndMedals()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type type = Type.GetType("SummaryCardView, Assembly-CSharp");
            Assert.IsNotNull(type, "SummaryCardView not found");
            var view = new GameObject("Hoja", typeof(RectTransform)).AddComponent(type);
            var title = Text("Titulo");
            var score = Text("Puntaje");
            var glyphText = Text("Glifos");
            var fuelText = Text("Combustible");
            var marks = Enumerable.Range(0, 8).Select(i => new GameObject("Marca" + i).AddComponent<Image>()).ToArray();
            var fill = new GameObject("Relleno", typeof(RectTransform)).GetComponent<RectTransform>();
            var medals = Enumerable.Range(0, 4).Select(i => new GameObject("Medalla" + i)).ToArray();
            var medalLabels = medals.Select(m => { var t = new GameObject("Texto").AddComponent<TextMeshProUGUI>(); t.transform.SetParent(m.transform); return (TMP_Text)t; }).ToArray();
            Set(view, "title", title); Set(view, "scoreText", score); Set(view, "glyphText", glyphText); Set(view, "fuelText", fuelText);
            Set(view, "glyphMarks", marks); Set(view, "fuelFill", fill); Set(view, "medals", medals); Set(view, "medalLabels", medalLabels);

            type.GetMethod("Show").Invoke(view, new object[] { 2, 85, 3, 8, 12.4f, new[] { "Coleccionista", "Administrador" } });

            Assert.AreEqual("Nivel 2 — Egipto", title.text);
            Assert.AreEqual("85%", score.text);
            Assert.AreEqual("3 / 8", glyphText.text);
            Assert.AreEqual("12 / 20", fuelText.text);
            Assert.AreEqual(0.62f, fill.anchorMax.x, 0.001f);
            Color lit = marks[0].color, dim = marks[7].color;
            Assert.AreEqual(3, marks.Count(m => m.color == lit), "one lit tablet per glyph");
            Assert.AreNotEqual(lit, dim);
            Assert.AreEqual(2, medals.Count(m => m.activeSelf), "one medallion per achievement");
            Assert.AreEqual("Coleccionista", medalLabels[0].text);
            Assert.AreEqual("Administrador", medalLabels[1].text);
            Assert.IsFalse(medals[2].activeSelf);
        }

        [TestCase("Nivel1_Mesopotamia", 1)]
        [TestCase("Nivel2_Egipto", 2)]
        [TestCase("Nivel3_Grecia", 3)]
        [TestCase("Nivel4_China", 4)]
        public void Level_SummaryCard_IsTheNewSheet(string sceneName, int level)
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Type narratorType = Type.GetType("LevelNarrator, Assembly-CSharp");
            var narrator = (Component)UnityEngine.Object.FindFirstObjectByType(narratorType);
            Component view = (Component)narratorType.GetField("summary").GetValue(narrator);
            Assert.IsNotNull(view, "narrator.summary");
            Type type = view.GetType();
            Assert.AreEqual(8, ((Image[])type.GetField("glyphMarks").GetValue(view)).Length, "8 tablet marks");
            Assert.AreEqual(4, ((GameObject[])type.GetField("medals").GetValue(view)).Length, "4 medallion slots");
            Assert.IsNotNull(type.GetField("fuelFill").GetValue(view));
            Assert.IsNotNull(type.GetField("group").GetValue(view), "CanvasGroup for the entrance fade");
            var title = (TMP_Text)type.GetField("title").GetValue(view);
            Assert.AreEqual("Metamorphous SDF", title.font.name);

            Transform sheet = view.transform;
            Assert.AreEqual("ui_parchment", sheet.GetComponent<Image>().sprite.name, "parchment sheet");
            var button = sheet.Find("BotonContinuar").GetComponent<Button>();
            Assert.AreEqual(1, button.onClick.GetPersistentEventCount());
            Assert.AreEqual("Continue", button.onClick.GetPersistentMethodName(0));
            Assert.AreEqual(0, sheet.GetComponentsInChildren<Text>(true).Length, "no legacy Text");

            var card = (GameObject)narratorType.GetField("summaryCard").GetValue(narrator);
            Assert.IsTrue(sheet.IsChildOf(card.transform), "the sheet lives inside the summary card");
            Assert.AreEqual(level, (int)narratorType.GetField("level").GetValue(narrator));
        }

        [Test]
        public void Narrator_Complete_ShowsTheSheet()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type narratorType = Type.GetType("LevelNarrator, Assembly-CSharp");
            var narrator = new GameObject("Narrador").AddComponent(narratorType);
            narratorType.GetField("level").SetValue(narrator, 3);
            var card = new GameObject("TarjetaResumen");
            card.SetActive(false);
            Type type = Type.GetType("SummaryCardView, Assembly-CSharp");
            var view = new GameObject("Hoja", typeof(RectTransform)).AddComponent(type);
            view.transform.SetParent(card.transform);
            var title = Text("Titulo");
            Set(view, "title", title);
            narratorType.GetField("summaryCard").SetValue(narrator, card);
            narratorType.GetField("summary").SetValue(narrator, view);

            narratorType.GetMethod("Complete", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(narrator, null);
            Assert.IsTrue(card.activeSelf);
            Assert.AreEqual("Nivel 3 — Grecia", title.text);
        }

        static TMP_Text Text(string name) => new GameObject(name).AddComponent<TextMeshProUGUI>();

        static void Set(Component c, string field, object value)
        {
            FieldInfo f = c.GetType().GetField(field);
            Assert.IsNotNull(f, c.GetType().Name + "." + field + " not found");
            f.SetValue(c, value);
        }
    }
}
