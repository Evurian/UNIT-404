using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Control del robot en 3D (PlayerController del Integrante 1, docs/PENDIENTES-INTEGRANTE1.md): al
// soltar las teclas vuelve a la vertical aunque lo hayan volteado, y la camara (CameraFollow) no salta
// cuando el robot se inclina.
// Ejecutar: Window > General > Test Runner > EditMode > ControlRobot3DTests.
public class ControlRobot3DTests
{
    const string RutaPrefab = "Assets/Integrante1/Prefabs/UNIT-404.prefab";
    GameObject robot, ajustes, camara;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        ajustes = new GameObject("LevelSettingsPrueba");
        ajustes.AddComponent<LevelSettings>().mode = FlightMode.Mode3D;
        robot = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), new Vector3(0f, 200f, 0f), Quaternion.identity);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        foreach (GameObject g in new[] { robot, ajustes, camara }) if (g != null) Object.Destroy(g);
        yield return null;
        yield return new ExitPlayMode();
    }

    static IEnumerator Segundos(float s)
    {
        float fin = Time.time + s;
        while (Time.time < fin) yield return new WaitForFixedUpdate();
    }

    [UnityTest]
    public IEnumerator SinTeclas_VuelveALaVerticalTrasUnGolpe([Values(60f, 120f, 179f)] float inclinacion)
    {
        var rb = robot.GetComponent<Rigidbody>();
        rb.rotation = Quaternion.Euler(inclinacion, 35f, 40f);
        rb.angularVelocity = new Vector3(4f, 2f, -5f);
        yield return Segundos(3f);
        Assert.Less(Vector3.Angle(robot.transform.up, Vector3.up), 4f, "queda derecho");
        Assert.Less(rb.angularVelocity.magnitude, 0.3f, "y deja de girar");
    }

    [UnityTest]
    public IEnumerator Camara_NoSaltaAlInclinarse()
    {
        camara = new GameObject("CamaraPrueba");
        var cf = camara.AddComponent<CameraFollow>();
        cf.target = robot.transform;
        var rb = robot.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        yield return Segundos(1f);
        float yaw0 = camara.transform.eulerAngles.y;
        float peor = 0f;
        for (int i = 0; i < 60; i++)
        {
            // cabeceo fuerte adelante y atras, sin cambiar el rumbo (antes, pasado de 90 grados, saltaba 180)
            float pitch = Mathf.Sin(i * 0.2f) * 110f;
            robot.transform.rotation = Quaternion.Euler(0f, 0f, 0f) * Quaternion.AngleAxis(pitch, Vector3.right);
            yield return null;
            peor = Mathf.Max(peor, Mathf.Abs(Mathf.DeltaAngle(yaw0, camara.transform.eulerAngles.y)));
        }
        Assert.Less(peor, 30f, "la camara no da media vuelta");
    }
}
