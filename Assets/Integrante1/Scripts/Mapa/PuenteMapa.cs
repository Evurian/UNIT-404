using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fase 4 del selector de niveles: conecta el Mapa con el flujo de Integrante 4 sin modificar sus archivos.
//  - "Continuar" en Inicio abre el Mapa en lugar del siguiente nivel.
//  - Un nivel rejugado desde el Mapa vuelve al Mapa al pulsar Continuar en su resumen (sin transicion de cultura).
//  - "Jugar" (partida nueva) muestra la introduccion y despues el Mapa, con solo el nivel 1 abierto.
//  - Jugar un nivel por primera vez sigue la historia como siempre.
// "Mapa" forma parte del build (SceneFlow.BuildOrder); si se quitara de la lista, todo esto queda inactivo.
public static class PuenteMapa
{
    public const string MapScene = "Mapa";

    // Nivel que se esta rejugando desde el Mapa (0 = ninguno).
    public static int ReplayLevel { get; private set; }

    public static bool MapAvailable => Application.CanStreamedLevelBeLoaded(MapScene);

    // Lo llama MapaNiveles al entrar a un nivel.
    public static void EnterFromMap(int level, bool replay) => ReplayLevel = replay ? level : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        ReplayLevel = 0;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // La primera escena del juego (Inicio) no siempre pasa por sceneLoaded: se conecta tambien aqui.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void FirstScene()
    {
        if (MapAvailable && SceneManager.GetActiveScene().name == SceneFlow.Start) RouteContinueToMap();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        ReplayLevel = NextReplayState(scene.name, ReplayLevel);
        if (!MapAvailable) return;

        if (scene.name == SceneFlow.Start) RouteContinueToMap();
        else if (scene.name == Intro) RouteIntroToMap();
        else if (ReplayLevel > 0 && IsReplayScene(scene.name, ReplayLevel)) ReturnToMapAfterLevel();
    }

    // ---------- Reglas (puras, con tests) ----------

    // El nivel rejugado es la escena que SceneFlow da para ese nivel.
    public static bool IsReplayScene(string sceneName, int replayLevel) =>
        replayLevel > 0 && sceneName == SceneFlow.ContinueScene(replayLevel);

    // La rejugada sigue viva en la pantalla de carga, en el propio nivel (reiniciar desde pausa) y en el Mapa;
    // cualquier otra escena (Inicio, otro nivel, la historia) la termina.
    public static int NextReplayState(string sceneName, int replayLevel)
    {
        if (replayLevel <= 0) return 0;
        if (sceneName == SceneFlow.Loading || IsReplayScene(sceneName, replayLevel)) return replayLevel;
        return 0;
    }

    // ---------- Enganches en escenas de Integrante 4 (solo en tiempo de juego) ----------

    static void RouteContinueToMap()
    {
        var menu = Object.FindFirstObjectByType<StartMenu>();
        var button = menu != null && menu.continueButton != null ? menu.continueButton.GetComponent<Button>() : null;
        if (button == null) return;
        // Se apagan las llamadas puestas en el inspector (StartMenu.Continue) y se abre el Mapa.
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        button.onClick.RemoveListener(OpenMap);     // una sola vez aunque se llame dos veces
        button.onClick.AddListener(OpenMap);
    }

    static void OpenMap() => SceneLoader.Go(MapScene);

    const string Intro = "Introduccion";

    // La introduccion termina en el Mapa; desde alli Enter lleva a la transicion y al nivel 1.
    static void RouteIntroToMap()
    {
        var story = Object.FindFirstObjectByType<StoryScene>();
        if (story != null) story.nextScene = MapScene;
    }

    static void ReturnToMapAfterLevel()
    {
        var narrator = Object.FindFirstObjectByType<LevelNarrator>();
        if (narrator == null) return;
        narrator.nextScene = MapScene;
        narrator.transition = null;   // la transicion anunciaria la cultura siguiente: al Mapa se vuelve directo
    }
}
