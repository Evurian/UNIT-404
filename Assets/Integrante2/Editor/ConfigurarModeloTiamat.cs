using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Tiamat
// Prepara el modelo de Tiamat exportado desde Blender (Assets/Integrante2/Modelos/Tiamat):
// texturas, materiales Tiamat_Atlas y Tiamat_Atlas_DosCaras (membrana y aletas finas,
// Render Face = Both), FBX con el Idle (8 s), las animaciones de accion y blendshapes, y el
// Animator Controller.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Tiamat/unity/scripts/ del proyecto de Blender (tiamat_unity_*.py).
public static class ConfigurarModeloTiamat
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Tiamat";
    public const string RutaFbx = Carpeta + "/Tiamat.fbx";
    public const string RutaController = Carpeta + "/Tiamat.controller";

    // Linea de tiempo del FBX (Tiamat/unity/scripts/tiamat_unity_acciones.py). Cada accion dura lo
    // mismo que su ataque en Tiamat.cs: anuncio + golpe + castigo.
    public static readonly ConfigurarModelo.Clip[] Clips =
    {
        new ConfigurarModelo.Clip("Idle", 1, 192, bucle: true),
        new ConfigurarModelo.Clip("Chorro", 201, 288),
        new ConfigurarModelo.Clip("Coletazo", 301, 395),
        new ConfigurarModelo.Clip("Esferas", 401, 467),
        new ConfigurarModelo.Clip("Golpe", 481, 492),
        new ConfigurarModelo.Clip("Muerte", 501, 572),
        new ConfigurarModelo.Clip("Giro", 581, 616),     // se voltea hacia el jugador (AnimacionJefe)
    };

    // Ataque de Tiamat.cs -> clip.
    public static readonly AnimacionJefe.AnimacionAtaque[] Ataques =
    {
        new AnimacionJefe.AnimacionAtaque { ataque = "Chorro de agua", estado = "Chorro" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Coletazo", estado = "Coletazo" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Esferas de agua", estado = "Esferas" },
    };

    public const float DuracionMuerte = (572 - 501) / 24f;

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Tiamat")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Tiamat", "Tiamat", Clips,
            new ConfigurarModelo.MaterialModelo("Tiamat_Atlas"),
            new ConfigurarModelo.MaterialModelo("Tiamat_Atlas_DosCaras", dosCaras: true));
    }
}
