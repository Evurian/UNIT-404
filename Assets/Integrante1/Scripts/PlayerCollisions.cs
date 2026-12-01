using UnityEngine;

public class PlayerCollisions : MonoBehaviour
{
    public float maxLandingSpeed = 3f;
    public float maxLandingAngle = 35f;
    public float contaminationInterval = 2f;
    public float ringImpulse = 12f;

    PlayerHealth health;
    FuelSystem fuel;
    SfxPlayer sfx;
    Rigidbody rb;
    ChipAbilities abilities;
    ChipLoadout loadout;
    PlayerRespawn respawn;
    PlayerProgress progress;
    float contaminationTimer;
    bool levelCompleted;
    int projectileLayer;

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        fuel = GetComponent<FuelSystem>();
        sfx = GetComponent<SfxPlayer>();
        rb = GetComponent<Rigidbody>();
        projectileLayer = LayerMask.NameToLayer("Proyectil");
    }

    void Start()
    {
        abilities = GetComponent<ChipAbilities>();
        loadout = GetComponent<ChipLoadout>();
        respawn = GetComponent<PlayerRespawn>();
        progress = GetComponent<PlayerProgress>();
    }

    void OnCollisionEnter(Collision collision)
    {
        string tag = collision.collider.tag;

        if (tag == Tags.Obstaculo)
        {
            Hit();   // la Embestida no protege contra Obstaculos
        }
        else if (tag == Tags.Enemigo || tag == Tags.Jefe)
        {
            HitByEnemy(collision.collider);
        }
        else if (tag == Tags.Plataforma)
        {
            float speed = collision.relativeVelocity.magnitude;
            float angle = Vector3.Angle(transform.up, Vector3.up);
            if (!levelCompleted && speed < maxLandingSpeed && angle < maxLandingAngle)
            {
                levelCompleted = true;
                GameEvents.RaiseLevelCompleted();
                if (sfx != null) sfx.Play(sfx.victoria);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        string tag = other.tag;

        if (tag == Tags.Fragmento)
        {
            fuel.AddFuel(1f);
            Destroy(other.gameObject);
            if (sfx != null) sfx.Play(sfx.recarga);
        }
        else if (tag == Tags.Propulsor)
        {
            rb.AddForce(other.transform.up * ringImpulse, ForceMode.Impulse);
            if (sfx != null) sfx.Play(sfx.impulso);
        }
        else if (tag == Tags.Contaminacion)
        {
            contaminationTimer = 0f;
        }
        else if (tag == Tags.Checkpoint)
        {
            if (respawn != null) respawn.EnterCheckpoint(other);
        }
        else if (tag == Tags.Glifo)
        {
            if (progress != null) progress.CollectGlyph(other.gameObject);
        }
        else if (tag == Tags.Chip)
        {
            var pickup = other.GetComponentInParent<ChipPickup>();
            if (pickup != null && loadout != null)
            {
                loadout.Grant(pickup.chip);
                Destroy(pickup.gameObject);
                if (sfx != null) sfx.Play(sfx.chip);
            }
            else Debug.LogWarning("Objeto con tag Chip sin ChipPickup: " + other.name);
        }
        else if (tag == Tags.Enemigo || tag == Tags.Jefe)
        {
            // Proyectiles y golpes enemigos hechos con triggers.
            HitByEnemy(other);
        }
        // Observador: lo maneja el script del Integrante 2.
    }

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag(Tags.Contaminacion)) return;

        contaminationTimer += Time.deltaTime;
        if (contaminationTimer >= contaminationInterval)
        {
            contaminationTimer = 0f;
            Hit();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(Tags.Contaminacion)) contaminationTimer = 0f;
        else if (other.CompareTag(Tags.Checkpoint) && respawn != null) respawn.ExitCheckpoint(other);
    }

    void HitByEnemy(Collider other)
    {
        if (abilities != null)
        {
            // Embestida: dana al enemigo que toca y UNIT-404 no recibe el golpe.
            if (abilities.IsRamming && other.gameObject.layer != projectileLayer)
            {
                abilities.RamHit(other);
                return;
            }
            // Escudo espejo: los proyectiles no hacen dano mientras esta activo.
            if (abilities.IsShielded && other.gameObject.layer == projectileLayer) return;
        }
        Hit();
    }

    void Hit()
    {
        if (health.TakeHit() && sfx != null) sfx.Play(sfx.dano);
    }
}
