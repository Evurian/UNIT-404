using UnityEngine;

// Bucle que entra y sale con fundido: el ambiente de la arena de cada jefe (suena desde que empieza
// la pelea hasta que lo vencen o el jugador reaparece) y el tic-tac del reloj de Cronos.
// Lo crea el que lo usa con SonidoBucle.Crear (hijo suyo, 2D).
public class SonidoBucle : MonoBehaviour
{
    public float volumen = 0.6f;
    [Tooltip("Segundos del fundido de entrada y de salida.")]
    public float fundido = 1.5f;

    AudioSource fuente;
    bool sonando;
    float nivel;   // 0-1

    public bool Sonando => sonando;
    public float VolumenActual => fuente != null ? fuente.volume : 0f;
    public AudioSource Fuente => fuente;

    public static SonidoBucle Crear(Transform padre, AudioClip clip, float volumen, float fundido)
    {
        AudioSource s = SonidosI2.Bucle(clip, padre, 0f, false);
        var b = s.gameObject.AddComponent<SonidoBucle>();
        b.fuente = s;
        b.volumen = volumen;
        b.fundido = fundido;
        if (s.isPlaying) s.Stop();
        return b;
    }

    public void Sonar(bool si)
    {
        if (fuente == null || fuente.clip == null) return;
        sonando = si;
        if (si && !fuente.isPlaying && Application.isPlaying) fuente.Play();
    }

    // Si el dueno se oculta (jefe vencido) a mitad del fundido, queda apagado del todo.
    void OnDisable()
    {
        nivel = 0f;
        if (fuente != null) { fuente.volume = 0f; fuente.Stop(); }
    }

    void Update()
    {
        if (fuente == null) return;
        nivel = Mathf.MoveTowards(nivel, sonando ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, fundido));
        fuente.volume = volumen * SonidosI2.Volumen * nivel;
        if (!sonando && nivel <= 0f && fuente.isPlaying) fuente.Stop();
    }
}
