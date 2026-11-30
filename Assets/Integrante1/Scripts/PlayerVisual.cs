using UnityEngine;

// Parte visual de UNIT-404 (modelo de Blender en el hijo "Modelo"). No toca la fisica.
// - Llamas: se encienden y estiran mientras el propulsor empuja (Espacio).
// - 2.5D: el modelo gira para mirar hacia el lado al que avanza, un poco hacia la camara.
// - Golpe: el modelo parpadea y la pantalla se pone roja un momento.
public class PlayerVisual : MonoBehaviour
{
    public Transform model;
    public Transform[] flames;
    public Renderer screen;

    [Header("Llamas")]
    public float flameLengthOn = 1f;
    public float flameFlicker = 0.15f;
    public float flameResponse = 18f;

    [Header("Orientacion 2.5D")]
    public float sideYaw = 60f;        // 0 = de frente a la camara, 90 = de perfil
    public float turnSpeed = 540f;     // grados por segundo

    [Header("Golpe")]
    public float blinkSeconds = 0.6f;
    public float blinkRate = 16f;
    public Color screenNormal = new Color(0.2f, 0.9f, 1f);
    public Color screenHurt = new Color(1f, 0.15f, 0.1f);
    public float screenIntensity = 3f;
    public float hurtScreenSeconds = 1f;   // la pantalla no parpadea: se queda roja este tiempo

    PlayerController controller;
    Renderer[] modelRenderers;
    Vector3[] flameBaseScale;
    float flameAmount;
    float blinkUntil = -1f;
    float hurtUntil = -1f;
    Quaternion modelBaseRotation = Quaternion.identity;
    MaterialPropertyBlock block;
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (model == null) model = transform.Find("Modelo");
        if (model != null) modelBaseRotation = model.localRotation;
        modelRenderers = model != null ? model.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        flameBaseScale = new Vector3[flames != null ? flames.Length : 0];
        for (int i = 0; i < flameBaseScale.Length; i++)
            if (flames[i] != null) flameBaseScale[i] = flames[i].localScale;
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        GameEvents.OnPlayerHit += HandleHit;
        GameEvents.OnPlayerRespawned += HandleRespawn;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerHit -= HandleHit;
        GameEvents.OnPlayerRespawned -= HandleRespawn;
    }

    void LateUpdate()
    {
        UpdateFlames();
        UpdateFacing();
        UpdateBlink();
    }

    void UpdateFlames()
    {
        bool on = controller != null && controller.IsThrusting;
        flameAmount = Mathf.MoveTowards(flameAmount, on ? 1f : 0f, flameResponse * Time.deltaTime);

        for (int i = 0; i < flameBaseScale.Length; i++)
        {
            Transform f = flames[i];
            if (f == null) continue;
            bool visible = flameAmount > 0.02f;
            if (f.gameObject.activeSelf != visible) f.gameObject.SetActive(visible);
            if (!visible) continue;

            float flicker = 1f + (Mathf.PerlinNoise(Time.time * 20f, i * 3.7f) - 0.5f) * 2f * flameFlicker;
            Vector3 s = flameBaseScale[i];
            // La llama cuelga del eje Y local (el pivote esta en la boquilla).
            f.localScale = new Vector3(s.x * Mathf.Lerp(0.6f, 1f, flameAmount), s.y * flameAmount * flameLengthOn * flicker, s.z * Mathf.Lerp(0.6f, 1f, flameAmount));
        }
    }

    void UpdateFacing()
    {
        if (model == null || controller == null) return;

        // El cuerpo fisico se inclina con A/D; el modelo solo agrega el giro hacia los lados.
        float yaw = controller.Mode == FlightMode.Mode2_5D ? 180f - controller.Facing * sideYaw : 0f;
        Quaternion target = Quaternion.Euler(0f, yaw, 0f) * modelBaseRotation;
        model.localRotation = Quaternion.RotateTowards(model.localRotation, target, turnSpeed * Time.deltaTime);
    }

    void UpdateBlink()
    {
        bool blinking = Time.time < blinkUntil;
        bool show = !blinking || Mathf.Repeat(Time.time * blinkRate, 1f) < 0.5f;
        foreach (var r in modelRenderers)
            if (r != null && r != screen && !IsFlame(r.transform)) r.enabled = show;

        SetScreen(Time.time < hurtUntil ? screenHurt : screenNormal);
    }

    bool IsFlame(Transform t)
    {
        if (flames == null) return false;
        foreach (var f in flames) if (f != null && t.IsChildOf(f)) return true;
        return false;
    }

    void SetScreen(Color c)
    {
        if (screen == null) return;
        screen.GetPropertyBlock(block);
        block.SetColor(BaseColor, c);
        block.SetColor(EmissionColor, c * screenIntensity);
        screen.SetPropertyBlock(block);
    }

    void HandleHit()
    {
        blinkUntil = Time.time + blinkSeconds;
        hurtUntil = Time.time + hurtScreenSeconds;
        if (screen == null) Debug.LogWarning("PlayerVisual: falta asignar la Pantalla (UNIT-404 > Conectar modelo 3D al prefab).");
    }

    void HandleRespawn()
    {
        blinkUntil = -1f;
        hurtUntil = -1f;
    }
}
