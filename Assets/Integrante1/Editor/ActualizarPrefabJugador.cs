using TMPro;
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

        bool skinned = AssignFolderSkin(root.GetComponent<ChipFolderUI>());

        if (added > 0 || skinned) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[ActualizarPrefabJugador] Componentes agregados: " + added);
    }

    // La carpeta de chips usa los mismos sprites y fuentes que el HUD y la pausa (Integrante 4).
    static bool AssignFolderSkin(ChipFolderUI folder)
    {
        const string art = "Assets/Integrante4/Art/";
        var so = new SerializedObject(folder);
        Assign<Sprite>(so, "panelSprite", art + "UI/ui_panel.png");
        Assign<Sprite>(so, "sheetSprite", art + "UI/ui_parchment.png");
        Assign<Sprite>(so, "slotSprite", art + "UI/ui_slot.png");
        Assign<TMP_FontAsset>(so, "bodyFont", art + "Fonts/Kenney Future SDF.asset");
        Assign<TMP_FontAsset>(so, "titleFont", art + "Fonts/Metamorphous SDF.asset");
        AssignIcons(so.FindProperty("icons"));
        return so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Medallones dibujados con tools/generar_iconos_chips.py.
    static void AssignIcons(SerializedProperty list)
    {
        string[] guids = AssetDatabase.FindAssets("chip_ t:Texture2D", new[] { "Assets/Integrante1/Art/Chips" });
        list.arraySize = guids.Length;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            list.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }

    static void Assign<T>(SerializedObject so, string field, string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) so.FindProperty(field).objectReferenceValue = asset;
        else Debug.LogWarning("[ActualizarPrefabJugador] No se encuentra " + path);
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
