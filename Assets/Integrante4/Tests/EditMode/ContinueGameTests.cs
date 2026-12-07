using System;
using System.Reflection;
using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Unit404.Integrante4.Tests
{
    // ODD integracion S5d: Inicio "Jugar" starts a new game (SaveSystem.NewGame) and "Continuar", shown only
    // with saved progress (SaveSystem.HasProgress), opens SaveSystem.NextLevel.
    public class ContinueGameTests
    {
        // Integrante 1's SaveSystem key for the last completed level (HasProgress reads it).
        const string LastLevelKey = "u404.ultimoNivel";

        [TestCase(1, "Nivel1_Mesopotamia")]
        [TestCase(3, "Nivel3_Grecia")]
        [TestCase(4, "Nivel4_China")]
        [TestCase(5, "Nivel5_Mayas")]
        [TestCase(8, "Nivel8_Archivo")]
        [TestCase(9, "Despedida")]   // a level past the last one goes on to what follows the story levels
        public void ContinueScene_OpensTheLevelOrWhatFollowsTheLastOne(int nextLevel, string expected)
        {
            Assert.AreEqual(expected, SceneFlow.ContinueScene(nextLevel));
        }

        [Test]
        public void Inicio_WiresPlayContinueAndTheContinueButton()
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Inicio.unity");
            var play = GameObject.Find("BotonJugar").GetComponent<Button>();
            var resume = GameObject.Find("BotonContinuar").GetComponent<Button>();
            Assert.AreEqual("Play", play.onClick.GetPersistentMethodName(0));
            Assert.AreEqual("Continue", resume.onClick.GetPersistentMethodName(0));
            Component menu = resume.onClick.GetPersistentTarget(0) as Component;
            Assert.IsNotNull(menu);
            Assert.AreSame(resume.gameObject, menu.GetType().GetField("continueButton").GetValue(menu));
        }

        [TestCase(0, false)]
        [TestCase(2, true)]
        public void StartMenu_ShowsContinueOnlyWithProgress(int lastLevel, bool visible)
        {
            bool had = PlayerPrefs.HasKey(LastLevelKey);
            int saved = PlayerPrefs.GetInt(LastLevelKey, 0);
            try
            {
                PlayerPrefs.SetInt(LastLevelKey, lastLevel);
                var button = new GameObject("BotonContinuar");
                Component menu = new GameObject("StartMenu").AddComponent(Type.GetType("StartMenu, Assembly-CSharp"));
                menu.GetType().GetField("continueButton").SetValue(menu, button);
                menu.GetType().GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(menu, null);
                Assert.AreEqual(visible, button.activeSelf);
            }
            finally
            {
                if (had) PlayerPrefs.SetInt(LastLevelKey, saved); else PlayerPrefs.DeleteKey(LastLevelKey);
            }
        }
    }
}
