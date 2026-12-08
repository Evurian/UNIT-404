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
    public Sprite[] icons;   // medallones chip_<ChipId>, chip_Vacio y chip_Aro

    static readonly Color Parchment = new Color32(0xDB, 0xC5, 0x94, 0xFF);
    static readonly Color Ink = new Color32(0x29, 0x1C, 0x12, 0xFF);

    ChipLoadout loadout;
    PlayerRespawn respawn;
    GameObject canvas;
    int selectedSlot;
    ChipId focused;
    TMP_Text nameText, statsText, effectText;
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
        focused = loadout.GetSlot(selectedSlot);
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

        // Carta de pergamino con cabecera oscura, como el HUD.
        RectTransform card = Rect("Panel", canvas.transform, Vector2.zero, new Vector2(880f, 1000f));
        Sliced(card, sheetSprite, Color.white, Parchment);
        RectTransform header = Rect("Cabecera", card, new Vector2(0f, 420f), new Vector2(820f, 120f));
        Sliced(header, panelSprite, Color.white, Ink);
        Text(header, titleFont, "CHIPS", 64, Parchment, Vector2.zero, new Vector2(700f, 90f));

        // Las 3 ranuras con su tecla.
        for (int i = 0; i < ChipLoadout.Slots; i++)
        {
            int slot = i;
            ChipId id = loadout.GetSlot(i);
            var position = new Vector2((i - 1) * 220f, 268f);
            if (selectedSlot == i) Picture(card, "Aro", position, 180f);
            Medal("Ranura" + (i + 1), card, id, position, 150f, id,
                  () => { selectedSlot = slot; focused = loadout.GetSlot(slot); Build(); });
            KeyBadge(card, i, position + new Vector2(56f, -52f), 58f);
        }

        RectTransform line = Rect("Separador", card, new Vector2(0f, 162f), new Vector2(760f, 4f));
        line.gameObject.AddComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.6f);

        // Coleccion: todo el catalogo; lo que falta conseguir queda apagado.
        var all = (ChipId[])System.Enum.GetValues(typeof(ChipId));
        for (int i = 1; i < all.Length; i++)   // 0 es Ninguno
        {
            ChipId id = all[i];
            int n = i - 1, row = n < 5 ? 0 : n < 9 ? 1 : 2;
            int column = n < 5 ? n : (n - 5) % 4;
            int perRow = row == 0 ? 5 : 4;
            var position = new Vector2((column - (perRow - 1) / 2f) * 150f, 92f - row * 124f);

            if (!loadout.Has(id))
            {
                Picture(card, "Vacio", position, 108f).color = new Color(1f, 1f, 1f, 0.35f);
                continue;
            }
            if (focused == id) Picture(card, "Aro", position, 132f);
            Medal("Chip_" + id, card, id, position, 108f, id,
                  () => { loadout.Equip(selectedSlot, id); focused = id; Build(); });
            for (int s = 0; s < ChipLoadout.Slots; s++)
                if (loadout.GetSlot(s) == id) KeyBadge(card, s, position + new Vector2(42f, 38f), 44f);
        }

        // Ficha del chip senalado: nombre, coste y una linea.
        nameText = Text(card, titleFont, "", 46, Ink, new Vector2(0f, -238f), new Vector2(780f, 56f));
        statsText = Text(card, bodyFont, "", 22, Ink, new Vector2(0f, -290f), new Vector2(780f, 30f));
        effectText = Text(card, bodyFont, "", 24, Ink, new Vector2(0f, -340f), new Vector2(780f, 56f));
        Describe(focused);

        Button("Vaciar", card, slotSprite, Ink, new Vector2(-190f, -430f), new Vector2(320f, 64f),
               () => { loadout.Equip(selectedSlot, ChipId.Ninguno); focused = ChipId.Ninguno; Build(); }, "Quitar", 26, Parchment);
        Button("Listo", card, slotSprite, Ink, new Vector2(190f, -430f), new Vector2(320f, 64f),
               Close, "Listo (" + closeKey + ")", 26, Parchment);
    }

    void Describe(ChipId id)
    {
        ChipInfo info = ChipCatalog.Get(id);
        bool empty = id == ChipId.Ninguno;
        nameText.text = (empty ? "Ranura libre" : info.nombre).ToUpperInvariant();
        statsText.text = empty ? "" : "Combustible " + info.costo + "   ·   Recarga " + info.recarga + " s";
        effectText.text = empty ? "Elige un medallón" : info.efecto;
    }

    Sprite Icon(string name)
    {
        if (icons != null)
            foreach (Sprite icon in icons)
                if (icon != null && icon.name == "chip_" + name) return icon;
        return null;
    }

    Image Picture(Transform parent, string icon, Vector2 position, float size)
    {
        var image = Rect(icon, parent, position, new Vector2(size, size)).gameObject.AddComponent<Image>();
        image.sprite = Icon(icon);
        image.raycastTarget = false;
        if (image.sprite == null) image.color = new Color(Ink.r, Ink.g, Ink.b, 0.5f);
        return image;
    }

    // Medallon pulsable: al pasar el raton muestra su ficha.
    void Medal(string objectName, Transform parent, ChipId id, Vector2 position, float size, ChipId describes,
               UnityEngine.Events.UnityAction onClick)
    {
        Image image = Picture(parent, id == ChipId.Ninguno ? "Vacio" : id.ToString(), position, size);
        image.name = objectName;
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Style(button);
        button.onClick.AddListener(onClick);

        var trigger = image.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => Describe(describes));
        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => Describe(focused));
        trigger.triggers.Add(enter);
        trigger.triggers.Add(exit);
    }

    void KeyBadge(Transform parent, int slot, Vector2 position, float size)
    {
        Image badge = Picture(parent, "Vacio", position, size);
        string key = slot < loadout.slotKeys.Length ? loadout.slotKeys[slot].ToString() : "?";
        Text(badge.transform, titleFont, key, (int)(size * 0.55f), Parchment, Vector2.zero, new Vector2(size, size) * 0.7f);
    }

    static void Style(Button button)
    {
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.92f, 0.7f);
        colors.selectedColor = Color.white;
        button.colors = colors;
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
        button.targetGraphic = Sliced(rect, sprite, tint, tint);
        Style(button);
        button.onClick.AddListener(onClick);
        Text(rect, bodyFont, label, fontSize, textColor, Vector2.zero, size - new Vector2(32f, 14f));
    }
}
