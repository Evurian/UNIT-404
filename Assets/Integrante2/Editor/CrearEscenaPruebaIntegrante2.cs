using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: UNIT-404 > Integrante 2 > Crear escena de prueba
// Arma Assets/Integrante2/Scenes/Test_Integrante2.unity en 2.5D con:
//   - el jugador (prefab del Integrante 1 si existe; si no, un cubo con sus scripts),
//   - un Observador con su cono de vision,
//   - una arena con un jefe de prueba de 2 fases que usa los 3 ataques base.
public static class CrearEscenaPruebaIntegrante2
{
    const string CarpetaEscenas = "Assets/Integrante2/Scenes";
    const string RutaEscena = CarpetaEscenas + "/Test_Integrante2.unity";
    const string PrefabJugador = "Assets/Integrante1/Prefabs/UNIT-404.prefab";
    const string CarpetaAudio = "Assets/Integrante1/Audio/";

    [MenuItem("UNIT-404/Integrante 2/Crear escena de prueba")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(RutaEscena) &&
            !EditorUtility.DisplayDialog("Escena de prueba", "Ya existe " + RutaEscena + ". ¿Reemplazarla?", "Reemplazar", "Cancelar"))
            return;

        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Modo 2.5D, como Tiamat y Apofis
        var ajustes = new GameObject("LevelSettings").AddComponent<LevelSettings>();
        ajustes.mode = FlightMode.Mode2_5D;

        // Escenario en bloques grises
        var entorno = new GameObject("Entorno").transform;
        Bloque("Suelo", new Vector3(0f, -0.5f, 0f), new Vector3(64f, 1f, 4f), entorno);
        Bloque("Techo", new Vector3(0f, 20.5f, 0f), new Vector3(64f, 1f, 4f), entorno);
        Bloque("Pared izquierda", new Vector3(-32f, 10f, 0f), new Vector3(1f, 20f, 4f), entorno);
        Bloque("Pared derecha", new Vector3(32f, 10f, 0f), new Vector3(1f, 20f, 4f), entorno);
        Bloque("Muro (para esconderse)", new Vector3(-18f, 1.5f, 0f), new Vector3(1f, 3f, 4f), entorno);

        GameObject jugador = CrearJugador(new Vector3(-27f, 1f, 0f));

        // Camara que sigue al jugador
        GameObject cam = GameObject.FindGameObjectWithTag("MainCamera");
        if (cam != null)
        {
            var seguir = cam.AddComponent<CameraFollow>();
            seguir.target = jugador.transform;
            cam.transform.position = jugador.transform.position + seguir.offset2D;
        }

        CrearObservador(new Vector3(-12f, 1f, 0f));
        JefeBase jefe = CrearJefe(new Vector3(18f, 1.5f, 0f));

        // Puerta de la arena
        var puerta = new GameObject("PuertaArena");
        puerta.transform.position = new Vector3(2f, 10f, 0f);
        var caja = puerta.AddComponent<BoxCollider>();
        caja.isTrigger = true;
        caja.size = new Vector3(1f, 20f, 4f);
        puerta.AddComponent<PuertaArena>().jefe = jefe;

        // HUDs de prueba
        var hud = new GameObject("HUD de prueba");
        hud.AddComponent<DebugHud>();              // vidas, puntaje y combustible (Integrante 1)
        hud.AddComponent<HudPruebaIntegrante2>();  // anomalia y jefe

