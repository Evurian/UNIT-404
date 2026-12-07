using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Cronos
// Prepara el modelo de Cronus exportado desde Blender (Assets/Integrante2/Modelos/Cronos):
// texturas del atlas, materiales Cronus_Atlas (emision x3: ojos, fisuras doradas y chispas brillan
// con fuerza > 1 y el PNG la recorta) y Cronus_Arena_Atlas (crin y cola de arena: transparente con el
// alfa del BaseMap; ya traen las caras del reverso desde Blender), FBX con sus clips (idle de 8 s y
// acciones) y el Animator Controller. El reloj de arena del pecho (Cronus_Reloj) lo pinta Cronos.cs: el prefab le
// pone un material sin luz.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Cronus/unity/scripts/ del proyecto de Blender (cronus_unity_*.py, 66k tris).
public static class ConfigurarModeloCronos
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Cronos";
    public const string RutaFbx = Carpeta + "/Cronos.fbx";
    public const string RutaController = Carpeta + "/Cronos.controller";

    // Linea de tiempo del FBX (Cronus/unity/scripts/cronus_unity_acciones.py). Cada clip dura lo mismo
    // que su ataque en Cronos.cs: anuncio + golpe + castigo.
    public static readonly ConfigurarModelo.Clip[] Clips =
    {
        new ConfigurarModelo.Clip("Idle", 1, 193, bucle: true),
        new ConfigurarModelo.Clip("Coz", 201, 313),        // se encabrita, cae (f 24: sale la arena), jadea 2 s
        new ConfigurarModelo.Clip("Columnas", 321, 386),   // 3 pisotones (f 22, 36, 50), una columna cada uno
        new ConfigurarModelo.Clip("Zonas", 391, 423),      // medio encabritado, relincha al cielo
        new ConfigurarModelo.Clip("Golpe", 431, 443),
        new ConfigurarModelo.Clip("Muerte", 451, 523),
        new ConfigurarModelo.Clip("Giro", 531, 567),       // se voltea hacia el jugador (AnimacionJefe)
        new ConfigurarModelo.Clip("Caminar", 571, 603, bucle: true),   // nivel 3D: va hacia el jugador (PersecucionJefe)
    };

    // Ataque de Cronos.cs -> clip (el eco repite el golpe sin volver a animarlo).
    public static readonly AnimacionJefe.AnimacionAtaque[] Ataques =
    {
        new AnimacionJefe.AnimacionAtaque { ataque = "Coz de arena", estado = "Coz" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Coz de arena con eco", estado = "Coz" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Columnas", estado = "Columnas" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Columnas con eco", estado = "Columnas" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Zonas de tiempo", estado = "Zonas" },
    };

    public const float DuracionMuerte = (523 - 451) / 24f;

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Cronos")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Cronos", "Cronus", Clips,
            new ConfigurarModelo.MaterialModelo("Cronus_Atlas", emision: 3f),
            new ConfigurarModelo.MaterialModelo("Cronus_Arena_Atlas", transparente: true));
    }
}
