using System;

// Los eventos son estaticos y sobreviven al cambio de escena:
// todo suscriptor debe desuscribirse en OnDisable.
public static class GameEvents
{
    // --- Semana 12 ---
    public static event Action<int>   OnLivesChanged;
    public static event Action<int>   OnScoreChanged;   // 0 a 100
    public static event Action<float> OnFuelChanged;
    public static event Action        OnPlayerHit;
    public static event Action        OnPlayerDied;
    public static event Action        OnBossDefeated;
    public static event Action        OnLevelCompleted;

    // --- Semana 13 (Integrante 1: chips, objetivo, puntos de control) ---
    public static event Action<int, string, int> OnChipSlotChanged;  // ranura 0-2, nombre ("" = vacia), costo de combustible
    public static event Action<int, float>       OnChipUsed;         // ranura 0-2, segundos de recarga
    public static event Action<string>           OnChipObtained;     // nombre del chip nuevo
    public static event Action<bool>             OnLockOnChanged;    // true = hay objetivo fijado (Q)
    public static event Action<int, int>         OnGlyphsChanged;    // recogidos, total del nivel
    public static event Action<int>              OnCheckpointActivated; // indice 0 (mitad) o 1 (puerta de la arena)
    public static event Action                   OnPlayerRespawned;  // el jefe vuelve a la fase 1 al escuchar esto
    public static event Action<float>            OnVisionActivated;  // chip Vision: mostrar campos de vision N segundos
    public static event Action<float>            OnAnomalyChanged;   // 0 a 100, lo lanza el Observador (Integrante 2)

    // --- Semana 14: rituales (los lanza el Integrante 2) y logros (los lanza el Integrante 1) ---
    public static event Action                   OnRitualCompleted;   // el sacerdote termino la ceremonia y aparece la criatura
    public static event Action                   OnRitualInterrupted; // se derroto o interrumpio al sacerdote a tiempo
    public static event Action<string>           OnAchievementUnlocked; // nombre del logro nuevo (toast)

    public static void RaiseLivesChanged(int v)   => OnLivesChanged?.Invoke(v);
    public static void RaiseScoreChanged(int v)   => OnScoreChanged?.Invoke(v);
    public static void RaiseFuelChanged(float v)  => OnFuelChanged?.Invoke(v);
    public static void RaisePlayerHit()           => OnPlayerHit?.Invoke();
    public static void RaisePlayerDied()          => OnPlayerDied?.Invoke();
    public static void RaiseBossDefeated()        => OnBossDefeated?.Invoke();
    public static void RaiseLevelCompleted()      => OnLevelCompleted?.Invoke();

    public static void RaiseChipSlotChanged(int slot, string name, int cost) => OnChipSlotChanged?.Invoke(slot, name, cost);
    public static void RaiseChipUsed(int slot, float cooldown)               => OnChipUsed?.Invoke(slot, cooldown);
    public static void RaiseChipObtained(string name)                        => OnChipObtained?.Invoke(name);
    public static void RaiseLockOnChanged(bool locked)                       => OnLockOnChanged?.Invoke(locked);
    public static void RaiseGlyphsChanged(int collected, int total)          => OnGlyphsChanged?.Invoke(collected, total);
    public static void RaiseCheckpointActivated(int index)                   => OnCheckpointActivated?.Invoke(index);
    public static void RaisePlayerRespawned()                                => OnPlayerRespawned?.Invoke();
    public static void RaiseVisionActivated(float seconds)                   => OnVisionActivated?.Invoke(seconds);
    public static void RaiseRitualCompleted()                                => OnRitualCompleted?.Invoke();
    public static void RaiseRitualInterrupted()                              => OnRitualInterrupted?.Invoke();
    public static void RaiseAchievementUnlocked(string name)                 => OnAchievementUnlocked?.Invoke(name);
    public static void RaiseAnomalyChanged(float percent)                    => OnAnomalyChanged?.Invoke(percent);
}
