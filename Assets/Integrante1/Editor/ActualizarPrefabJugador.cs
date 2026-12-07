using UnityEditor;
using UnityEngine;

// Agrega al prefab de UNIT-404 los componentes de la semana 13 (chips, objetivo, puntos de control, progreso, logros).
public static class ActualizarPrefabJugador
{
    const string PrefabPath = "Assets/Integrante1/Prefabs/UNIT-404.prefab";

    [MenuItem("UNIT-404/Actualizar prefab del jugador")]
    public static void Run()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError("No se encuentra el prefab en " + PrefabPath);
            return;
        }

        int added = 0;
        added += Ensure<ChipLoadout>(root);
        added += Ensure<ChipAbilities>(root);
        added += Ensure<TargetLock>(root);
        added += Ensure<PlayerRespawn>(root);
        added += Ensure<PlayerProgress>(root);
        added += Ensure<ChipFolderUI>(root);
        added += Ensure<AchievementTracker>(root);

        if (added > 0) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[ActualizarPrefabJugador] Componentes agregados: " + added);
    }

    static int Ensure<T>(GameObject go) where T : Component
    {
        if (go.GetComponent<T>() != null) return 0;
        go.AddComponent<T>();
        return 1;
    }

    [MenuItem("UNIT-404/Borrar progreso guardado")]
    public static void BorrarProgreso()
    {
        SaveSystem.NewGame();
        Debug.Log("Progreso de UNIT-404 borrado (PlayerPrefs u404.*).");
    }
}
