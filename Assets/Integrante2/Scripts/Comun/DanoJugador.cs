using UnityEngine;

// Ayudas para que los ataques del Integrante 2 golpeen al jugador.
// Si el jugador tiene PlayerHealth (prefab del Integrante 1) se le quita una vida;
// si es un cubo de prueba sin PlayerHealth, solo se avisa por consola y por evento.
public static class DanoJugador
{
    // Devuelve el objeto "raiz" del jugador a partir de cualquiera de sus colliders.
    public static GameObject JugadorDe(Collider c)
    {
        if (c == null) return null;
        GameObject g = c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject;
        return g.CompareTag(Tags.Player) ? g : null;
    }

    public static bool EsJugador(Collider c)
    {
        return JugadorDe(c) != null;
    }

    public static void Golpear(Collider c)
    {
        GameObject g = JugadorDe(c);
        if (g != null) Golpear(g);
    }

    public static void Golpear(GameObject jugador)
    {
        if (jugador == null) return;

        PlayerHealth salud = jugador.GetComponentInParent<PlayerHealth>();
        if (salud != null)
        {
            // PlayerHealth ya lanza OnPlayerHit / OnLivesChanged / OnScoreChanged
            // y tiene 0.5 s de invulnerabilidad, asi que no hay golpes dobles.
            int vidasAntes = salud.lives;
            salud.TakeHit();

            // Sonar solo si de verdad perdio una vida (si estaba invulnerable, no suena).
            if (salud.lives < vidasAntes)
            {
                SfxPlayer sfx = jugador.GetComponentInParent<SfxPlayer>();
                if (sfx != null) sfx.Play(sfx.dano);
            }
        }
        else
        {
            Debug.Log("[Integrante2] Golpe al jugador (cubo de prueba sin PlayerHealth).");
            GameEvents.RaisePlayerHit();
        }
    }
}
