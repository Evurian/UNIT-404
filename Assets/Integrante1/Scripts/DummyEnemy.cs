using UnityEngine;

// Solo para pruebas del Integrante 1: blanco con vida para probar Pulso, fijacion, Embestida, Cronoespada,
// Llamarada y Onda de eco sin esperar a los enemigos del Integrante 2. Ponerle tag Enemigo y un collider.
// Tambien sirve de ejemplo de como implementar las interfaces de Shared/Scripts/CombatInterfaces.cs.
public class DummyEnemy : MonoBehaviour, IDamageable, IStunnable, IRevealable
{
    public float maxHealth = 10f;
    public bool raiseBossDefeatedOnDeath = false;   // para probar la recompensa de chip del jefe

    float health;
    float stunnedUntil = -1f;
    Renderer rend;
    Color baseColor = Color.white;

    void Start()
    {
        health = maxHealth;
        rend = GetComponentInChildren<Renderer>();
        if (rend != null) baseColor = rend.material.color;
    }

    public void TakeDamage(float amount)
    {
        health -= amount;
        Flash(Color.red);
        if (health <= 0f)
        {
            if (raiseBossDefeatedOnDeath) GameEvents.RaiseBossDefeated();
            Destroy(gameObject);
        }
    }

    public void Stun(float seconds)
    {
        stunnedUntil = Time.time + seconds;
        Flash(Color.yellow);
    }

    public void Reveal(float seconds) => Flash(Color.magenta);

    void Update()
    {
        if (rend != null && Time.time > stunnedUntil && Time.time > flashUntil) rend.material.color = baseColor;
        // Gira lento; respeta el Ralenti cronal.
        if (Time.time > stunnedUntil) transform.Rotate(0f, 45f * LocalTime.Delta(transform.position), 0f);
    }

    float flashUntil;

    void Flash(Color c)
    {
        if (rend == null) return;
        rend.material.color = c;
        flashUntil = Time.time + 0.15f;
    }

    void OnGUI()
    {
        if (Camera.main == null) return;
        Vector3 p = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.5f);
        if (p.z > 0f) GUI.Label(new Rect(p.x - 30f, Screen.height - p.y, 80f, 20f), "Vida " + health.ToString("0.#"));
    }
}
