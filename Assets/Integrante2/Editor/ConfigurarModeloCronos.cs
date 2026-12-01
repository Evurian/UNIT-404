using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Cronos
// Prepara el modelo de Cronus exportado desde Blender (Assets/Integrante2/Modelos/Cronos):
// texturas del atlas, materiales Cronus_Atlas (emision x3: ojos, fisuras doradas y chispas brillan
// con fuerza > 1 y el PNG la recorta) y Cronus_Arena_Atlas (crin y cola de arena: transparente con el
// alfa del BaseMap; ya traen las caras del reverso desde Blender), FBX con el clip "Idle" (8 s) y el
// Animator Controller. El reloj de arena del pecho (Cronus_Reloj) lo pinta Cronos.cs: el prefab le
// pone un material sin luz.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Cronus/unity/scripts/ del proyecto de Blender (cronus_unity_*.py, 66k tris).
public static class ConfigurarModeloCronos
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Cronos";
    public const string RutaFbx = Carpeta + "/Cronos.fbx";
    public const string RutaController = Carpeta + "/Cronos.controller";

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Cronos")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Cronos", "Cronus",
            new ConfigurarModelo.MaterialModelo("Cronus_Atlas", emision: 3f),
            new ConfigurarModelo.MaterialModelo("Cronus_Arena_Atlas", transparente: true));
    }
}
