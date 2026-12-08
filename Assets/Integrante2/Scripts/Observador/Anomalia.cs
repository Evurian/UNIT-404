using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Barra de anomalia del nivel (GDD 5.4), de 0 a 100.
// - Los Observadores la suben mientras ven a UNIT-404.
// - Al llegar a 100 se lanza OnAnomaliaLlena: la escucha Ritual (Scripts/Ritual), que pone a cantar al
//   sacerdote mas cercano; la barra queda congelada hasta que el ritual termine o se cancele (Reiniciar()).
// - Mientras no haya ningun sacerdote del ritual en la escena, la barra se vacia sola al llenarse.
// Se reinicia sola al cargar una escena nueva.
//
// Los eventos son estaticos: quien se suscriba debe desuscribirse en OnDisable.
public static class Anomalia
{
    public const float Maximo = 100f;

    public static event Action<float> OnAnomaliaCambiada;   // valor de 0 a 100 (para el HUD)
    public static event Action OnAnomaliaLlena;             // para el ritual

    public static float Valor { get; private set; }
    public static bool EnRitual { get; private set; }

    public static void Sumar(float cantidad)
    {
        if (EnRitual || cantidad <= 0f) return;

        Valor = Mathf.Min(Maximo, Valor + cantidad);
        OnAnomaliaCambiada?.Invoke(Valor);
        GameEvents.RaiseAnomalyChanged(Valor);   // HUD del Integrante 4 (integracion): misma escala de 0 a 100

        if (Valor < Maximo) return;

        if (OnAnomaliaLlena == null)
        {
            Debug.Log("[Anomalia] Barra al 100% sin sacerdotes del ritual en la escena: se vacia.");
            Reiniciar();
        }
        else
        {
            EnRitual = true;
            OnAnomaliaLlena.Invoke();
        }
    }

    public static void Reiniciar()
    {
        Valor = 0f;
        EnRitual = false;
        OnAnomaliaCambiada?.Invoke(Valor);
        GameEvents.RaiseAnomalyChanged(Valor);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void AlIniciarJuego()
    {
        Valor = 0f;
        EnRitual = false;
        OnAnomaliaCambiada = null;
        OnAnomaliaLlena = null;
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single) Reiniciar();
    }
}
