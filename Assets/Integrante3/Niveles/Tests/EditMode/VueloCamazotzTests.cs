using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Vuelo de Camazotz (MEJORAS_JEFES.md 1, fase 1, animación): el FBX trae el planeo y los dos virajes en bucle y su
    /// controlador tiene un estado para cada uno (JefeCamazotz los usa al rodear al robot y al remontar).
    /// </summary>
    public class VueloCamazotzTests
    {
        const string Fbx = "Assets/Integrante3/Jefes/Camazotz/Modelos/Camazotz.fbx";
        const string Controlador = "Assets/Integrante3/Jefes/Camazotz/Animacion/AC_Camazotz.controller";

        [TestCase("CMZ_Planeo")]
        [TestCase("CMZ_Giro_Izq")]
        [TestCase("CMZ_Giro_Der")]
        [TestCase("CMZ_Vuelo_Idle")]
        public void Camazotz_TieneElClipDeVueloEnBucleYSuEstado(string clip)
        {
            var c = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().FirstOrDefault(x => x.name == clip);
            Assert.IsNotNull(c, clip + " no está en el FBX");
            Assert.IsTrue(c.isLooping, clip + " tiene que ir en bucle");
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controlador);
            var estado = ac.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == clip);
            Assert.IsNotNull(estado, "el controlador no tiene el estado " + clip);
            Assert.AreEqual(c, estado.motion);
        }
    }
}
