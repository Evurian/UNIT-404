using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla de Logros (GDD 11.6): los nueve logros, cuales se consiguieron y como se consigue cada uno.
// Como el menu de Opciones, no cambia las escenas: agrega un boton "Logros" abajo a la derecha en el Inicio y en
// la Pausa, copiando un boton que ya existe.
public class MenuLogros : MonoBehaviour
{
    public const string NombreBoton = "BotonLogros";

    static MenuLogros instancia;
    public static MenuLogros Instancia => instancia;

    static readonly Color Tinta = new Color(0.16f, 0.11f, 0.07f);
    static readonly Color Apagado = new Color(0.16f, 0.11f, 0.07f, 0.72f);
    static readonly Color Oro = new Color32(0xB5, 0x6A, 0x0A, 0xFF);

    // Cada logro con su forma de conseguirlo, en el orden de la tabla del GDD.
    public static readonly (string nombre, string como)[] Lista =
    {
        (AchievementRules.FirstFlight, "Terminar el nivel 1"),
        (AchievementRules.Flawless, "Terminar un nivel con 100 % de puntaje"),
        (AchievementRules.Collector, "Reunir los 8 glifos de un nivel"),
        (AchievementRules.Ghost, "Terminar un nivel sin que se complete ningún ritual"),
        (AchievementRules.Switch, "Cancelar 5 rituales"),
        (AchievementRules.Administrator, "Llegar al portal con 10 o más de combustible"),
        (AchievementRules.GodHunter, "Vencer a los siete guardianes"),
        (AchievementRules.FullArchivist, "Reunir todos los glifos del juego"),
        (AchievementRules.NextChapter, "Terminar el juego"),
    };

    GameObject panel;
    GameObject panelPausa;
    TMP_FontAsset fuente;
    Sprite pergamino;
    Button modelo;

    public bool Abierto => panel != null && panel.activeSelf;
    public GameObject Panel => panel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() => Asegurar();

    public static MenuLogros Asegurar()
    {
        if (instancia == null)
        {
            var go = new GameObject("MenuLogros");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<MenuLogros>();
        }
        return instancia;
    }

