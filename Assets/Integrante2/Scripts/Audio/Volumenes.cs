using UnityEngine;

// Volumenes del menu de Opciones (GDD 11.1 y 11.7), guardados con PlayerPrefs:
//   Efectos  volumen general del juego (AudioListener.volume): todos los sonidos de los cuatro integrantes.
//   Musica   la musica de fondo y la de los jefes; sus fuentes ignoran el volumen general.
//   Voz      la voz de Ada; su fuente tambien ignora el volumen general.
// Asi los tres son independientes sin tocar los scripts de sonido de cada integrante.
public static class Volumenes
{
    public const string ClaveMusica = "u404.vol_musica";
    public const string ClaveEfectos = "u404.vol_efectos";
    public const string ClaveVoz = "u404.vol_voz";

    public static float Musica { get; private set; } = 1f;
    public static float Efectos { get; private set; } = 1f;
    public static float Voz { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Cargar()
    {
        Musica = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveMusica, 1f));
        Efectos = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveEfectos, 1f));
        Voz = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveVoz, 1f));
        Aplicar();
    }

    public static void Poner(float musica, float efectos, float voz)
    {
        Musica = Mathf.Clamp01(musica);
        Efectos = Mathf.Clamp01(efectos);
        Voz = Mathf.Clamp01(voz);
        Aplicar();
        PlayerPrefs.SetFloat(ClaveMusica, Musica);
        PlayerPrefs.SetFloat(ClaveEfectos, Efectos);
        PlayerPrefs.SetFloat(ClaveVoz, Voz);
        PlayerPrefs.Save();
    }

    public static void Aplicar()
    {
        AudioListener.volume = Efectos;
        MusicaFondo.Volumen = Musica;
        VozAda.Volumen = Voz;
    }
}
