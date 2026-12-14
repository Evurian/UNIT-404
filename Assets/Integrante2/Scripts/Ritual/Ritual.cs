using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ritual de invocacion (GDD 5.4 y 7.2). Une la barra de anomalia con los sacerdotes del ritual:
//   1. La barra llega al 100% (Anomalia.OnAnomaliaLlena).
//   2. Empieza la ceremonia el sacerdote vivo mas cercano al jugador (hasta DistanciaMaxima): unos 5 s,
//      con simbolo, luz y canto (RitualSacerdote).
//   3. Si UNIT-404 lo golpea, lo derrota o lo alcanza la Onda de eco (IRitual.Interrupt), se cancela:
//      GameEvents.RaiseRitualInterrupted. Si no, aparece una criatura invocada (CriaturaInvocada):
//      GameEvents.RaiseRitualCompleted. En los dos casos la barra vuelve a 0.
//   Sin ningun sacerdote vivo cerca, la barra se vacia sola (como antes de existir el ritual).
//
// Quien dirige el ritual: al cargar un nivel, si la escena no trae ningun RitualSacerdote, se le pone a los
// enemigos de tipo Sacerdote (niveles 1 y 2). En los niveles sin sacerdotes (3 y 4) ofician los lanceros
// (hoplitas: "ofrenda en el altar y canto del coro"; alabarderos: "ofrenda de tambores y estandartes"). Si
// tampoco hay lanceros (niveles 5 y 7: atlatl y honda) ofician los arqueros.
// Asi no hace falta tocar las escenas de nivel.
public static class Ritual
{
    // Metros: un sacerdote mas lejos del jugador no empieza el ritual (no se veria ni se podria evitar).
    public const float DistanciaMaxima = 30f;

    static readonly List<RitualSacerdote> sacerdotes = new List<RitualSacerdote>();
    static bool suscrito;

    public static IReadOnlyList<RitualSacerdote> Sacerdotes => sacerdotes;
    public static RitualSacerdote EnCurso => sacerdotes.FirstOrDefault(s => s != null && s.Cantando);

    internal static void Registrar(RitualSacerdote s)
    {
        if (!sacerdotes.Contains(s)) sacerdotes.Add(s);
        if (!suscrito) { Anomalia.OnAnomaliaLlena += AlLlenarseLaBarra; suscrito = true; }
    }

    internal static void Quitar(RitualSacerdote s)
    {
        sacerdotes.Remove(s);
        // Sin sacerdotes nadie escucha: la barra vuelve a vaciarse sola al llenarse.
        if (sacerdotes.Count == 0 && suscrito) { Anomalia.OnAnomaliaLlena -= AlLlenarseLaBarra; suscrito = false; }
    }

    static void AlLlenarseLaBarra()
    {
        GameObject j = GameObject.FindGameObjectWithTag(Tags.Player);
        RitualSacerdote s = j != null ? Elegir(j.transform.position) : null;
        if (s == null)
        {
            Debug.Log("[Ritual] Barra al 100% sin ningun sacerdote vivo a menos de " + DistanciaMaxima + " m: se vacia.");
            Anomalia.Reiniciar();
            return;
        }
        s.Empezar();
    }

    // El sacerdote que puede oficiar mas cercano a esa posicion (o null si no hay ninguno a DistanciaMaxima).
    public static RitualSacerdote Elegir(Vector3 jugador)
    {
        RitualSacerdote mejor = null;
        float mejorD = DistanciaMaxima;
        foreach (RitualSacerdote s in sacerdotes)
        {
            if (s == null || !s.PuedeOficiar) continue;
            float d = Vector3.Distance(s.transform.position, jugador);
            if (d <= mejorD) { mejor = s; mejorD = d; }
        }
        return mejor;
    }

    // Enemigos de la escena que dirigen el ritual: los sacerdotes; si no hay, los lanceros; si no, los arqueros.
    public static List<EnemigoHumano> Candidatos(Scene escena)
    {
        var enemigos = escena.GetRootGameObjects()
                             .SelectMany(r => r.GetComponentsInChildren<EnemigoHumano>(true))
                             .Where(e => !e.cazador)
                             .ToList();
        var sacerdotesDelNivel = enemigos.Where(e => e.tipo == TipoEnemigo.Sacerdote).ToList();
        if (sacerdotesDelNivel.Count > 0) return sacerdotesDelNivel;
        var lanceros = enemigos.Where(e => e.tipo == TipoEnemigo.Lancero).ToList();
        return lanceros.Count > 0 ? lanceros : enemigos;
    }

    // Pone RitualSacerdote a los candidatos si la escena no trae ninguno puesto a mano. Devuelve cuantos hay.
    public static int Preparar(Scene escena)
    {
        bool aMano = escena.GetRootGameObjects().Any(r => r.GetComponentInChildren<RitualSacerdote>(true) != null);
        if (!aMano)
            foreach (EnemigoHumano e in Candidatos(escena))
                e.gameObject.AddComponent<RitualSacerdote>();
        return escena.GetRootGameObjects().Sum(r => r.GetComponentsInChildren<RitualSacerdote>(true).Length);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void AlIniciarJuego()
    {
        sacerdotes.Clear();
        suscrito = false;                    // Anomalia borra sus oyentes al iniciar el juego
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo) => Preparar(escena);
}