        if (!AssetDatabase.IsValidFolder(CarpetaEscenas))
            AssetDatabase.CreateFolder("Assets/Integrante2", "Scenes");
        EditorSceneManager.SaveScene(escena, RutaEscena);
        Debug.Log("[Integrante2] Escena creada: " + RutaEscena + ". Dale Play: vuela a la derecha, pasa al Observador y cruza la puerta de la arena.");
    }

    static GameObject Bloque(string nombre, Vector3 pos, Vector3 tamano, Transform padre)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre);
        go.transform.position = pos;
        go.transform.localScale = tamano;
        PonerCapa(go, "Entorno");
        return go;
    }

    static GameObject CrearJugador(Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabJugador);
        if (prefab != null)
        {
            var robot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            robot.transform.position = pos;
            return robot;
        }

        // Sustituto: cubo con los scripts del Integrante 1
        var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = "Jugador (cubo de prueba)";
        cubo.tag = Tags.Player;
        PonerCapa(cubo, "Player");
        cubo.transform.position = pos;
        cubo.AddComponent<Rigidbody>();
        cubo.AddComponent<AudioSource>().playOnAwake = false;
        var sfx = cubo.AddComponent<SfxPlayer>();
        sfx.recarga = AssetDatabase.LoadAssetAtPath<AudioClip>(CarpetaAudio + "recarga.wav");
        sfx.impulso = AssetDatabase.LoadAssetAtPath<AudioClip>(CarpetaAudio + "impulso.wav");
        sfx.dano = AssetDatabase.LoadAssetAtPath<AudioClip>(CarpetaAudio + "dano.wav");
        sfx.victoria = AssetDatabase.LoadAssetAtPath<AudioClip>(CarpetaAudio + "victoria.wav");
        cubo.AddComponent<PlayerHealth>();
        cubo.AddComponent<FuelSystem>();
        cubo.AddComponent<PlayerController>();
        cubo.AddComponent<PlayerCollisions>();
        return cubo;
    }

    static void CrearObservador(Vector3 pos)
    {
        // Cuerpo del guardia
        var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cuerpo.name = "Observador (guardia de prueba)";
        cuerpo.transform.position = pos;
        PonerCapa(cuerpo, "Enemigo");

        // Vision: mira hacia la izquierda, por donde llega el jugador
        var vision = new GameObject("Vision");
        vision.tag = Tags.Observador;
        vision.transform.SetParent(cuerpo.transform, false);
        vision.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        vision.transform.rotation = Quaternion.LookRotation(Vector3.left);
        vision.AddComponent<SphereCollider>().isTrigger = true;
        var obs = vision.AddComponent<Observador>();
        obs.alcance = 7f;
        obs.anguloVision = 70f;
        obs.conoVertical = true;
    }

    static JefeBase CrearJefe(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Jefe de prueba";
        go.tag = Tags.Jefe;
        PonerCapa(go, "Jefe");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 3f;
        go.AddComponent<Rigidbody>();
        go.AddComponent<AudioSource>().playOnAwake = false;

        var jefe = go.AddComponent<JefeBase>();
        jefe.nombreJefe = "Jefe de prueba";
        jefe.vidaMaxima = 100f;
        jefe.cuerpo = go.GetComponent<Renderer>();

        var carga = go.AddComponent<AtaqueCarga>();
        carga.velocidad = 14f;
        carga.distanciaMaxima = 14f;
        carga.radioGolpe = 2.2f;
        carga.ventanaCastigo = 2f;

        var disparoRecto = go.AddComponent<AtaqueProyectil>();
        disparoRecto.rafagas = 3;
        disparoRecto.tiempoEntreRafagas = 0.35f;
        disparoRecto.velocidad = 10f;
        disparoRecto.ventanaCastigo = 1.5f;

        var abanico = go.AddComponent<AtaqueProyectil>();
        abanico.proyectilesPorRafaga = 5;
        abanico.anguloAbanico = 60f;
        abanico.rafagas = 2;
        abanico.tiempoEntreRafagas = 0.5f;
        abanico.velocidad = 8f;
        abanico.colorPrueba = new Color(0.6f, 1f, 0.3f);
        abanico.ventanaCastigo = 1.5f;

        var area = go.AddComponent<AtaqueArea>();
        area.donde = AtaqueArea.Donde.SobreElJugador;
        area.radio = 2.5f;
        area.tiempoAviso = 1f;
        area.ventanaCastigo = 1.5f;

        jefe.fases = new[]
        {
            new FaseJefe { nombre = "Fase 1", empiezaConVida = 1f,   ataques = new AtaqueBase[] { carga, disparoRecto }, pausaEntreAtaques = 1f },
            new FaseJefe { nombre = "Fase 2", empiezaConVida = 0.5f, ataques = new AtaqueBase[] { abanico, area, carga }, pausaEntreAtaques = 0.7f, ordenAleatorio = true },
        };
        return jefe;
    }

    static void PonerCapa(GameObject go, string capa)
    {
        int n = LayerMask.NameToLayer(capa);
        if (n >= 0) go.layer = n;
    }
}
