using System.Collections.Generic;
using UnityEngine;

// Musica de la pelea de un jefe (niveles 1-4). Dos pistas del mismo largo y tempo
// (Resources/SonidosI2/<jefe>_musica y <jefe>_musica_fase2, compuestas por codigo en
// Proyecto_IDSE/Musica/scripts/musica.py) suenan a la vez y sincronizadas; al pasar a la fase 2
// se cruzan con un fundido de igual potencia, sin cortar el compas.
// Vive en la raiz de la escena (no dentro del jefe) para que el fundido de salida siga sonando
// cuando el jefe vencido se oculta; se borra sola cuando su jefe se destruye.
public class MusicaJefe : MonoBehaviour
{
    public float volumen = 0.4f;
    [Tooltip("Segundos del fundido de entrada y de salida.")]
    public float fundido = 2f;
    [Tooltip("Segundos del cruce entre la pista de fase 1 y la de fase 2.")]
    public float cruce = 2.5f;

    // Si se separan mas de esto (muestras), la de fase 2 se vuelve a alinear con la de fase 1.
    const int Desfase = 2048;

    AudioSource uno, dos;
    Object dueno;
    bool conDueno;
    bool sonando, fase2;
    float nivel, mezcla;     // 0-1

    public bool Sonando => sonando;
    public bool EnFase2 => fase2;
    public float Mezcla => mezcla;
    public AudioSource FuenteFase1 => uno;
    public AudioSource FuenteFase2 => dos;
    public float VolumenActual => Mathf.Sqrt(Cuadrado(uno) + Cuadrado(dos));

    // Las que existen ahora; MusicaFondo se calla mientras alguna suena.
    static readonly HashSet<MusicaJefe> todas = new HashSet<MusicaJefe>();
    public static bool AlgunaSonando
    {
        get { foreach (MusicaJefe m in todas) if (m != null && m.sonando) return true; return false; }
    }

    void OnEnable() => todas.Add(this);
    void OnDisable() => todas.Remove(this);

    static float Cuadrado(AudioSource s) => s != null ? s.volume * s.volume : 0f;

    public static MusicaJefe Crear(Object dueno, string nombre, AudioClip fase1, AudioClip fase2, float volumen)
    {
        if (fase1 == null) return null;
        var go = new GameObject("Musica_" + nombre);
        var m = go.AddComponent<MusicaJefe>();
        m.volumen = volumen;
        m.dueno = dueno;
        m.conDueno = dueno != null;
        m.uno = m.Fuente(fase1);
        if (fase2 != null) m.dos = m.Fuente(fase2);
        return m;
    }

    AudioSource Fuente(AudioClip clip)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.dopplerLevel = 0f;
        s.priority = 32;          // por encima de los efectos: que no se corte si hay muchos
        s.ignoreListenerVolume = true;   // la regula Volumenes.Musica, no el volumen de efectos
        s.volume = 0f;
        return s;
    }

    public void Sonar(bool si)
    {
        if (uno == null) return;
        sonando = si;
        if (!si || uno.isPlaying || !Application.isPlaying) return;
        mezcla = fase2 && dos != null ? 1f : 0f;
        double t = AudioSettings.dspTime + 0.05;
        uno.PlayScheduled(t);
        if (dos != null) dos.PlayScheduled(t);
    }

    public void Fase2(bool si) => fase2 = si;

    void Update()
    {
        if (conDueno && dueno == null) { Destroy(gameObject); return; }
        if (uno == null) return;
        float dt = Time.deltaTime;
        nivel = Mathf.MoveTowards(nivel, sonando ? 1f : 0f, dt / Mathf.Max(0.01f, fundido));
        mezcla = Mathf.MoveTowards(mezcla, fase2 && dos != null ? 1f : 0f, dt / Mathf.Max(0.01f, cruce));

        float v = volumen * MusicaFondo.Volumen * nivel;
        uno.volume = v * Mathf.Cos(mezcla * Mathf.PI * 0.5f);
        if (dos != null)
        {
            dos.volume = v * Mathf.Sin(mezcla * Mathf.PI * 0.5f);
            if (uno.isPlaying && dos.isPlaying && Mathf.Abs(uno.timeSamples - dos.timeSamples) > Desfase)
                dos.timeSamples = uno.timeSamples;
        }

        if (!sonando && nivel <= 0f && uno.isPlaying)
        {
            uno.Stop();
            if (dos != null) dos.Stop();
        }
    }
}
