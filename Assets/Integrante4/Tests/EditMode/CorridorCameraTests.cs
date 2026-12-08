using NUnit.Framework;
using Unit404.Integrante4.Core;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante4.Tests
{
    // ODD arte-hud S17 / T23: "al inicio nos aparece el muro o cuando volteamos este nos tapa". Along the walled corridor
    // of level 4 the camera stays inside the walls; outside the corridor (or above the walls) it is left as it is.
    public class CorridorCameraTests
    {
        const float XMin = -56f, XMax = 40f, Half = 3.9f, WallTop = 13f;

        [Test]
        public void InsideTheCorridor_ACameraBehindTheWall_IsPulledBackBetweenTheWalls()
        {
            Assert.AreEqual(Half, CorridorCameraMath.ConstrainZ(10f, 4f, 9.5f, XMin, XMax, Half, WallTop), 1e-4f);
            Assert.AreEqual(-Half, CorridorCameraMath.ConstrainZ(10f, 4f, -16f, XMin, XMax, Half, WallTop), 1e-4f);
        }

        [Test]
        public void InsideTheCorridor_ACameraBetweenTheWalls_DoesNotMove()
        {
            Assert.AreEqual(1.2f, CorridorCameraMath.ConstrainZ(10f, 4f, 1.2f, XMin, XMax, Half, WallTop), 1e-4f);
        }

        [Test]
        public void OutsideTheCorridorOrAboveTheWalls_TheCameraBehavesAsToday()
        {
            Assert.AreEqual(9.5f, CorridorCameraMath.ConstrainZ(60f, 4f, 9.5f, XMin, XMax, Half, WallTop), 1e-4f, "past the corridor");
            Assert.AreEqual(9.5f, CorridorCameraMath.ConstrainZ(10f, 20f, 9.5f, XMin, XMax, Half, WallTop), 1e-4f, "above the walls");
        }

        [Test]
        public void Level4_MainCamera_GuardsTheWalledCorridor()
        {
            EditorSceneManager.OpenScene("Assets/Integrante4/Scenes/Nivel4_China.unity");
            var guard = Camera.main.GetComponent("CorridorCameraGuard");
            Assert.IsNotNull(guard, "level 4 camera keeps out of the corridor walls");
            var type = guard.GetType();
            float xMax = (float)type.GetField("xMax").GetValue(guard), half = (float)type.GetField("halfWidth").GetValue(guard);
            float inner = Mathf.Abs(GameObject.Find("Ladera_Der").GetComponent<Collider>().bounds.min.z);
            Assert.That(xMax, Is.GreaterThanOrEqualTo(GameObject.Find("Ladera_Der").GetComponent<Collider>().bounds.max.x), "covers the whole walled pass");
            Assert.That(half, Is.LessThan(inner), "keeps the camera inside the inner face of the walls");
            Assert.That(Mathf.Abs(Camera.main.transform.position.z), Is.LessThanOrEqualTo(half), "the first frame starts between the walls, not behind one");
        }
    }
}
