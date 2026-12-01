using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Tiamat
// Prepara el modelo de Tiamat exportado desde Blender (Assets/Integrante2/Modelos/Tiamat):
// texturas, materiales Tiamat_Atlas y Tiamat_Atlas_DosCaras (membrana y aletas finas,
// Render Face = Both), FBX con el clip "Idle" (8 s) y blendshapes, y el Animator Controller.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Tiamat/unity/scripts/ del proyecto de Blender (tiamat_unity_*.py).
public static class ConfigurarModeloTiamat
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Tiamat";
    public const string RutaFbx = Carpeta + "/Tiamat.fbx";
    public const string RutaController = Carpeta + "/Tiamat.controller";

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Tiamat")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Tiamat", "Tiamat",
            new ConfigurarModelo.MaterialModelo("Tiamat_Atlas"),
            new ConfigurarModelo.MaterialModelo("Tiamat_Atlas_DosCaras", dosCaras: true));
    }
}
