using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Voz de Ada. Las frases del juego (HUD, pistas de las terminales, cinematicas, introduccion) estan
// pregeneradas con Piper TTS (voz es_ES "sharvard", hablante F, CC BY 3.0) en Resources/Ada/Voz/, con un
// indice (indice.txt: clave, archivo, duracion, envolvente de volumen).
// Un objeto que dura toda la partida mira los textos TextMeshPro de la escena: cuando uno cambia a una frase
// que empieza con "Ada:" y esa frase tiene audio, la dice. Asi no toca el codigo del Integrante 4: basta
// con que el texto en pantalla sea el mismo con el que se genero la voz (Ada/voz/scripts/genera.py).
// AnimacionAda usa la envolvente para mover la boca con el volumen real.
public class VozAda : MonoBehaviour
{
    public const string Carpeta = "Ada/Voz";
    public const string RecursoIndice = "Ada/Voz/indice";
    public const int EnvolventePorSegundo = 20;
    public const float Recolectar = 1f;           // cada cuanto busca textos nuevos (s)
    public static float Volumen = 1f;

    public sealed class Frase
    {
        public string Clave, Archivo;
        public float Duracion;
        public byte[] Envolvente;                  // 0-9, EnvolventePorSegundo valores por segundo

        // Volumen 0-1 a los t segundos de empezar.
        public float Nivel(float t)
        {
            if (Envolvente == null || Envolvente.Length == 0 || t < 0f) return 0f;
            int i = (int)(t * EnvolventePorSegundo);
            return i < Envolvente.Length ? Envolvente[i] / 9f : 0f;
        }
    }

    // ------------------------------------------------------------------ indice

    static Dictionary<string, Frase> indice;

    public static Dictionary<string, Frase> Indice
    {
        get
        {
            if (indice == null)
            {
                var ta = Resources.Load<TextAsset>(RecursoIndice);
                indice = ta != null ? LeerIndice(ta.text) : new Dictionary<string, Frase>();
            }
            return indice;
        }
    }

    // Misma normalizacion que genera.py/frases.py: sin etiquetas, sin "Ada:", espacios simples, minusculas.
    public static string Clave(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var sb = new System.Text.StringBuilder(texto.Length);
        bool etiqueta = false, espacio = false;
        foreach (char c in texto)
        {
            if (c == '<') { etiqueta = true; continue; }
            if (c == '>') { etiqueta = false; continue; }
            if (etiqueta) continue;
            if (char.IsWhiteSpace(c)) { espacio = sb.Length > 0; continue; }
            if (espacio) { sb.Append(' '); espacio = false; }
            sb.Append(c);
        }
        string s = sb.ToString();
        if (s.StartsWith("Ada:")) s = s.Substring(4).TrimStart();
        return s.ToLowerInvariant();
    }

    public static Dictionary<string, Frase> LeerIndice(string contenido)
    {
        var d = new Dictionary<string, Frase>();
        foreach (string linea in contenido.Split('\n'))
        {
            string l = linea.TrimEnd('\r');
            if (l.Length == 0 || l[0] == '#') continue;
            string[] p = l.Split('\t');
            if (p.Length < 4) continue;
            var env = new byte[p[3].Length];
            for (int i = 0; i < env.Length; i++) env[i] = (byte)Mathf.Clamp(p[3][i] - '0', 0, 9);
            float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dur);
            d[p[0]] = new Frase { Clave = p[0], Archivo = p[1], Duracion = dur, Envolvente = env };
        }
        return d;
    }

    public static Frase Buscar(string texto)
    {
        string k = Clave(texto);
        return k.Length > 0 && Indice.TryGetValue(k, out Frase f) ? f : null;
    }

    public static bool EsDeAda(string texto) => texto != null && texto.TrimStart().StartsWith("Ada:");

    // ------------------------------------------------------------------ reproductor

    static VozAda instancia;
    public static VozAda Instancia => instancia;

    AudioSource fuente;
    readonly Dictionary<TMP_Text, string> vistos = new Dictionary<TMP_Text, string>();
    readonly List<TMP_Text> textos = new List<TMP_Text>();
    float proximaBusqueda;

    public Frase Actual { get; private set; }
    public AudioSource Fuente => fuente;
    public bool Hablando => fuente != null && fuente.isPlaying;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() => Asegurar();

    public static VozAda Asegurar()
    {
        if (instancia == null)
        {
            var go = new GameObject("VozAda");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<VozAda>();
        }
        return instancia;
    }

    void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;                  // voz en la cabeza, no en el mundo
        fuente.ignoreListenerPause = true;         // tambien en el menu de pausa
        fuente.ignoreListenerVolume = true;        // la regula Volumenes.Voz, no el volumen de efectos
        SceneManager.sceneLoaded += AlCargar;
        BuscarTextos();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        if (instancia == this) instancia = null;
    }

    void AlCargar(Scene escena, LoadSceneMode modo) => BuscarTextos();

    // Todos los textos de las escenas cargadas. Los que ya estaban con una frase de Ada tambien cuentan
    // (la linea de inicio del nivel, la primera de la introduccion).
    public void BuscarTextos()
    {
        proximaBusqueda = Time.unscaledTime + Recolectar;
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (vistos.ContainsKey(t)) continue;
            vistos[t] = null;
            textos.Add(t);
        }
    }

    void Update()
    {
        if (Time.unscaledTime >= proximaBusqueda) BuscarTextos();
        Revisar();
    }

    // Mira si algun texto cambio a una frase de Ada (publico para las pruebas).
    public void Revisar()
    {
        for (int i = textos.Count - 1; i >= 0; i--)
        {
            TMP_Text t = textos[i];
            if (t == null) { textos.RemoveAt(i); continue; }
            string ahora = t.text;
            if (ahora == vistos[t]) continue;
            vistos[t] = ahora;
            if (t.isActiveAndEnabled && EsDeAda(ahora)) Decir(ahora);
        }
        // Limpia las claves de textos destruidos.
        if (vistos.Count > textos.Count * 2 + 16)
        {
            var vivos = new Dictionary<TMP_Text, string>();
            foreach (TMP_Text t in textos) vivos[t] = vistos[t];
            vistos.Clear();
            foreach (var kv in vivos) vistos[kv.Key] = kv.Value;
        }
    }

    public bool Decir(string texto)
    {
        Frase f = Buscar(texto);
        if (f == null) return false;
        if (Actual == f && fuente.isPlaying) return true;           // la misma frase en dos textos a la vez
        var clip = Resources.Load<AudioClip>(Carpeta + "/" + f.Archivo);
        if (clip == null) return false;
        fuente.Stop();
        fuente.clip = clip;
        fuente.volume = Volumen;
        fuente.Play();
        Actual = f;
        return true;
    }
}
