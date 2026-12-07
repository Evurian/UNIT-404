using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Efecto de cada chip (GDD 6.1 y 6.2). ChipLoadout decide cuando se puede usar y cobra el combustible.
public class ChipAbilities : MonoBehaviour
{
    [Header("Pulso")]
    public GameObject pulseVisual;   // UNIT404_Pulso.fbx (lo asigna "Conectar modelo 3D")
    public float pulseDamage = 1f;
    public float tripleSpreadDeg = 15f;

    [Header("Reparacion")]
    public GameObject repairVisual;   // UNIT404_Reparacion.fbx, animado en Blender (lo asigna "Conectar modelo 3D")

    [Header("Embestida")]
    public float ramImpulse = 14f;
    public float ramDuration = 0.5f;
    public float ramDamage = 3f;

    [Header("Esquiva de fase")]
    public float dodgeImpulse = 10f;
    public float dodgeInvulnerable = 0.4f;

    [Header("Ralenti cronal")]
    public float chronoRadius = 8f;
    public float chronoFactor = 0.3f;
    public float chronoSeconds = 3f;

    [Header("Cronoespada")]
    public float swordRadius = 3f;
    public float swordHalfAngle = 70f;
    public float swordDamage = 4f;

    [Header("Onda de eco")]
    public float echoRadius = 8f;
    public float echoRitualRadius = 20f;
    public float echoStunSeconds = 2f;

    [Header("Escudo espejo")]
    public float shieldRadius = 1.6f;
    public float shieldSeconds = 1f;

    [Header("Llamarada")]
    public float flameRange = 5f;
    public float flameHalfAngle = 30f;
    public float flameSeconds = 1.2f;
    public float flameDamagePerSecond = 3f;

    [Header("Apoyo")]
    public float magnetRadius = 10f;
    public float magnetSeconds = 5f;
    public float magnetSpeed = 12f;
    public float visionSeconds = 8f;
    public float batteryFuel = 3f;

    Rigidbody rb;
    PlayerHealth health;
    FuelSystem fuel;
    PlayerController controller;
    TargetLock targetLock;

    float ramUntil = -1f;
    float shieldUntil = -1f;
    readonly HashSet<Object> reflected = new HashSet<Object>();

