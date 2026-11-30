using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>El jefe de cada arena trae su comportamiento (JefeBase) y su controlador de animación.</summary>
    public class JefesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";

        // nivel -> clase del jefe (se amplía con cada jefe que recibe su lógica)
        static readonly object[] Jefes =
        {
            new object[] { "Nivel5_Mayas", "JefeCamazotz" },
            new object[] { "Nivel6_Aztecas", "JefeTezcatlipoca" },
            new object[] { "Nivel7_Incas", "JefeSupay" },
            new object[] { "Nivel8_Archivo", "JefeOlvido" },
        };

        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");

        [TestCaseSource(nameof(Jefes))]
        public void Jefe_TieneComportamientoYAnimador(string nivel, string clase)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var jefe = GameObject.FindGameObjectWithTag("Jefe");
            Assert.IsNotNull(jefe);
            var c = jefe.GetComponent(Base);
            Assert.IsNotNull(c, "falta el comportamiento del jefe");
            Assert.AreEqual(clase, c.GetType().Name);
            var anim = jefe.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim);
            Assert.IsNotNull(anim.runtimeAnimatorController, "el Animator necesita su controlador");
            Assert.IsFalse(anim.applyRootMotion);
        }
    }
}
