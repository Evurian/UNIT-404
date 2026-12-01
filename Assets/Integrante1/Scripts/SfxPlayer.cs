using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SfxPlayer : MonoBehaviour
{
    // Obligatorios del curso (Fragmento, Propulsor, Obstaculo, Plataforma).
    public AudioClip recarga;
    public AudioClip impulso;
    public AudioClip dano;
    public AudioClip victoria;

    // Opcionales (GDD 5.9): si estan vacios no suenan.
    public AudioClip chip;
    public AudioClip glifo;
    public AudioClip guardado;

    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    public void Play(AudioClip clip)
    {
        if (clip == null) return;
        if (source == null) source = GetComponent<AudioSource>();
        source.PlayOneShot(clip);
    }
}
