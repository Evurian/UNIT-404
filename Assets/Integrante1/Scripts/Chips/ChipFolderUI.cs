using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Carpeta de chips (GDD 6). E la abre y la cierra en cualquier momento del nivel; junto a un punto de control
// E activa la terminal (PlayerRespawn guarda y abre la carpeta). Si el jugador tiene mas de 3 chips, tambien
// se abre al empezar el nivel. El tiempo se detiene mientras esta abierta.
// Usa el estilo pergamino del HUD: los sprites y fuentes se asignan con UNIT-404 > Actualizar prefab del jugador.
// Corre antes que PauseMenu para que Esc cierre la carpeta y despues abra la pausa.
[DefaultExecutionOrder(-100)]
public class ChipFolderUI : MonoBehaviour
{
    public bool openAtLevelStart = true;
    public KeyCode closeKey = KeyCode.E;

    [Header("Estilo (Integrante 4)")]
    public Sprite panelSprite;
    public Sprite sheetSprite;
    public Sprite slotSprite;
    public TMP_FontAsset bodyFont;
    public TMP_FontAsset titleFont;

    static readonly Color Parchment = new Color32(0xDB, 0xC5, 0x94, 0xFF);
    static readonly Color Ink = new Color32(0x29, 0x1C, 0x12, 0xFF);

    ChipLoadout loadout;
    PlayerRespawn respawn;
    GameObject canvas;
    int selectedSlot;
    int openedFrame = -1;
    int closedFrame = -1;
    bool levelCompleted;
    float savedTimeScale = 1f;
    CursorLockMode savedLock;
    bool savedCursorVisible;

    public bool IsOpen { get; private set; }

    // Evita que la misma E que cierra la carpeta la vuelva a abrir en el punto de control.
    public bool ClosedThisFrame => closedFrame == Time.frameCount;

    IEnumerator Start()
    {
        loadout = GetComponent<ChipLoadout>();
        respawn = GetComponent<PlayerRespawn>();
        // Un frame despues: PauseMenu.Start pone el tiempo en 1 y reanudaria el juego con la carpeta abierta.
        yield return null;
        if (openAtLevelStart && loadout != null && loadout.Owned.Count > ChipLoadout.Slots) Open();
    }

    void OnEnable() => GameEvents.OnLevelCompleted += HandleLevelCompleted;

    void OnDisable()
    {
        GameEvents.OnLevelCompleted -= HandleLevelCompleted;
        if (IsOpen) Close();
    }

    void HandleLevelCompleted()
    {
        levelCompleted = true;
        if (IsOpen) Close();
    }

    void Update()
    {
        if (IsOpen)
        {
            if (Time.frameCount != openedFrame && (Input.GetKeyDown(closeKey) || Input.GetKeyDown(KeyCode.Escape))) Close();
        }
        else if (Input.GetKeyDown(closeKey)) TryOpen();
    }

    // Apertura con E fuera de una terminal. No actua en pausa, en "Sistema caido" ni tras completar el nivel.
    public bool TryOpen()
    {
        if (levelCompleted || Time.timeScale == 0f) return false;
        if (respawn != null && respawn.NearCheckpoint) return false;   // lo abre PlayerRespawn al guardar
        Open();
        return IsOpen;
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
        Build();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        closedFrame = Time.frameCount;
        Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
        Cursor.lockState = savedLock;
        Cursor.visible = savedCursorVisible;
        DestroyCanvas();
        loadout.Save();
    }

    // ---------- Interfaz ----------

