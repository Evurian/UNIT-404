using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Sonidos del Integrante 2 (jefes, enemigos, Observadores, ritual) en los niveles 1-4.
// Los clips estan en Assets/Integrante2/Resources/SonidosI2/ y se buscan por nombre, asi
// nada depende de arrastrarlos a prefabs o escenas (el ritual y la criatura se crean en juego).
// Todos son sintetizados (Proyecto_IDSE/Sonidos/scripts/sonidos.py), sin samples externos.
//
// Convencion de nombres:
//   <jefe>_<rugido|golpe_recibido|derrota|cambio_fase|quebrado|ambiente>
//   <jefe>_<ataque>_<aviso|golpe|choque>     ataque = Clave(nombre del ataque)
//   lancero_ataque, arquero_disparo, enemigo_dano, enemigo_muerte, observador_alerta,
//   ritual_canto, ritual_interrumpido, criatura_aparece, antorcha_encender, brasero.
// Un campo AudioClip ya asignado en el Inspector manda sobre el de la carpeta.
public static class SonidosI2
{
    public const string Carpeta = "SonidosI2/";

    // Volumen general de estos sonidos (0-1).
    public static float Volumen = 1f;
    // Por debajo, se oye entero; desde ahi baja hasta callarse en DistanciaSilencio (2.5D: la camara va lejos).
    public const float DistanciaPlena = 25f;
    public const float DistanciaSilencio = 60f;
    // El mismo clip no se repite antes de este intervalo (rafagas de proyectiles, golpes seguidos).
    public const float SeparacionMinima = 0.06f;

    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float> ultimaVez = new Dictionary<string, float>();
    static AudioListener oyente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Limpiar()
    {
        cache.Clear();
        ultimaVez.Clear();
        oyente = null;
        Volumen = 1f;
    }

    /// <summary>El clip de la carpeta con ese nombre, o null si no existe.</summary>
    public static AudioClip Clip(string nombre)
    {
        if (string.IsNullOrEmpty(nombre)) return null;
        if (cache.TryGetValue(nombre, out AudioClip c) && c != null) return c;
        c = Resources.Load<AudioClip>(Carpeta + nombre);
        cache[nombre] = c;
        return c;
    }

    /// <summary>Nombre de archivo para un texto: sin tildes, en minusculas, con guiones bajos.
    /// "Coz de arena con eco" -> "coz_de_arena" (el eco usa el mismo sonido).</summary>
    public static string Clave(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        string s = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char ch in s)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            char c = char.ToLowerInvariant(ch);
            sb.Append(char.IsLetterOrDigit(c) ? c : '_');
        }
        string r = sb.ToString();
        while (r.Contains("__")) r = r.Replace("__", "_");
        r = r.Trim('_');
        if (r.EndsWith("_con_eco")) r = r.Substring(0, r.Length - "_con_eco".Length);
        return r;
    }

    /// <summary>Clip propio si lo hay; si no, el de la carpeta con ese nombre.</summary>
    public static AudioClip O(AudioClip propio, string nombre) => propio != null ? propio : Clip(nombre);

    /// <summary>Cuanto se oye algo en esa posicion (1 cerca de la camara, 0 lejos).</summary>
    public static float Atenuacion(Vector3 posicion)
    {
        if (oyente == null || !oyente.isActiveAndEnabled) oyente = Object.FindFirstObjectByType<AudioListener>();
        if (oyente == null) return 1f;
        float d = Vector3.Distance(oyente.transform.position, posicion);
        return Mathf.Clamp01(1f - (d - DistanciaPlena) / (DistanciaSilencio - DistanciaPlena));
    }

    /// <summary>Suena una vez (2D, con el volumen segun la distancia). Solo en juego.</summary>
    public static AudioSource Reproducir(AudioClip clip, Vector3 posicion, float volumen = 1f, float variacionTono = 0.05f)
    {
        if (clip == null || !Application.isPlaying) return null;
        float ahora = Time.time;   // tiempo de juego: en pausa no se repite nada de todos modos
        if (ultimaVez.TryGetValue(clip.name, out float antes) && ahora - antes < SeparacionMinima) return null;
        float v = volumen * Volumen * Atenuacion(posicion);
        if (v <= 0.01f) return null;
        ultimaVez[clip.name] = ahora;

        var go = new GameObject("Sonido_" + clip.name);
        go.transform.position = posicion;
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = v;
        s.pitch = 1f + Random.Range(-variacionTono, variacionTono);
        s.clip = clip;
        s.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.1f, s.pitch) + 0.1f);
        return s;
    }

    /// <summary>Fuente en bucle colgada de padre. Espacial: se oye solo cerca (braseros).</summary>
    public static AudioSource Bucle(AudioClip clip, Transform padre, float volumen, bool espacial, float distanciaMax = 14f)
    {
        var go = new GameObject("Bucle_" + (clip != null ? clip.name : "vacio"));
        go.transform.SetParent(padre, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.clip = clip;
        s.volume = volumen * Volumen;
        s.spatialBlend = espacial ? 1f : 0f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 2f;
        s.maxDistance = distanciaMax;
        s.dopplerLevel = 0f;
        if (clip != null && Application.isPlaying)
        {
            s.time = Random.Range(0f, clip.length * 0.9f);   // dos braseros no suenan al unisono
            s.Play();
        }
        return s;
    }
}
