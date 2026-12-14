using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Musica de fondo de todo el juego (GDD 11.1 y 11.8), compuesta por codigo en
// Proyecto_IDSE/Musica/scripts/fondo.py y guardada en Resources/MusicaI2:
//   Inicio y mapa       tema principal con el instrumento de la ultima cultura alcanzada (tema_menu_0..8)
//   Introduccion        tema principal de la nave-archivo (tema_menu_0)
//   TransicionN_*       tema principal de la cultura que viene (tema_menu_N)
//   NivelN_*            fondo del nivel (nivel_N); se calla mientras suena la musica de un jefe
//   Despedida, Creditos y Cierre: el tema pasando por las ocho culturas (tema_creditos)
//   Carga               sigue lo que sonaba
// Se crea sola al arrancar (como VozAda), dura toda la partida y cambia de pista con un fundido.
// Baja mientras Ada habla. Escenas que no son del juego (pruebas): silencio.
public class MusicaFondo : MonoBehaviour
{
    public const string Carpeta = "MusicaI2";
    public static float Volumen = 1f;            // Volumenes.Musica (menu de Opciones)

    public float volumen = 0.32f;
    [Tooltip("Segundos del fundido al cambiar de pista.")]
    public float fundido = 1.5f;
    [Range(0f, 1f)] public float conAda = 0.55f;    // multiplicador mientras Ada habla
    [Range(0f, 1f)] public float conJefe = 0f;      // multiplicador mientras suena la musica de un jefe

    static MusicaFondo instancia;
    public static MusicaFondo Instancia => instancia;

    AudioSource actual, anterior;
    float nivelActual, nivelAnterior, atenuacion = 1f;

    public string Pista { get; private set; } = "";
    public AudioSource Fuente => actual;
    public AudioSource FuenteAnterior => anterior;
    public float Atenuacion => atenuacion;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() => Asegurar();

    public static MusicaFondo Asegurar()
    {
        if (instancia == null)
        {
            var go = new GameObject("MusicaFondo");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<MusicaFondo>();
        }
        return instancia;
    }

    void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        actual = Nueva();
        anterior = Nueva();
        SceneManager.sceneLoaded += AlCargar;
        Elegir(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        if (instancia == this) instancia = null;
    }

    AudioSource Nueva()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.spatialBlend = 0f;
        s.dopplerLevel = 0f;
        s.priority = 40;
        s.ignoreListenerPause = true;           // tambien en el menu de pausa
        s.ignoreListenerVolume = true;          // la regula Volumenes.Musica, no el volumen de efectos
        s.volume = 0f;
        return s;
    }

    void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single) Elegir(escena.name);
    }

    public void Elegir(string escena) => Poner(PistaPara(escena, SaveSystem.LastCompletedLevel));

    // null: sigue la que suena; "": silencio.
    public void Poner(string pista)
    {
        if (pista == null || pista == Pista) return;
        Pista = pista;
        AudioSource sale = actual;
        actual = anterior;
        anterior = sale;
        nivelAnterior = nivelActual;
        nivelActual = 0f;
        actual.Stop();
        actual.clip = null;
        if (pista.Length == 0) return;
        AudioClip clip = Resources.Load<AudioClip>(Carpeta + "/" + pista);
        if (clip == null) { Debug.LogWarning("MusicaFondo: falta la pista " + pista); return; }
        actual.clip = clip;
        actual.volume = 0f;
        actual.Play();
    }

    public static string PistaPara(string escena, int ultimoNivelCompletado)
    {
        if (string.IsNullOrEmpty(escena)) return "";
        switch (escena)
        {
            case "Carga": return null;
            case "Inicio":
            case "Mapa": return "tema_menu_" + CulturaAlcanzada(ultimoNivelCompletado);
            case "Introduccion": return "tema_menu_0";
            case "Despedida":
            case "Creditos":
            case "Cierre": return "tema_creditos";
        }
        Match m = Regex.Match(escena, @"^(Transicion|Nivel)([1-8])_");
        if (!m.Success) return "";
        return (m.Groups[1].Value == "Nivel" ? "nivel_" : "tema_menu_") + m.Groups[2].Value;
    }

    // 0 sin progreso (la nave-archivo); si no, la cultura a la que llego el jugador (1-8).
    public static int CulturaAlcanzada(int ultimoNivelCompletado) =>
        ultimoNivelCompletado <= 0 ? 0 : Mathf.Min(8, ultimoNivelCompletado + 1);

    void Update()
    {
        float paso = Time.unscaledDeltaTime / Mathf.Max(0.01f, fundido);
        float meta = MusicaJefe.AlgunaSonando ? conJefe : 1f;
        VozAda ada = VozAda.Instancia;
        if (ada != null && ada.Hablando) meta = Mathf.Min(meta, conAda);
        atenuacion = Mathf.MoveTowards(atenuacion, meta, meta < atenuacion ? paso * 2f : paso);   // baja rapido, sube lento

        nivelActual = Mathf.MoveTowards(nivelActual, actual.clip != null ? 1f : 0f, paso);
        nivelAnterior = Mathf.MoveTowards(nivelAnterior, 0f, paso);
        float v = volumen * Volumen * atenuacion;
        actual.volume = v * nivelActual;
        anterior.volume = v * nivelAnterior;
        if (nivelAnterior <= 0f && anterior.isPlaying) anterior.Stop();
    }
}
