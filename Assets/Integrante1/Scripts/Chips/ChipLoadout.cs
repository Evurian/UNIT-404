using System.Collections.Generic;
using UnityEngine;

// Carpeta de 3 ranuras (GDD 6): J, K y L usan el chip de cada ranura.
// Cada uso cuesta combustible y activa la recarga del chip.
public class ChipLoadout : MonoBehaviour
{
    public const int Slots = 3;

    public KeyCode[] slotKeys = { KeyCode.J, KeyCode.K, KeyCode.L };

    // Anadido del Integrante 1: un chip no puede gastar la ultima unidad de combustible
    // (si no, usar un chip apagaria el propulsor y contaria como golpe).
    public bool keepLastFuelUnit = true;

    readonly List<ChipId> owned = new List<ChipId>();
    readonly ChipId[] equipped = new ChipId[Slots];
    // La recarga es del chip, no de la ranura: cambiarlo en la carpeta no la reinicia.
    readonly Dictionary<ChipId, float> readyAt = new Dictionary<ChipId, float>();

    FuelSystem fuel;
    ChipAbilities abilities;
    ChipFolderUI folder;

    public IReadOnlyList<ChipId> Owned => owned;
    public bool BatteryUsed { get; private set; }

    void Awake()
    {
        owned.AddRange(SaveSystem.LoadOwnedChips());
        if (!owned.Contains(ChipId.Pulso)) owned.Insert(0, ChipId.Pulso);

        ChipId[] saved = SaveSystem.LoadLoadout();
        for (int i = 0; i < Slots; i++)
            equipped[i] = owned.Contains(saved[i]) ? saved[i] : ChipId.Ninguno;
        if (System.Array.TrueForAll(equipped, c => c == ChipId.Ninguno)) equipped[0] = ChipId.Pulso;
    }

    void Start()
    {
        fuel = GetComponent<FuelSystem>();
        abilities = GetComponent<ChipAbilities>();
        folder = GetComponent<ChipFolderUI>();
        for (int i = 0; i < Slots; i++) RaiseSlot(i);
    }

    void Update()
    {
        if (folder != null && folder.IsOpen) return;
        if (Time.timeScale == 0f) return;   // pausa o pantalla "Sistema caido"

        for (int i = 0; i < Slots && i < slotKeys.Length; i++)
            if (Input.GetKeyDown(slotKeys[i])) TryUse(i);
    }

    public ChipId GetSlot(int slot) => equipped[slot];

    public float CooldownRemaining(int slot) =>
        readyAt.TryGetValue(equipped[slot], out float at) ? Mathf.Max(0f, at - Time.time) : 0f;

    public bool TryUse(int slot)
    {
        ChipId id = equipped[slot];
        if (id == ChipId.Ninguno || CooldownRemaining(slot) > 0f || abilities == null) return false;

        ChipInfo info = ChipCatalog.Get(id);
        if (id == ChipId.Bateria && BatteryUsed) return false;
        if (!abilities.CanActivate(id)) return false;

        if (info.costo > 0)
        {
            if (fuel == null) return false;
            float needed = keepLastFuelUnit ? info.costo + 0.01f : info.costo;
            if (fuel.fuel < needed) return false;
            fuel.TrySpend(info.costo);
        }

        if (id == ChipId.Bateria) BatteryUsed = true;
        abilities.Activate(id);
        readyAt[id] = Time.time + info.recarga;
        GameEvents.RaiseChipUsed(slot, info.recarga);
        return true;
    }

    // Recoger un chip: se agrega a la coleccion y entra en la primera ranura libre.
    public void Grant(ChipId id)
    {
        if (id == ChipId.Ninguno || !ChipCatalog.Exists(id) || owned.Contains(id)) return;
        owned.Add(id);
        GameEvents.RaiseChipObtained(ChipCatalog.Get(id).nombre);

        int free = System.Array.IndexOf(equipped, ChipId.Ninguno);
        if (free >= 0) Equip(free, id);
    }

    public bool Has(ChipId id) => owned.Contains(id);

    // Si el chip ya esta en otra ranura, se intercambian.
    public void Equip(int slot, ChipId id)
    {
        if (slot < 0 || slot >= Slots) return;
        if (id != ChipId.Ninguno && !owned.Contains(id)) return;

        int other = id == ChipId.Ninguno ? -1 : System.Array.IndexOf(equipped, id);
        if (other >= 0 && other != slot)
        {
            equipped[other] = equipped[slot];
            equipped[slot] = id;
            RaiseSlot(other);
        }
        equipped[slot] = id;
        RaiseSlot(slot);
    }

    public void OnCheckpoint() => BatteryUsed = false;

    public void Save() => SaveSystem.SaveChips(owned, equipped);

    void RaiseSlot(int slot)
    {
        ChipInfo info = ChipCatalog.Get(equipped[slot]);
        GameEvents.RaiseChipSlotChanged(slot, info.nombre, info.costo);
        GameEvents.RaiseChipUsed(slot, CooldownRemaining(slot));   // el HUD muestra la recarga del chip que quedo
    }
}
