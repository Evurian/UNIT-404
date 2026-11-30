using UnityEngine;

// HUD temporal hasta que el Integrante 4 conecte el real (HudView / HudExtrasView).
public class DebugHud : MonoBehaviour
{
    int lives;
    int score;
    float fuel;
    int glyphs, glyphsTotal;
    int checkpoint = -1;

    ChipLoadout loadout;
    TargetLock targetLock;
    PlayerRespawn respawn;

    void OnEnable()
    {
        GameEvents.OnLivesChanged += SetLives;
        GameEvents.OnScoreChanged += SetScore;
        GameEvents.OnFuelChanged += SetFuel;
        GameEvents.OnGlyphsChanged += SetGlyphs;
        GameEvents.OnCheckpointActivated += SetCheckpoint;
    }

    void OnDisable()
    {
        GameEvents.OnLivesChanged -= SetLives;
        GameEvents.OnScoreChanged -= SetScore;
        GameEvents.OnFuelChanged -= SetFuel;
        GameEvents.OnGlyphsChanged -= SetGlyphs;
        GameEvents.OnCheckpointActivated -= SetCheckpoint;
    }

    void SetLives(int v) { lives = v; }
    void SetScore(int v) { score = v; }
    void SetFuel(float v) { fuel = v; }
    void SetGlyphs(int c, int t) { glyphs = c; glyphsTotal = t; }
    void SetCheckpoint(int i) { checkpoint = i; }

    void OnGUI()
    {
        if (loadout == null) loadout = FindFirstObjectByType<ChipLoadout>();
        if (targetLock == null) targetLock = FindFirstObjectByType<TargetLock>();

        GUI.Label(new Rect(10, 10, 300, 25), "Vidas: " + lives);
        GUI.Label(new Rect(10, 30, 300, 25), "Puntaje: " + score + "%");
        GUI.Label(new Rect(10, 50, 300, 25), "Combustible: " + fuel.ToString("0.0"));
        GUI.Label(new Rect(10, 70, 300, 25), "Glifos: " + glyphs + " / " + glyphsTotal);
        GUI.Label(new Rect(10, 90, 300, 25), "Punto de control: " + (checkpoint < 0 ? "-" : (checkpoint + 1).ToString()));

        if (loadout != null)
        {
            for (int i = 0; i < ChipLoadout.Slots; i++)
            {
                ChipInfo info = ChipCatalog.Get(loadout.GetSlot(i));
                float cd = loadout.CooldownRemaining(i);
                string key = i < loadout.slotKeys.Length ? loadout.slotKeys[i].ToString() : "?";
                string text = key + ": " + (string.IsNullOrEmpty(info.nombre) ? "(vacia)" : info.nombre + " [" + info.costo + "]")
                              + (cd > 0f ? "  " + cd.ToString("0.0") + " s" : "");
                GUI.Label(new Rect(Screen.width / 2f - 240f + i * 165f, Screen.height - 35f, 160f, 25f), text);
            }
        }

        if (respawn == null) respawn = FindFirstObjectByType<PlayerRespawn>();
        if (respawn != null && respawn.NearCheckpoint && Time.timeScale > 0f)
            GUI.Box(new Rect(Screen.width / 2f - 130f, Screen.height / 2f + 60f, 260f, 26f), "E: activar terminal de archivo");

        // Marca del objetivo fijado (Q).
        if (targetLock != null && targetLock.Target != null && Camera.main != null)
        {
            Vector3 p = Camera.main.WorldToScreenPoint(TargetLock.CenterOf(targetLock.Target));
            if (p.z > 0f) GUI.Label(new Rect(p.x - 15f, Screen.height - p.y - 12f, 60f, 25f), "[ + ]");
        }
    }
}