    void Build()
    {
        DestroyCanvas();
        if (EventSystem.current == null)   // escenas de prueba sin interfaz
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        canvas = new GameObject("CarpetaDeChips", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = canvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 50;   // sobre el HUD (10)
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Velo oscuro: separa la carpeta del nivel y bloquea los clics a lo de atras.
        RectTransform veil = Rect("Velo", canvas.transform, Vector2.zero, Vector2.zero);
        veil.anchorMin = Vector2.zero;
        veil.anchorMax = Vector2.one;
        veil.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.02f, 0.6f);

        RectTransform panel = Rect("Panel", canvas.transform, Vector2.zero, new Vector2(1240f, 860f));
        Sliced(panel, panelSprite, Color.white, Ink);

        Text(panel, titleFont, "CARPETA DE CHIPS", 52, Parchment, new Vector2(0f, 362f), new Vector2(1100f, 70f));
        Text(panel, bodyFont, "1. Elige una ranura   2. Elige el chip que va en ella", 22, Parchment, new Vector2(0f, 305f), new Vector2(1100f, 34f));

        for (int i = 0; i < ChipLoadout.Slots; i++)
        {
            int slot = i;
            ChipInfo info = ChipCatalog.Get(loadout.GetSlot(i));
            string key = i < loadout.slotKeys.Length ? loadout.slotKeys[i].ToString() : "?";
            string name = string.IsNullOrEmpty(info.nombre) ? "(vacía)" : info.nombre;
            bool selected = selectedSlot == i;
            Button("Ranura" + (i + 1), panel, selected ? sheetSprite : slotSprite, selected ? Parchment : Ink,
                   new Vector2((i - 1) * 380f, 225f), new Vector2(350f, 100f),
                   () => { selectedSlot = slot; Build(); },
                   key + "\n" + name, 28, selected ? Ink : Parchment);
        }

        // Chips obtenidos en dos columnas (los 13 del catalogo caben sin desplazamiento).
        for (int i = 0; i < loadout.Owned.Count; i++)
        {
            ChipId id = loadout.Owned[i];
            ChipInfo info = ChipCatalog.Get(id);
            bool equipped = false;
            for (int s = 0; s < ChipLoadout.Slots; s++) equipped |= loadout.GetSlot(s) == id;

            var position = new Vector2(i % 2 == 0 ? -285f : 285f, 130f - (i / 2) * 70f);
            Button("Chip_" + id, panel, sheetSprite, equipped ? Color.white : new Color(0.82f, 0.82f, 0.82f), position, new Vector2(550f, 64f),
                   () => { loadout.Equip(selectedSlot, id); Build(); },
                   (equipped ? "• " : "") + info.nombre + "  [" + info.costo + " comb. · " + info.recarga + " s]\n<size=75%>" + info.efecto + "</size>",
                   22, Ink);
        }

        Button("Vaciar", panel, slotSprite, Ink, new Vector2(-200f, -375f), new Vector2(340f, 64f),
               () => { loadout.Equip(selectedSlot, ChipId.Ninguno); Build(); }, "Vaciar ranura", 26, Parchment);
        Button("Listo", panel, sheetSprite, Color.white, new Vector2(200f, -375f), new Vector2(340f, 64f),
               Close, "Listo (" + closeKey + ")", 26, Ink);
    }

    void DestroyCanvas()
    {
        if (canvas == null) return;
        canvas.SetActive(false);
        if (Application.isPlaying) Destroy(canvas);
        else DestroyImmediate(canvas);
        canvas = null;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    // Sin sprite asignado queda un fondo de color plano.
    static Image Sliced(RectTransform rect, Sprite sprite, Color tint, Color fallback)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = sprite != null ? tint : fallback;
        return image;
    }

    static TMP_Text Text(Transform parent, TMP_FontAsset font, string content, int size, Color color, Vector2 position, Vector2 box)
    {
        var text = Rect("Texto", parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.color = color;
        text.alignment = TextAlignmentOptions.Midline;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * 0.5f;
        text.raycastTarget = false;
        return text;
    }

    void Button(string name, Transform parent, Sprite sprite, Color tint, Vector2 position, Vector2 size,
                UnityEngine.Events.UnityAction onClick, string label, int fontSize, Color textColor)
    {
        RectTransform rect = Rect(name, parent, position, size);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = Sliced(rect, sprite, tint, tint == Color.white ? Parchment : tint);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.92f, 0.7f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        Text(rect, bodyFont, label, fontSize, textColor, Vector2.zero, size - new Vector2(32f, 14f));
    }
}
