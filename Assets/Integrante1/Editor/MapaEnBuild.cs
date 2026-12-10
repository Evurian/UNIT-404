using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Fase 4: activa o quita la escena Mapa en la lista de escenas del build.
// Con Mapa activo, PuenteMapa conecta "Continuar" y las rejugadas con el Mapa; sin el, el juego queda como antes.
// Ojo: el test de Integrante 4 BuildSettings_StartAtInicioAndHoldEveryFlowSceneInOrder exige que la lista activa
// sea exactamente SceneFlow.BuildOrder, y su menu "Conectar escenas" vuelve a desactivar Mapa. Hasta que el grupo
// acuerde anadir Mapa a SceneFlow, esto sirve para probar el flujo y se puede quitar con el segundo menu.
public static class MapaEnBuild
{
    [MenuItem("UNIT-404/Mapa: activar en el build")]
    public static void Enable() => Set(true);

    [MenuItem("UNIT-404/Mapa: quitar del build")]
    public static void Disable() => Set(false);

    static void Set(bool enabled)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ConstruirMapa.ScenePath);
        if (enabled)
        {
            if (!System.IO.File.Exists(ConstruirMapa.ScenePath))
            {
                Debug.LogWarning("[MapaEnBuild] Falta " + ConstruirMapa.ScenePath + ": usa primero UNIT-404 > Construir escena Mapa.");
                return;
            }
            // Justo despues de Inicio (posicion 0), que abre el juego.
            scenes.Insert(Mathf.Min(1, scenes.Count), new EditorBuildSettingsScene(ConstruirMapa.ScenePath, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("[MapaEnBuild] Mapa " + (enabled ? "activado en" : "quitado de") + " la lista de escenas del build.");
    }
}
