using System.Collections;
using UnityEngine;

// Puntos de control y reaparicion (GDD 5.6 y 5.7).
// - Pasar por una terminal (tag Checkpoint) la marca como punto de reaparicion.
// - Activarla con E guarda posicion, combustible y chips, y abre la carpeta.
// - Sin vidas: vuelve al ultimo punto de control con 5 vidas y al menos 3 de combustible.
// - Sin combustible: cuenta como golpe y vuelve al ultimo punto de control.
// El puntaje del nivel conserva las penalizaciones.
public class PlayerRespawn : MonoBehaviour
{
    public const float MinRespawnFuel = 3f;

    public KeyCode interactKey = KeyCode.E;
    public float respawnDelay = 0.8f;
    public float spawnProtection = 1.5f;
    public bool reparacionAtFirstCheckpoint = true;   // Ada entrega Reparacion en el primer punto de control

    Rigidbody rb;
    PlayerHealth health;
    FuelSystem fuel;
    PlayerController controller;
    ChipLoadout loadout;
    ChipFolderUI folder;
    TargetLock targetLock;
    SfxPlayer sfx;

    Vector3 respawnPosition;
    float respawnFuel;
    Collider nearbyCheckpoint;
    bool respawning;
    bool restorePending;

    public int LastCheckpointIndex { get; private set; } = -1;

    // true mientras UNIT-404 esta dentro de una terminal (E la activa).
    public bool NearCheckpoint => nearbyCheckpoint != null;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        health = GetComponent<PlayerHealth>();
        fuel = GetComponent<FuelSystem>();
        controller = GetComponent<PlayerController>();
        loadout = GetComponent<ChipLoadout>();
        folder = GetComponent<ChipFolderUI>();
        targetLock = GetComponent<TargetLock>();
        sfx = GetComponent<SfxPlayer>();

        var start = GameObject.Find("PlayerStart");
        respawnPosition = start != null ? start.transform.position : transform.position;
        respawnFuel = fuel != null ? fuel.fuel : MinRespawnFuel;

        if (health != null) health.Died += HandleDied;
        if (fuel != null) fuel.OnFuelEmpty += HandleFuelEmpty;
    }

    void OnDestroy()
    {
        if (health != null) health.Died -= HandleDied;
        if (fuel != null) fuel.OnFuelEmpty -= HandleFuelEmpty;
    }

    void Update()
    {
        if (nearbyCheckpoint == null || respawning) return;
        if (folder != null && (folder.IsOpen || folder.ClosedThisFrame)) return;
        if (Input.GetKeyDown(interactKey)) Activate(nearbyCheckpoint);
    }

    // ---------- Puntos de control (los llama PlayerCollisions) ----------

    public void EnterCheckpoint(Collider checkpoint)
    {
        nearbyCheckpoint = checkpoint;
        int index = IndexOf(checkpoint);
        if (index >= LastCheckpointIndex)   // no retroceder si vuelve a pasar por el primero
        {
            LastCheckpointIndex = index;
            respawnPosition = StandPoint(checkpoint);
            if (fuel != null) respawnFuel = fuel.fuel;
        }
    }

    public void ExitCheckpoint(Collider checkpoint)
    {
        if (nearbyCheckpoint == checkpoint) nearbyCheckpoint = null;
    }

    public void Activate(Collider checkpoint)
    {
        LastCheckpointIndex = IndexOf(checkpoint);
        respawnPosition = StandPoint(checkpoint);
        if (fuel != null) respawnFuel = fuel.fuel;

        if (loadout != null)
        {
            if (reparacionAtFirstCheckpoint) loadout.Grant(ChipId.Reparacion);
            loadout.OnCheckpoint();
            loadout.Save();
        }
        if (sfx != null) sfx.Play(sfx.guardado);
        GameEvents.RaiseCheckpointActivated(LastCheckpointIndex);
        if (folder != null) folder.Open();
    }

    // "Checkpoint_1" -> 0, "Checkpoint_2" -> 1 (nombres de las escenas del Integrante 4).
    static int IndexOf(Collider checkpoint)
    {
        string name = checkpoint.name;
        int underscore = name.LastIndexOf('_');
        if (underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out int n)) return Mathf.Max(0, n - 1);
        return 0;
    }

    Vector3 StandPoint(Collider checkpoint)
    {
        Bounds b = checkpoint.bounds;
        float z = controller != null && controller.Mode == FlightMode.Mode2_5D ? 0f : b.center.z;
        return new Vector3(b.center.x, b.min.y + 1f, z);
    }

    // ---------- Reaparicion ----------

    void HandleDied()
    {
        StartCoroutine(RespawnRoutine(true));
    }

    void HandleFuelEmpty()
    {
        // El golpe por quedarse sin combustible ignora la invulnerabilidad.
        // Si fue el quinto golpe, HandleDied ya se encarga.
        health.TakeHit(true);
        if (health.lives > 0) StartCoroutine(RespawnRoutine(false));
    }

    // Para la pantalla "Sistema caido" del Integrante 4: caer al vacio es una muerte (GDD 5.6).
    public void RespawnNow(bool restoreLives = true)
    {
        StopAllCoroutines();
        respawning = false;
        DoRespawn(restoreLives);
    }

    IEnumerator RespawnRoutine(bool restoreLives)
    {
        restorePending |= restoreLives;
        if (respawning) yield break;
        respawning = true;
        if (controller != null) controller.thrustEnabled = false;
        health.SetInvulnerable(respawnDelay);   // sin golpes extra mientras cae
        yield return new WaitForSeconds(respawnDelay);
        DoRespawn(restorePending);
        respawning = false;
    }

    void DoRespawn(bool restoreLives)
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        Quaternion upright = controller != null && controller.Mode == FlightMode.Mode3D
            ? Quaternion.Euler(0f, transform.eulerAngles.y, 0f)
            : Quaternion.identity;
        rb.position = respawnPosition;
        rb.rotation = upright;
        transform.SetPositionAndRotation(respawnPosition, upright);

        if (restoreLives || health.lives <= 0) health.RestoreLives();
        restorePending = false;
        fuel.Refill(Mathf.Max(respawnFuel, MinRespawnFuel));
        if (controller != null) controller.thrustEnabled = true;
        health.SetInvulnerable(spawnProtection);
        if (targetLock != null) targetLock.Release();

        GameEvents.RaisePlayerRespawned();
    }
}
