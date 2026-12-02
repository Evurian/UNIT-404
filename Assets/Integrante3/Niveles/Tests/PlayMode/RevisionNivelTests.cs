using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// La herramienta de revisión aparece sola en una escena con jefe, mete al robot en la arena, congela al robot
    /// con la cámara libre y hace pasar al jefe por sus 3 fases hasta derrotarlo.
    /// </summary>
    public class RevisionNivelTests
    {
        static readonly System.Type Revision = System.Type.GetType("Unit404.Integrante3.RevisionNivel, Assembly-CSharp");
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator Revision_LlevaAlJefePorSusTresFases()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            Assert.IsNotNull(Revision, "no existe RevisionNivel");
            var rev = Object.FindFirstObjectByType(Revision);
            Assert.IsNotNull(rev, "la herramienta no apareció en la escena del jefe");
            yield return null;                                       // que corra su Start

            var jugador = GameObject.FindWithTag("Player");
            var jefe = GameObject.FindWithTag("Jefe").GetComponent(Base);

            Revision.GetMethod("CamaraLibre", Privado).Invoke(rev, new object[] { true });
            Assert.IsTrue(jugador.GetComponent<Rigidbody>().isKinematic, "con la cámara libre el robot queda congelado");
            Assert.IsFalse(((Behaviour)Camera.main.GetComponent("CameraFollow")).enabled, "la cámara deja de seguir al robot");
            foreach (var col in jugador.GetComponentsInChildren<Collider>()) col.enabled = false;   // que los golpes no lo hagan reaparecer

            Revision.GetMethod("RobotALaArena", Privado).Invoke(rev, null);
            for (int f = 0; f < 120 && !(bool)Base.GetProperty("Activo").GetValue(jefe); f++) yield return null;
            Assert.IsTrue((bool)Base.GetProperty("Activo").GetValue(jefe), "el jefe no arrancó con el robot en la arena");

            var siguiente = Revision.GetMethod("SiguienteFase", Privado);
            siguiente.Invoke(rev, null);
            Assert.AreEqual(2, (int)Base.GetProperty("Fase").GetValue(jefe));
            yield return new WaitForSeconds(1f);
            siguiente.Invoke(rev, null);
            Assert.AreEqual(3, (int)Base.GetProperty("Fase").GetValue(jefe));
            yield return new WaitForSeconds(1f);
            siguiente.Invoke(rev, null);
            Assert.IsTrue((bool)Base.GetProperty("Derrotado").GetValue(jefe));

            Revision.GetMethod("CamaraLibre", Privado).Invoke(rev, new object[] { false });
            Assert.IsTrue(((Behaviour)Camera.main.GetComponent("CameraFollow")).enabled);
        }
    }
}
