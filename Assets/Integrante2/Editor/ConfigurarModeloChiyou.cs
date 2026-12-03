using UnityEditor;

// Menu: UNIT-404 > Integrante 2 > Configurar modelo > Chiyou
// Prepara el modelo de Chiyou exportado desde Blender (Assets/Integrante2/Modelos/Chiyou):
// texturas del atlas, material Chiyou_Atlas (emision x3: ojos y brasas brillan con fuerza > 1 y el
// PNG la recorta), FBX con el clip "Idle" (8 s) y el Animator Controller. Las plumas y la cola ya
// traen las caras del reverso desde Blender: no hace falta material de dos caras.
// Su unica arma, el hacha (Chiyou_Arma_Hacha; modelo "Fantasy_Axe" de TurboSquid, gratis), usa
// Chiyou_Hacha: texturas propias (Texturas/Hacha_*), sin mapa de emision, para que el anuncio de cada
// golpe la haga brillar (_EmissionColor desde AtaqueBase). Hasta 2026-12-02 tenia lanza, hacha y espada.
// Despues, "Crear prefabs de jefes" pone el modelo dentro del prefab.
// Origen del modelo: Chiyou/unity/scripts/ del proyecto de Blender (chiyou_unity_*.py, 87k tris).
public static class ConfigurarModeloChiyou
{
    public const string Carpeta = "Assets/Integrante2/Modelos/Chiyou";
    public const string RutaFbx = Carpeta + "/Chiyou.fbx";
    public const string RutaController = Carpeta + "/Chiyou.controller";

    // Linea de tiempo del FBX (Chiyou/unity/scripts/chiyou_unity_acciones.py). Cada golpe del hacha
    // dura lo mismo que en Chiyou.cs (fase 1): anuncio + golpe; los golpes van dentro de combinaciones
    // y AnimacionJefe anima cada uno (AtaqueCombinacion.GolpeEnCurso).
    public static readonly ConfigurarModelo.Clip[] Clips =
    {
        new ConfigurarModelo.Clip("Idle", 1, 193, bucle: true),
        new ConfigurarModelo.Clip("Embestida", 201, 259),   // hacha al hombro, carga 10 m a 14 m/s, vuelve
        new ConfigurarModelo.Clip("Hachazo", 261, 304),     // hacha en alto, golpe al suelo en 1,2 s
        new ConfigurarModelo.Clip("Tajo", 311, 346),        // barrido horizontal en 0,6 s
        new ConfigurarModelo.Clip("Golpe", 351, 362),
        new ConfigurarModelo.Clip("Muerte", 371, 442),
        new ConfigurarModelo.Clip("Giro", 451, 486),        // se voltea hacia el jugador (AnimacionJefe)
        new ConfigurarModelo.Clip("Caminar", 491, 519, bucle: true),   // nivel 3D: va hacia el jugador (PersecucionJefe)
        new ConfigurarModelo.Clip("Quebrado", 531, 634),    // postura rota: de rodillas con el hacha clavada, jadea y se levanta
    };

    // Golpe de Chiyou.cs -> clip.
    public static readonly AnimacionJefe.AnimacionAtaque[] Ataques =
    {
        new AnimacionJefe.AnimacionAtaque { ataque = "Embestida", estado = "Embestida" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Hachazo", estado = "Hachazo" },
        new AnimacionJefe.AnimacionAtaque { ataque = "Tajo", estado = "Tajo" },
    };

    public const float DuracionMuerte = (442 - 371) / 24f;
    public const float DuracionQuebrado = (634 - 531) / 24f;   // = Chiyou.tiempoQuebrado

    // Velocidad a la que los pies del ciclo Caminar no patinan (chiyou_unity_acciones.py: 2 x 1,5 m por
    // 0,6 x 28 cuadros en Blender = 4,29 m/s, por la escala del modelo en Unity, 0,567).
    public const float VelocidadCaminar = 2.43f;

    [MenuItem("UNIT-404/Integrante 2/Configurar modelo/Chiyou")]
    public static void Configurar()
    {
        ConfigurarModelo.Configurar(Carpeta, "Chiyou", "Chiyou", Clips,
            new ConfigurarModelo.MaterialModelo("Chiyou_Atlas", emision: 3f),
            new ConfigurarModelo.MaterialModelo("Chiyou_Hacha", emisionPorScript: true, prefijoTexturas: "Hacha"));
    }
}
