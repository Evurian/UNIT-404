using System.Collections;
using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Full HUD (GDD 10): glyph progress, 3 chip slots, anomaly bar, lock-on mark, minimap and Ada panel.
// Chips, lock-on and glyphs come from Integrante 1 through GameEvents (ODD integracion S5c), the anomaly value
// from Integrante 2's Observer (ODD S53); Ada's lines are set through SetAdaMessage.
public class HudExtrasView : MonoBehaviour
{
    [System.Serializable]
    public class ChipSlot
    {
        public TMP_Text label;
        public Image cooldownOverlay;
    }

    public TMP_Text glyphText;
    public ChipSlot[] chipSlots = new ChipSlot[3];
    public RectTransform anomalyFill;
    public GameObject lockOnMarker;
    public GameObject minimapPanel;
    public TMP_Text adaText;

    // Last state Integrante 1 sent per slot, so the cooldown can drain without losing the label.
    string[] slotNames;
    int[] slotCosts;
    float[] cooldownLeft, cooldownTotal;
    string pendingObtained;

    // Slot pulsed by the last "new chip" animation, -1 if none (read by the tests).
    public int LastPulsedSlot { get; private set; } = -1;

    void OnEnable()
    {
        int n = chipSlots.Length;
        slotNames = new string[n];
        slotCosts = new int[n];
        cooldownLeft = new float[n];
        cooldownTotal = new float[n];
        pendingObtained = null;

        ShowGlyphs(0, 8);
        for (int i = 0; i < n; i++) SetChip(i, null, 0, 0f, 0f);
        SetAnomaly(0f);
        SetLockOn(false);
        SetAdaMessage("Ada: Sin mision activa.");

        GameEvents.OnChipSlotChanged += HandleChipSlotChanged;
        GameEvents.OnChipUsed += HandleChipUsed;
        GameEvents.OnChipObtained += HandleChipObtained;
        GameEvents.OnLockOnChanged += SetLockOn;
        GameEvents.OnGlyphsChanged += ShowGlyphs;
        GameEvents.OnAnomalyChanged += SetAnomaly;
    }

    void OnDisable()
    {
        GameEvents.OnChipSlotChanged -= HandleChipSlotChanged;
        GameEvents.OnChipUsed -= HandleChipUsed;
        GameEvents.OnChipObtained -= HandleChipObtained;
        GameEvents.OnLockOnChanged -= SetLockOn;
        GameEvents.OnGlyphsChanged -= ShowGlyphs;
        GameEvents.OnAnomalyChanged -= SetAnomaly;
    }

    void Update() => Tick(Time.deltaTime);

    // Drains the chip cooldowns by dt seconds.
    public void Tick(float dt)
    {
        if (cooldownLeft == null) return;
        for (int i = 0; i < cooldownLeft.Length; i++)
        {
            if (cooldownLeft[i] <= 0f) continue;
            cooldownLeft[i] = Mathf.Max(0f, cooldownLeft[i] - dt);
            RefreshSlot(i);
        }
    }

    void HandleChipSlotChanged(int slot, string chipName, int fuelCost)
    {
        if (slot < 0 || slot >= slotNames.Length) return;
        slotNames[slot] = chipName;
        slotCosts[slot] = fuelCost;
        RefreshSlot(slot);
        // ChipLoadout.Grant raises OnChipObtained before it equips the chip in a free slot.
        if (!string.IsNullOrEmpty(chipName) && chipName == pendingObtained)
        {
            pendingObtained = null;
            PlayChipObtained(slot);
        }
    }

    void HandleChipUsed(int slot, float cooldown)
    {
        if (slot < 0 || slot >= cooldownLeft.Length) return;
        cooldownLeft[slot] = cooldownTotal[slot] = Mathf.Max(0f, cooldown);
        RefreshSlot(slot);
    }

    void HandleChipObtained(string chipName) => pendingObtained = chipName;

    void RefreshSlot(int slot) => SetChip(slot, slotNames[slot], slotCosts[slot], cooldownLeft[slot], cooldownTotal[slot]);

    public void ShowGlyphs(int collected, int total)
    {
        if (glyphText != null) glyphText.text = "Glifos " + HudExtras.FormatGlyphs(collected, total);
    }

    public void SetChip(int slot, string chipName, int fuelCost, float cooldownRemaining, float cooldownTotal)
    {
        if (slot < 0 || slot >= chipSlots.Length || chipSlots[slot] == null) return;
        ChipSlot s = chipSlots[slot];
        if (s.label != null) s.label.text = HudExtras.ChipLabel(chipName, fuelCost);
        if (s.cooldownOverlay != null) s.cooldownOverlay.fillAmount = HudExtras.CooldownFraction(cooldownRemaining, cooldownTotal);
    }

    // New chip animation: the slot label pulses once (week 14).
    public void PlayChipObtained(int slot)
    {
        if (slot < 0 || slot >= chipSlots.Length || chipSlots[slot] == null || chipSlots[slot].label == null) return;
        LastPulsedSlot = slot;
        StartCoroutine(Pulse(chipSlots[slot].label.rectTransform));
    }

    IEnumerator Pulse(RectTransform target)
    {
        const float duration = 0.6f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            target.localScale = Vector3.one * UiAnimation.ChipPulse(t, duration, 1.4f);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    public void SetAnomaly(float percent)
    {
        if (anomalyFill == null) return;
        Vector2 max = anomalyFill.anchorMax;
        max.x = HudExtras.AnomalyFraction(percent);
        anomalyFill.anchorMax = max;
    }

    public void SetLockOn(bool active)
    {
        if (lockOnMarker != null) lockOnMarker.SetActive(active);
    }

    public void SetAdaMessage(string message)
    {
        if (adaText != null) adaText.text = message;
    }
}
