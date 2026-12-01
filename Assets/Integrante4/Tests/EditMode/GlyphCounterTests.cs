using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD integracion S8: the end-of-level card counts the glyphs Integrante 1 reports (OnGlyphsChanged).
    // LevelNarrator and GameEvents live in Assembly-CSharp, so they are reached by reflection.
    public class GlyphCounterTests
    {
        [Test]
        public void LevelNarrator_CountsCollectedGlyphsWhileEnabled()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Type type = Type.GetType("LevelNarrator, Assembly-CSharp");
            Assert.IsNotNull(type, "LevelNarrator not found");
            Component narrator = new GameObject("LevelNarrator").AddComponent(type);
            FieldInfo collected = type.GetField("glyphsCollected");

            Call(narrator, "OnEnable");   // edit mode does not run OnEnable for plain MonoBehaviours
            try { Raise(3, 8); }
            finally { Call(narrator, "OnDisable"); }
            Assert.AreEqual(3, (int)collected.GetValue(narrator));

            Raise(5, 8);
            Assert.AreEqual(3, (int)collected.GetValue(narrator), "must stop listening in OnDisable");
        }

        static void Raise(int collected, int total) =>
            Type.GetType("GameEvents, Assembly-CSharp")
                .GetMethod("RaiseGlyphsChanged", BindingFlags.Static | BindingFlags.Public)
                .Invoke(null, new object[] { collected, total });

        static void Call(Component c, string method) =>
            c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(c, null);
    }
}
