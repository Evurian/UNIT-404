using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Apofis
// Prepara el modelo de Apophis exportado desde Blender (Assets/Integrante2/Modelos/Apofis):
// texturas del atlas, materiales Apophis_Atlas y Apophis_Atlas_Ojos (mismas texturas, emision x4:
// el ojo original brilla con fuerza > 1 y el PNG la recorta), FBX con el clip "Idle" (4 s) y el
// Animator Controller. Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Apophis/unity/scripts/ del proyecto de Blender (apophis_unity_*.py, 33,6k tris).
public static class ConfigurarModeloApofis
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Apofis";
    public const string RutaFbx = Carpeta + "/Apofis.fbx";
    public const string RutaController = Carpeta + "/Apofis.controller";

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Apofis")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Apofis", "Apophis",
            new ConfigurarModelo.MaterialModelo("Apophis_Atlas"),
            new ConfigurarModelo.MaterialModelo("Apophis_Atlas_Ojos", emision: 4f));
    }
}
