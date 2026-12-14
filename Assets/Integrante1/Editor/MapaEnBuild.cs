using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Fase 4: activa o quita la escena Mapa en la lista de escenas del build.
// Con Mapa activo, PuenteMapa conecta "Continuar" y las rejugadas con el Mapa; sin el, el juego queda como antes.
// Mapa ya esta en SceneFlow.BuildOrder, asi que "Conectar escenas" (Integrante 4) lo deja activado. Quitarlo con
// el segundo menu sirve solo para probar el juego sin el (la prueba BuildSettings_... fallaria mientras tanto).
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
