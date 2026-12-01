using UnityEngine;

// Carpeta de chips provisional (IMGUI). Se abre en los puntos de control con E y,
// si el jugador tiene mas de 3 chips, al empezar el nivel. El tiempo se detiene mientras esta abierta.
// El Integrante 4 puede reemplazarla por una pantalla final usando ChipLoadout.Owned / Equip.
public class ChipFolderUI : MonoBehaviour
{
    public bool openAtLevelStart = true;
    public KeyCode closeKey = KeyCode.E;

    ChipLoadout loadout;
    int selectedSlot;
    int openedFrame = -1;
    float savedTimeScale = 1f;
    CursorLockMode savedLock;
    bool savedCursorVisible;
    Vector2 scroll;

    public bool IsOpen { get; private set; }

    // Evita que la misma E que cierra la carpeta la vuelva a abrir en el punto de control.
    public bool ClosedThisFrame => closedFrame == Time.frameCount;
    int closedFrame = -1;

    void Start()
    {
        loadout = GetComponent<ChipLoadout>();
        if (openAtLevelStart && loadout != null && loadout.Owned.Count > ChipLoadout.Slots) Open();
    }

    public void Open()
    {
        if (IsOpen || loadout == null) return;
        IsOpen = true;
        openedFrame = Time.frameCount;
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        savedLock = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        closedFrame = Time.frameCount;
        Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
        Cursor.lockState = savedLock;
        Cursor.visible = savedCursorVisible;
        loadout.Save();
    }

    void Update()
    {
        if (IsOpen && Time.frameCount != openedFrame && Input.GetKeyDown(closeKey)) Close();
    }

    void OnDisable()
    {
        if (IsOpen) Close();
    }

    void OnGUI()
    {
        if (!IsOpen) return;

        const float w = 560f, h = 380f;
        var area = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        GUI.Box(area, "Carpeta de chips");
        GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 28f, w - 24f, h - 40f));

        GUILayout.Label("1. Elige una ranura   2. Elige el chip que va en ella");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < ChipLoadout.Slots; i++)
        {
            ChipInfo info = ChipCatalog.Get(loadout.GetSlot(i));
            string key = i < loadout.slotKeys.Length ? loadout.slotKeys[i].ToString() : "?";
            string label = key + ": " + (string.IsNullOrEmpty(info.nombre) ? "(vacia)" : info.nombre);
            bool on = GUILayout.Toggle(selectedSlot == i, label, "Button", GUILayout.Height(36f));
            if (on) selectedSlot = i;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(220f));
        foreach (ChipId id in loadout.Owned)
        {
            ChipInfo info = ChipCatalog.Get(id);
            string text = info.nombre + "   [" + info.costo + " comb. · " + info.recarga + " s]   " + info.efecto;
            if (GUILayout.Button(text, GUILayout.Height(26f))) loadout.Equip(selectedSlot, id);
        }
        GUILayout.EndScrollView();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Vaciar ranura", GUILayout.Height(30f))) loadout.Equip(selectedSlot, ChipId.Ninguno);
        if (GUILayout.Button("Listo (" + closeKey + ")", GUILayout.Height(30f))) Close();
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }
}
