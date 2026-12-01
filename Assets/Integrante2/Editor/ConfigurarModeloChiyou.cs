using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Chiyou
// Prepara el modelo de Chiyou exportado desde Blender (Assets/Integrante2/Modelos/Chiyou):
// texturas del atlas, material Chiyou_Atlas (emision x3: ojos y brasas brillan con fuerza > 1 y el
// PNG la recorta), FBX con el clip "Idle" (8 s) y el Animator Controller. Las plumas y la cola ya
// traen las caras del reverso desde Blender: no hace falta material de dos caras.
// Las armas (lanza, hacha, espada) usan Chiyou_Armas: mismas texturas, sin mapa de emision, para
// que el anuncio de cada golpe las haga brillar (_EmissionColor desde AtaqueBase).
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Chiyou/unity/scripts/ del proyecto de Blender (chiyou_unity_*.py, 87k tris).
public static class ConfigurarModeloChiyou
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Chiyou";
    public const string RutaFbx = Carpeta + "/Chiyou.fbx";
    public const string RutaController = Carpeta + "/Chiyou.controller";

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Chiyou")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Chiyou", "Chiyou",
            new ConfigurarModelo.MaterialModelo("Chiyou_Atlas", emision: 3f),
            new ConfigurarModelo.MaterialModelo("Chiyou_Armas", emisionPorScript: true));
    }
}