    void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        SceneManager.sceneLoaded += AlCargar;
        Insertar();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        if (instancia == this) instancia = null;
    }

    void AlCargar(Scene escena, LoadSceneMode modo) => Insertar();

    public void Insertar()
    {
        if (panel != null) Destroy(panel);
        panel = null;
        panelPausa = null;

        GameObject creditos = GameObject.Find("BotonCreditos");
        if (creditos != null) Boton(creditos.GetComponent<Button>(), creditos.transform.parent, null);

        PauseMenu pausa = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (pausa != null && pausa.panel != null)
        {
            Transform reiniciar = pausa.panel.transform.Find("BotonReiniciar");
            if (reiniciar != null) Boton(reiniciar.GetComponent<Button>(), pausa.panel.transform, pausa.panel);
        }
    }

    void Boton(Button copia, Transform padre, GameObject desdePausa)
    {
        if (copia == null || padre.Find(NombreBoton) != null) return;
        var go = Instantiate(copia.gameObject, padre);
        go.name = NombreBoton;
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);
        r.anchoredPosition = new Vector2(-90f, 70f);
        r.sizeDelta = new Vector2(320f, r.sizeDelta.y);
        var b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(() => Abrir(desdePausa));
        var t = go.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = "Logros";
        modelo = b;
    }

    public void Abrir(GameObject desdePausa = null)
    {
        if (panel != null) Destroy(panel);      // se arma cada vez: muestra lo conseguido hasta ahora
        Armar();
        panelPausa = desdePausa;
    }

    public void Cerrar()
    {
        if (panel != null) panel.SetActive(false);
        panelPausa = null;
    }

    void Update()
    {
        if (Abierto && panelPausa != null && !panelPausa.activeInHierarchy) Cerrar();   // se cerro la pausa con Esc
    }

    void Armar()
    {
        TMP_Text muestra = modelo != null ? modelo.GetComponentInChildren<TMP_Text>() : null;
        fuente = muestra != null ? muestra.font : TMP_Settings.defaultFontAsset;
        var img = modelo != null ? modelo.GetComponent<Image>() : null;
        pergamino = img != null ? img.sprite : null;

        var go = new GameObject("LogrosCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        panel = go;

        RectTransform fondo = Rect("Fondo", go.transform, Vector2.zero, Vector2.zero);
        fondo.anchorMin = Vector2.zero; fondo.anchorMax = Vector2.one;
        fondo.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        RectTransform tarjeta = Rect("Tarjeta", fondo, Vector2.zero, new Vector2(1320f, 1000f));
        var t = tarjeta.gameObject.AddComponent<Image>();
        t.sprite = pergamino; t.type = pergamino != null ? Image.Type.Sliced : Image.Type.Simple;
        if (pergamino == null) t.color = new Color(0.86f, 0.77f, 0.58f);

        List<string> tengo = SaveSystem.LoadAchievements();
        int cuantos = 0;
        foreach (var l in Lista) if (tengo.Contains(l.nombre)) cuantos++;

        Texto(tarjeta, "Titulo", "Logros", 70, new Vector2(0f, 420f), new Vector2(900f, 90f), Tinta, TextAlignmentOptions.Center);
        Texto(tarjeta, "Cuenta", cuantos + " de " + Lista.Length + " conseguidos", 32, new Vector2(0f, 355f), new Vector2(900f, 44f), Oro, TextAlignmentOptions.Center);

        for (int i = 0; i < Lista.Length; i++)
        {
            var (nombre, como) = Lista[i];
            bool logrado = tengo.Contains(nombre);
            if (!logrado && nombre == AchievementRules.Switch && SaveSystem.RitualsInterrupted < AchievementRules.RitualsForSwitch)
                como += " (" + SaveSystem.RitualsInterrupted + " de " + AchievementRules.RitualsForSwitch + ")";

            RectTransform fila = Rect("Logro_" + i, tarjeta, new Vector2(0f, 285f - i * 70f), new Vector2(1180f, 66f));
            fila.gameObject.AddComponent<Image>().color = logrado ? new Color(1f, 0.72f, 0.2f, 0.3f) : new Color(0f, 0f, 0f, 0.07f);
            // sello: rombo dorado relleno si se consiguio, hueco si no
            RectTransform sello = Rect("Sello", fila, new Vector2(-545f, 0f), new Vector2(30f, 30f));
            sello.localRotation = Quaternion.Euler(0f, 0f, 45f);
            sello.gameObject.AddComponent<Image>().color = logrado ? Oro : Apagado;
            if (!logrado) Rect("Hueco", sello, Vector2.zero, new Vector2(20f, 20f)).gameObject.AddComponent<Image>().color = new Color(0.86f, 0.77f, 0.58f, 1f);

            Texto(fila, "Nombre", nombre, 33, new Vector2(-300f, 0f), new Vector2(420f, 50f), logrado ? Tinta : Apagado, TextAlignmentOptions.Left);
            Texto(fila, "Como", como, 21, new Vector2(165f, 0f), new Vector2(560f, 60f), logrado ? Tinta : Apagado, TextAlignmentOptions.Left);
            Texto(fila, "Estado", logrado ? "Conseguido" : "Pendiente", 25, new Vector2(500f, 0f), new Vector2(160f, 50f), logrado ? Oro : Apagado, TextAlignmentOptions.Right);
        }

        var volver = Instantiate(modelo.gameObject, tarjeta);
        volver.name = "BotonVolver";
        var vr = (RectTransform)volver.transform;
        vr.anchorMin = vr.anchorMax = vr.pivot = new Vector2(0.5f, 0.5f);
        vr.anchoredPosition = new Vector2(0f, -420f);
        var vb = volver.GetComponent<Button>();
        vb.onClick = new Button.ButtonClickedEvent();
        vb.onClick.AddListener(Cerrar);
        var vt = volver.GetComponentInChildren<TMP_Text>();
        if (vt != null) vt.text = "Volver";
    }

    static RectTransform Rect(string nombre, Transform padre, Vector2 pos, Vector2 tam)
    {
        var rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    void Texto(Transform padre, string nombre, string texto, float tam, Vector2 pos, Vector2 caja, Color color, TextAlignmentOptions al)
    {
        var t = Rect(nombre, padre, pos, caja).gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = texto; t.fontSize = tam; t.color = color; t.alignment = al;
        t.raycastTarget = false;
    }
}