    public bool IsRamming => Time.time < ramUntil;
    public bool IsShielded => Time.time < shieldUntil;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        health = GetComponent<PlayerHealth>();
        fuel = GetComponent<FuelSystem>();
        controller = GetComponent<PlayerController>();
        targetLock = GetComponent<TargetLock>();
    }

    bool Planar => controller != null && controller.Mode == FlightMode.Mode2_5D;

    Vector3 Origin => transform.position;

    Transform LockedTarget => targetLock != null ? targetLock.Target : null;

    // Hacia el objetivo fijado (Q) o hacia el frente del robot.
    public Vector3 Aim()
    {
        Vector3 dir;
        if (LockedTarget != null) dir = TargetLock.CenterOf(LockedTarget) - Origin;
        else dir = controller != null ? controller.AimForward : transform.forward;
        if (Planar) dir.z = 0f;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
    }

    public bool CanActivate(ChipId id)
    {
        if (id == ChipId.Reparacion) return health != null && health.lives < PlayerHealth.MaxLives;
        if (id == ChipId.Bateria) return fuel != null && fuel.fuel < FuelSystem.MaxFuel;
        return true;
    }

    public void Activate(ChipId id)
    {
        switch (id)
        {
            case ChipId.Pulso:         Pulse(Aim()); break;
            case ChipId.PulsoTriple:   TriplePulse(); break;
            case ChipId.Reparacion:    health.Heal(1); RepairFx(); break;
            case ChipId.Embestida:     Ram(); break;
            case ChipId.EsquivaFase:   Dodge(); break;
            case ChipId.RalentiCronal: StartCoroutine(ChronoField()); break;
            case ChipId.Cronoespada:   Sword(); break;
            case ChipId.OndaEco:       Echo(); break;
            case ChipId.EscudoEspejo:  Shield(); break;
            case ChipId.Llamarada:     StartCoroutine(Flame()); break;
            case ChipId.Iman:          StartCoroutine(Magnet()); break;
            case ChipId.Vision:        GameEvents.RaiseVisionActivated(visionSeconds); break;
            case ChipId.Bateria:       fuel.AddFuel(batteryFuel); break;
        }
    }

    // Animacion de Blender; sin modelo queda la esfera verde provisional.
    void RepairFx()
    {
        if (ChipFx.PlayModel(repairVisual, transform) == null)
            ChipFx.Sphere(Origin, 1f, new Color(0.3f, 1f, 0.4f), 0.3f, transform);
    }

    // ---------- Disparos ----------

    void Pulse(Vector3 dir)
    {
        PulseProjectile.Spawn(Origin + dir * 0.8f, dir, pulseDamage, transform, LockedTarget, Planar, pulseVisual);
    }

    void TriplePulse()
    {
        Vector3 dir = Aim();
        Vector3 axis = Planar ? Vector3.forward : Vector3.up;
        Pulse(dir);
        Pulse(Quaternion.AngleAxis(tripleSpreadDeg, axis) * dir);
        Pulse(Quaternion.AngleAxis(-tripleSpreadDeg, axis) * dir);
    }

    // ---------- Movimiento ----------

    void Ram()
    {
        rb.AddForce(Aim() * ramImpulse, ForceMode.Impulse);
        ramUntil = Time.time + ramDuration;
        ChipFx.Sphere(Origin, 0.9f, new Color(1f, 0.6f, 0.1f), ramDuration, transform);
    }

    // PlayerCollisions llama aqui al tocar un Enemigo o Jefe durante la Embestida.
    public void RamHit(Collider other)
    {
        ChipDamage.Apply(other, ramDamage);
    }

    void Dodge()
    {
        Vector3 dir = controller != null ? controller.AimForward : transform.right;
        if (Planar) dir.z = 0f;
        rb.AddForce(dir.normalized * dodgeImpulse, ForceMode.Impulse);
        health.SetInvulnerable(dodgeInvulnerable);
        ChipFx.Sphere(Origin, 0.8f, new Color(0.7f, 0.7f, 1f), dodgeInvulnerable, transform);
    }

    // ---------- Area ----------

    IEnumerator ChronoField()
    {
        LocalTime.Begin(transform, chronoRadius, chronoFactor, chronoSeconds);
        ChipFx.Sphere(Origin, chronoRadius, new Color(0.9f, 0.8f, 0.3f), chronoSeconds, transform);

        // Las animaciones de enemigos y jefes dentro del campo tambien van lentas.
        var slowed = new Dictionary<Animator, float>();
        float end = Time.time + chronoSeconds;
        while (Time.time < end)
        {
            foreach (var anim in ChipDamage.InRadius<Animator>(Origin, chronoRadius, transform))
                if (!slowed.ContainsKey(anim)) { slowed[anim] = anim.speed; anim.speed *= chronoFactor; }
            yield return new WaitForSeconds(0.1f);
        }
        foreach (var pair in slowed)
            if (pair.Key != null) pair.Key.speed = pair.Value;
        LocalTime.Stop();
    }

    void Sword()
    {
        ChipDamage.Arc(Origin, Aim(), swordRadius, swordHalfAngle, swordDamage, transform);
        ChipFx.Sphere(Origin + Aim() * swordRadius * 0.5f, swordRadius * 0.5f, new Color(0.9f, 0.9f, 1f), 0.12f);
    }

    void Echo()
    {
        foreach (var s in ChipDamage.InRadius<IStunnable>(Origin, echoRadius, transform)) s.Stun(echoStunSeconds);
        foreach (var r in ChipDamage.InRadius<IRevealable>(Origin, echoRadius, transform)) r.Reveal(echoStunSeconds);
        foreach (var ritual in ChipDamage.InRadius<IRitual>(Origin, echoRitualRadius, transform))
            if (ritual.IsChanting) ritual.Interrupt();
        ChipFx.Sphere(Origin, echoRadius, new Color(0.5f, 0.3f, 1f), 0.25f);
    }

    void Shield()
    {
        shieldUntil = Time.time + shieldSeconds;
        reflected.Clear();
        ChipFx.Sphere(Origin, shieldRadius, new Color(0.8f, 0.95f, 1f), shieldSeconds, transform);
    }

    void FixedUpdate()
    {
        if (!IsShielded) return;

        // Escudo espejo: devuelve los proyectiles hacia el objetivo fijado o por donde vinieron.
        foreach (var c in Physics.OverlapSphere(Origin, shieldRadius, ~0, QueryTriggerInteraction.Collide))
        {
            if (c.transform.IsChildOf(transform)) continue;
            Object key = c.attachedRigidbody != null ? (Object)c.attachedRigidbody : c;
            if (reflected.Contains(key)) continue;

            var reflectable = c.GetComponentInParent<IReflectable>();
            Vector3 away = (c.bounds.center - Origin).normalized;
            Vector3 dir = LockedTarget != null ? (TargetLock.CenterOf(LockedTarget) - c.bounds.center).normalized : away;
            if (Planar) dir.z = 0f;

            if (reflectable != null)
            {
                reflectable.Reflect(dir);
                reflected.Add(key);
            }
            else if (c.gameObject.layer == LayerMask.NameToLayer("Proyectil") && c.attachedRigidbody != null)
            {
                var body = c.attachedRigidbody;
                body.linearVelocity = dir * body.linearVelocity.magnitude;
                reflected.Add(key);
            }
        }
    }

    IEnumerator Flame()
    {
        float end = Time.time + flameSeconds;
        const float tick = 0.1f;
        while (Time.time < end)
        {
            Vector3 dir = Aim();
            ChipDamage.Arc(Origin, dir, flameRange, flameHalfAngle, flameDamagePerSecond * tick, transform);
            ChipFx.Sphere(Origin + dir * flameRange * 0.6f, flameRange * 0.3f, new Color(1f, 0.4f, 0.05f), tick);
            yield return new WaitForSeconds(tick);
        }
    }

    IEnumerator Magnet()
    {
        float end = Time.time + magnetSeconds;
        while (Time.time < end)
        {
            foreach (var c in Physics.OverlapSphere(Origin, magnetRadius, ~0, QueryTriggerInteraction.Collide))
            {
                if (!c.CompareTag(Tags.Fragmento) && !c.CompareTag(Tags.Glifo)) continue;
                c.transform.position = Vector3.MoveTowards(c.transform.position, Origin, magnetSpeed * Time.deltaTime);
            }
            yield return null;
        }
    }
}
