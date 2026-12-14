using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Jefe58 = Unit404.Integrante3.Jefes.JefeBase;

// Sonidos y musica de los jefes 5-8 (Camazotz, Tezcatlipoca, Supay y El Olvido, del Integrante 3).
// Su JefeBase avisa cada accion por JefeBase.OnAccion; aqui se le pone el sonido que toca, con los clips de
// Resources/SonidosI2 (Proyecto_IDSE/Sonidos/scripts/sonidos58.py y Musica/scripts/musica58.py):
//   "<jefe>_<accion>"   accion = el estado que anima (Picada, RayoHumo, Llamarada...) o un aviso de su base
//                       (inicio, dano, fase2, fase3, castigo, toque, proyectil, invocar, empuje, avisoempuje,
//                       dano_directo); "_peligro" suena "<jefe>_peligro_aviso" y, al caer, "<jefe>_peligro_golpe".
//   Musica: "<jefe>_musica", "_musica_fase2" y "_musica_fase3", sincronizadas (MusicaJefe), en la arena.
// Cada jefe recibe un AudioJefe58 al cargarse la escena; nada del combate cambia.
public static class SonidosJefes58
{
    public const float VolumenMusica = 0.4f;
    public const float SeparacionDano = 0.35f;     // golpes seguidos: no un quejido por cada pulso

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        Jefe58.OnAccion -= AlAccion;
        Jefe58.OnAccion += AlAccion;
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
        Preparar();
    }

    static void AlCargar(Scene e, LoadSceneMode m) => Preparar();

    /// <summary>Pone un AudioJefe58 a cada jefe 5-8 de las escenas abiertas.</summary>
    public static void Preparar()
    {
        foreach (Jefe58 j in Object.FindObjectsByType<Jefe58>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Asegurar(j);
    }

    public static AudioJefe58 Asegurar(Jefe58 j)
    {
        if (j == null) return null;
        var a = j.GetComponent<AudioJefe58>();
        return a != null ? a : j.gameObject.AddComponent<AudioJefe58>();
    }

    /// <summary>"camazotz", "tezcatlipoca", "supay" u "olvido" segun el tipo del jefe; "" si no es uno de ellos.</summary>
    public static string Nombre(Jefe58 j)
    {
        if (j == null) return "";
        string t = j.GetType().Name.ToLowerInvariant();
        foreach (string n in new[] { "camazotz", "tezcatlipoca", "supay", "olvido" })
            if (t.Contains(n)) return n;
        return "";
    }

    /// <summary>Clave del sonido de una accion ("_avisoempuje" -> "avisoempuje", "RayoHumo" -> "rayohumo").</summary>
    public static string Clave(string accion) =>
        string.IsNullOrEmpty(accion) ? "" : accion[0] == '_' ? accion.Substring(1) : SonidosI2.Clave(accion);

    static void AlAccion(Jefe58 j, string accion, Vector3 donde, float espera)
    {
        AudioJefe58 a = Asegurar(j);
        if (a != null) a.Accion(accion, donde, espera);
    }
}
