using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Apofis
// Prepara el modelo de Apophis exportado desde Blender (Assets/Integrante2/Modelos/Apofis):
// texturas del atlas, materiales Apophis_Atlas y Apophis_Atlas_Ojos (mismas texturas, emision x4:
// el ojo original brilla con fuerza > 1 y el PNG la recorta), FBX con el Idle (4 s) y las animaciones
// de accion, y el Animator Controller. Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Apophis/unity/scripts/ del proyecto de Blender (apophis_unity_*.py, 33,6k tris;
// las acciones en apophis_unity_acciones.py).
public static class ConfigurarModeloApofis
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Apofis";
    public const string RutaFbx = Carpeta + "/Apofis.fbx";
    public const string RutaController = Carpeta + "/Apofis.controller";

    // Linea de tiempo del FBX. Cada accion dura lo mismo que su ataque en Apofis.cs:
    // anuncio + golpe + castigo. Apofis nunca salta: las Ondas son olas de arena que levanta al
    // azotar el suelo, y en la Mordida el codigo lo desliza 3 m por el suelo.
    public static readonly ConfigurarModelo.Clip[] Clips =
    {
        new ConfigurarModelo.Clip("Idle", 1, 97, bucle: true),
        new ConfigurarModelo.Clip("Ondas", 101, 248),       // dos azotes (1 s y 3,27 s)
        new ConfigurarModelo.Clip("Mordida", 261, 362),     // se lanza en 0,8 s, muerde, vuelve reptando
        new ConfigurarModelo.Clip("Veneno", 371, 438),      // escupe en 0,8 s y 1,3 s
        new ConfigurarModelo.Clip("Arena", 451, 518),       // azota el suelo en 0,6 s y ruge al techo
        new ConfigurarModelo.Clip("Golpe", 531, 542),
        new ConfigurarModelo.Clip("Muerte", 551, 622),
        new ConfigurarModelo.Clip("Giro", 631, 666),        // se voltea hacia el jugador (AnimacionJefe)
    };

    // Ataque de Apofis.cs -> clip.
    public static readonly AnimacionJefe.AnimacionAtaque[] Ataques =
    {
        new AnimacionJefe.AnimacionAtaque { ataque = "Ondas por el suelo", estado = "Ondas" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Mordida", estado = "Mordida" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Veneno en arco", estado = "Veneno" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Arena del techo", estado = "Arena" },
    };

    public const float DuracionMuerte = (622 - 551) / 24f;

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Apofis")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Apofis", "Apophis", Clips,
            new ConfigurarModelo.MaterialModelo("Apophis_Atlas"),
            new ConfigurarModelo.MaterialModelo("Apophis_Atlas_Ojos", emision: 4f));
    }
}
