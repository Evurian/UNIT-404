using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Carpeta de chips (docs/PENDIENTES.md, Integrante 1): E la abre y cierra en los 8 niveles, con el estilo del HUD.
// Ejecutar: Window > General > Test Runner > EditMode > CarpetaChipsTests.
public class CarpetaChipsTests
{
    static readonly string[] Niveles =
    {
        "Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity", "Assets/Integrante4/Scenes/Nivel2_Egipto.unity",
        "Assets/Integrante4/Scenes/Nivel3_Grecia.unity", "Assets/Integrante4/Scenes/Nivel4_China.unity",
        "Assets/Integrante3/Niveles/Escenas/Nivel5_Mayas.unity", "Assets/Integrante3/Niveles/Escenas/Nivel6_Aztecas.unity",
        "Assets/Integrante3/Niveles/Escenas/Nivel7_Incas.unity", "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity",
    };

    [UnityTest]
    public IEnumerator AbreYCierra_EnElNivel([ValueSource(nameof(Niveles))] string nivel)
    {
        EditorSceneManager.OpenScene(nivel, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;

        var carpeta = Object.FindFirstObjectByType<ChipFolderUI>();
        Assert.IsNotNull(carpeta, "el jugador tiene carpeta");
        Assert.IsNotNull(carpeta.panelSprite, "panel del HUD");
        Assert.IsNotNull(carpeta.sheetSprite, "pergamino");
        Assert.IsNotNull(carpeta.slotSprite, "ranura");
        Assert.IsNotNull(carpeta.bodyFont, "fuente de texto");
        Assert.IsNotNull(carpeta.titleFont, "fuente de titulo");
        var nombres = System.Array.ConvertAll(carpeta.icons, i => i != null ? i.name : "");
        foreach (ChipId id in System.Enum.GetValues(typeof(ChipId)))
            CollectionAssert.Contains(nombres, "chip_" + (id == ChipId.Ninguno ? "Vacio" : id.ToString()));
        CollectionAssert.Contains(nombres, "chip_Aro");

        carpeta.Close();
        Time.timeScale = 1f;
        Assert.IsTrue(carpeta.TryOpen(), "abre lejos de una terminal");
        Assert.AreEqual(0f, Time.timeScale, "detiene el tiempo");
        Assert.IsNotNull(GameObject.Find("CarpetaDeChips"));
        carpeta.Close();
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsNull(GameObject.Find("CarpetaDeChips"));

        // Junto a un punto de control: E activa la terminal, que guarda y abre la carpeta.
        var respawn = carpeta.GetComponent<PlayerRespawn>();
        var terminal = GameObject.Find("Checkpoint_1").GetComponent<Collider>();
        respawn.EnterCheckpoint(terminal);
        Assert.IsFalse(carpeta.TryOpen(), "no la abre por fuera de la terminal");
        respawn.Activate(terminal);
        Assert.IsTrue(carpeta.IsOpen, "la terminal la abre");
        carpeta.Close();

        Time.timeScale = 0f;   // pausa
        Assert.IsFalse(carpeta.TryOpen(), "no abre en pausa");
        Time.timeScale = 1f;

        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CambiarDeRanura_NoReiniciaLaRecarga()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante1/Prefabs/UNIT-404.prefab");
        var robot = Object.Instantiate(prefab, new Vector3(0f, 200f, 0f), Quaternion.identity);
        yield return null;
        yield return null;

        var loadout = robot.GetComponent<ChipLoadout>();
        robot.GetComponent<ChipFolderUI>().Close();
        Time.timeScale = 1f;
        loadout.Equip(0, ChipId.Pulso);
        loadout.Equip(1, ChipId.Ninguno);
        Assert.IsTrue(loadout.TryUse(0));
        loadout.Equip(0, ChipId.Ninguno);
        loadout.Equip(1, ChipId.Pulso);
        Assert.Greater(loadout.CooldownRemaining(1), 0f, "la recarga sigue al chip");
        Assert.IsFalse(loadout.TryUse(1));

        Object.Destroy(robot);
        yield return new ExitPlayMode();
    }
}
