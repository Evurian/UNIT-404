using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// UNIT-404 > Crear punto de control de prueba
// Agrega a la escena abierta una terminal igual a las del Integrante 4 (cubo 1x4x1, trigger, tag Checkpoint),
// 4 m a la derecha del jugador, para probar E, la carpeta de chips y la reaparicion.
public static class CrearPuntoDeControl
{
    [MenuItem("UNIT-404/Crear punto de control de prueba")]
    public static void Run()
    {
        var player = Object.FindFirstObjectByType<PlayerController>();
        Vector3 basePos = player != null ? player.transform.position : Vector3.zero;

        int n = GameObject.FindGameObjectsWithTag(Tags.Checkpoint).Length + 1;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Checkpoint_" + n;
        go.tag = Tags.Checkpoint;
        go.transform.position = basePos + new Vector3(4f * n, 1f, 0f);
        go.transform.localScale = new Vector3(1f, 4f, 1f);
        go.GetComponent<Collider>().isTrigger = true;

        Undo.RegisterCreatedObjectUndo(go, "Crear punto de control de prueba");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[CrearPuntoDeControl] " + go.name + " creado. Vuela dentro de el y pulsa E.");
    }
}
