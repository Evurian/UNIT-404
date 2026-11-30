using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public const int MaxLives = 5;

    public int lives = 5;
    public int score = 100;
    public float invulnerabilitySeconds = 0.5f;

    // Lo escucha PlayerRespawn (vuelve al ultimo punto de control).
    public event Action Died;

    float invulnerableUntil = -1f;

    public bool IsInvulnerable => Time.time < invulnerableUntil;

    void Start()
    {
        GameEvents.RaiseLivesChanged(lives);
        GameEvents.RaiseScoreChanged(score);
    }

    // Devuelve true si el golpe se aplico. force = ignora la invulnerabilidad (quedarse sin combustible).
    public bool TakeHit(bool force = false)
    {
        if (lives <= 0) return false;
        if (!force && IsInvulnerable) return false;
        invulnerableUntil = Time.time + invulnerabilitySeconds;

        lives--;
        score = Mathf.Max(0, score - 20);   // el puntaje no se recupera (GDD 5.2)
        GameEvents.RaisePlayerHit();
        GameEvents.RaiseLivesChanged(lives);
        GameEvents.RaiseScoreChanged(score);

        if (lives <= 0)
        {
            GameEvents.RaisePlayerDied();
            Died?.Invoke();
        }
        return true;
    }

    public void Heal(int amount = 1)
    {
        lives = Mathf.Min(MaxLives, lives + amount);
        GameEvents.RaiseLivesChanged(lives);
    }

    // Esquiva de fase y proteccion al reaparecer.
    public void SetInvulnerable(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    // Al reaparecer: 5 vidas otra vez; el puntaje conserva las penalizaciones.
    public void RestoreLives()
    {
        lives = MaxLives;
        GameEvents.RaiseLivesChanged(lives);
    }
}
