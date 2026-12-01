using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Probar jefe > Tiamat
// Pone el prefab del jefe en la escena de prueba (Test_Integrante2), en el sitio del jefe de prueba,
// apaga los demas jefes y conecta la PuertaArena. No guarda: al cerrar, elegir "No guardar"
// para que la escena del repositorio no cambie.
public static class ProbarJefeEnEscena
{
    const string RutaEscena = "Assets/Integrante2/Scenes/Test_Integrante2.unity";
    static readonly Vector3 Sitio = new Vector3(18f, 0f, 0f);   // x, z del jefe de prueba; y = apoyado en el suelo

    [MenuItem("UNIT-404/Integrante 2/Probar jefe/Tiamat")]
    public static void Tiamat() { Poner("Assets/Integrante2/Prefabs/Tiamat.prefab"); }

    [MenuItem("UNIT-404/Integrante 2/Probar jefe/Apofis")]
    public static void Apofis() { Poner("Assets/Integrante2/Prefabs/Apofis.prefab"); }

    // La escena de prueba es 2.5D; Cronos es de un nivel 3D, pero su pelea se puede probar igual.
    [MenuItem("UNIT-404/Integrante 2/Probar jefe/Cronos")]
    public static void Cronos() { Poner("Assets/Integrante2/Prefabs/Cronos.prefab"); }

    [MenuItem("UNIT-404/Integrante 2/Probar jefe/Chiyou")]
    public static void Chiyou() { Poner("Assets/Integrante2/Prefabs/Chiyou.prefab"); }

    public static GameObject Poner(string rutaPrefab)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        if (prefab == null)
        {
            Debug.LogError("[Integrante2] No existe " + rutaPrefab + ". Usa UNIT-404 > Integrante 2 > Crear prefabs de jefes.");
            return null;
        }

        if (EditorSceneManager.GetActiveScene().path != RutaEscena)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
        }

        // Apagar los jefes que haya (el de prueba y otros probados antes) y quitar copias del mismo prefab.
        foreach (JefeBase j in Object.FindObjectsByType<JefeBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (PrefabUtility.GetCorrespondingObjectFromSource(j.gameObject) == prefab) Object.DestroyImmediate(j.gameObject);
            else j.gameObject.SetActive(false);
        }

        var jefe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Collider c = jefe.GetComponent<Collider>();
        float base_ = c != null ? jefe.transform.position.y - c.bounds.min.y : 0f;   // apoyarlo en el suelo (y = 0)
        jefe.transform.position = new Vector3(Sitio.x, base_, Sitio.z);

        foreach (PuertaArena p in Object.FindObjectsByType<PuertaArena>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(p, "Conectar puerta");
            p.jefe = jefe.GetComponent<JefeBase>();
        }

        Undo.RegisterCreatedObjectUndo(jefe, "Probar jefe");
        Selection.activeGameObject = jefe;
        EditorSceneManager.MarkSceneDirty(jefe.scene);
        Debug.Log("[Integrante2] " + jefe.name + " listo en la escena de prueba. Dale Play y cruza la franja amarilla (o pulsa B). " +
                  "Al cerrar, elige 'No guardar' para no cambiar la escena del repositorio.");
        return jefe;
    }
}
