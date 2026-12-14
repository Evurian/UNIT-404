using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu de Opciones (GDD 11.1 y 11.7): volumen de musica, efectos y voz de Ada (Volumenes) y la lista de
// controles. No cambia las escenas del Integrante 4: al cargarse una escena agrega el boton "Opciones"
// copiando un boton que ya existe, con su mismo aspecto:
//   Inicio  entre "Creditos" y "Salir" (Salir baja un lugar)
//   Pausa   entre "Reiniciar nivel" e "Ir al inicio" (los botones se juntan un poco)
// El panel se arma la primera vez que se abre, con la tipografia y el pergamino de ese boton.
public class MenuOpciones : MonoBehaviour
{
    public const string NombreBoton = "BotonOpciones";
    const float BajadaRotulo = 56f;

    static MenuOpciones instancia;
    public static MenuOpciones Instancia => instancia;

    GameObject panel;
    GameObject panelPausa;          // si se abrio desde la pausa: al cerrarse la pausa se cierra tambien
    TMP_FontAsset fuente;
    Sprite pergamino;
    Button modelo;

    public bool Abierto => panel != null && panel.activeSelf;
    public GameObject Panel => panel;

    static readonly Color Tinta = new Color(0.16f, 0.11f, 0.07f);
    static readonly Color Ambar = new Color32(0xFF, 0x9A, 0x2E, 0xFF);

    const string Controles =
        "<b>Espacio</b>   impulsar\n" +
        "<b>A / D</b>   girar      <b>W / S</b>   inclinar (3D)\n" +
        "<b>J, K, L</b>   chips de la carpeta\n" +
        "<b>Q</b>   fijar objetivo (3D)\n" +
        "<b>E</b>   punto de control y carpeta de chips\n" +
        "<b>Esc</b>   pausa";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() => Asegurar();

    public static MenuOpciones Asegurar()
    {
        if (instancia == null)
        {
            var go = new GameObject("MenuOpciones");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<MenuOpciones>();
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

    // Busca el menu de inicio o el de pausa en las escenas abiertas y agrega el boton (una sola vez).
    public void Insertar()
    {
        panel = null;
        panelPausa = null;
        Transform creditos = Buscar("BotonCreditos"), salir = Buscar("BotonSalir");
        if (creditos != null && salir != null && creditos.parent.Find(NombreBoton) == null)
        {
            var c = (RectTransform)creditos; var s = (RectTransform)salir;
            Vector2 paso = s.anchoredPosition - c.anchoredPosition;
            Boton(creditos, s.anchoredPosition, null);
            s.anchoredPosition += paso;
            // El rotulo de la cultura y sus puntos bajan para que "Salir" no los tape.
            Bajar(Buscar("CulturaActual"));
            for (int i = 1; i <= 4; i++) Bajar(Buscar("Punto_" + i));
        }
        PauseMenu pausa = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (pausa != null && pausa.panel != null)
        {
            Transform p = pausa.panel.transform;
            Transform reanudar = p.Find("BotonReanudar"), reiniciar = p.Find("BotonReiniciar"), inicio = p.Find("BotonInicio");
            if (reiniciar != null && inicio != null && p.Find(NombreBoton) == null)
            {
                float y0 = reanudar != null ? ((RectTransform)reanudar).anchoredPosition.y + 25f : 85f;
                const float paso = 110f;
                if (reanudar != null) Mover(reanudar, y0);
                Mover(reiniciar, y0 - paso);
                Boton(reiniciar, new Vector2(((RectTransform)reiniciar).anchoredPosition.x, y0 - 2 * paso), pausa.panel);
                Mover(inicio, y0 - 3 * paso);
            }
        }
    }

    static void Bajar(Transform t)
    {
        if (t != null) ((RectTransform)t).anchoredPosition += new Vector2(0f, -BajadaRotulo);
    }

    static void Mover(Transform t, float y)
    {
        var r = (RectTransform)t;
        r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
    }

    static Transform Buscar(string nombre)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene e = SceneManager.GetSceneAt(i);
            if (!e.isLoaded) continue;
            foreach (GameObject raiz in e.GetRootGameObjects())
            {
                Transform t = BuscarEn(raiz.transform, nombre);
                if (t != null) return t;
            }
        }
        return null;
    }

    static Transform BuscarEn(Transform t, string nombre)
    {
        if (t.name == nombre) return t;
        foreach (Transform h in t)
        {
            Transform r = BuscarEn(h, nombre);
            if (r != null) return r;
        }
        return null;
    }

    void Boton(Transform copia, Vector2 pos, GameObject desdePausa)
    {
        var go = Instantiate(copia.gameObject, copia.parent);
        go.name = NombreBoton;
        ((RectTransform)go.transform).anchoredPosition = pos;
        var b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();          // sin los listeners del boton copiado
        b.onClick.AddListener(() => Abrir(desdePausa));
        var t = go.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = "Opciones";
        modelo = b;
    }

    public void Abrir(GameObject desdePausa = null)
    {
        if (panel == null) Armar();
        panelPausa = desdePausa;
        panel.SetActive(true);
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

    // ---------------------------------------------------------------- panel
    void Armar()
    {
        TMP_Text muestra = modelo != null ? modelo.GetComponentInChildren<TMP_Text>() : null;
        fuente = muestra != null ? muestra.font : TMP_Settings.defaultFontAsset;
        var img = modelo != null ? modelo.GetComponent<Image>() : null;
        pergamino = img != null ? img.sprite : null;

        var go = new GameObject("OpcionesCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;                                  // sobre el menu y la pausa
        var escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        panel = go;

        RectTransform fondo = Rect("Fondo", go.transform, Vector2.zero, Vector2.zero);
        fondo.anchorMin = Vector2.zero; fondo.anchorMax = Vector2.one;
        fondo.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);   // tapa los clics de atras

        RectTransform tarjeta = Rect("Tarjeta", fondo, new Vector2(0f, 0f), new Vector2(1040f, 860f));
        var t = tarjeta.gameObject.AddComponent<Image>();
        t.sprite = pergamino; t.type = pergamino != null ? Image.Type.Sliced : Image.Type.Simple;
        if (pergamino == null) t.color = new Color(0.86f, 0.77f, 0.58f);

        Texto(tarjeta, "Titulo", "Opciones", 78, new Vector2(0f, 345f), new Vector2(900f, 100f), TextAlignmentOptions.Center);
        Deslizador(tarjeta, "Musica", "Música", 225f, Volumenes.Musica, v => Volumenes.Poner(v, Volumenes.Efectos, Volumenes.Voz));
        Deslizador(tarjeta, "Efectos", "Efectos", 140f, Volumenes.Efectos, v => Volumenes.Poner(Volumenes.Musica, v, Volumenes.Voz));
        Deslizador(tarjeta, "Voz", "Voz de Ada", 55f, Volumenes.Voz, v => Volumenes.Poner(Volumenes.Musica, Volumenes.Efectos, v));

        Texto(tarjeta, "TituloControles", "Controles", 44, new Vector2(0f, -40f), new Vector2(900f, 60f), TextAlignmentOptions.Center);
        var lista = Texto(tarjeta, "Controles", Controles, 30, new Vector2(0f, -185f), new Vector2(820f, 230f), TextAlignmentOptions.Center);
        lista.lineSpacing = 8f;

        var volver = Instantiate(modelo != null ? modelo.gameObject : new GameObject("Volver", typeof(RectTransform), typeof(Image), typeof(Button)), tarjeta);
        volver.name = "BotonVolver";
        var vr = (RectTransform)volver.transform;
        vr.anchorMin = vr.anchorMax = vr.pivot = new Vector2(0.5f, 0.5f);
        vr.anchoredPosition = new Vector2(0f, -355f);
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

    TMP_Text Texto(Transform padre, string nombre, string texto, float tam, Vector2 pos, Vector2 caja, TextAlignmentOptions al)
    {
        var t = Rect(nombre, padre, pos, caja).gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = texto; t.fontSize = tam; t.color = Tinta; t.alignment = al;
        t.raycastTarget = false;
        return t;
    }

    Slider Deslizador(Transform padre, string nombre, string etiqueta, float y, float valor, UnityAction<float> alCambiar)
    {
        RectTransform fila = Rect(nombre, padre, new Vector2(0f, y), new Vector2(880f, 70f));
        Texto(fila, "Etiqueta", etiqueta, 40, new Vector2(-270f, 0f), new Vector2(320f, 60f), TextAlignmentOptions.Left);
        var porcentaje = Texto(fila, "Valor", "", 34, new Vector2(375f, 0f), new Vector2(130f, 60f), TextAlignmentOptions.Right);

        RectTransform barra = Rect("Barra", fila, new Vector2(90f, 0f), new Vector2(440f, 18f));
        barra.gameObject.AddComponent<Image>().color = new Color(Tinta.r, Tinta.g, Tinta.b, 0.45f);
        RectTransform zona = Rect("Zona", barra, Vector2.zero, Vector2.zero);
        zona.anchorMin = Vector2.zero; zona.anchorMax = Vector2.one;
        RectTransform relleno = Rect("Relleno", zona, Vector2.zero, Vector2.zero);
        relleno.gameObject.AddComponent<Image>().color = Ambar;
        RectTransform zonaAsa = Rect("ZonaAsa", barra, Vector2.zero, new Vector2(-30f, 0f));
        zonaAsa.anchorMin = Vector2.zero; zonaAsa.anchorMax = Vector2.one;
        RectTransform asa = Rect("Asa", zonaAsa, Vector2.zero, new Vector2(30f, 22f));
        var asaImg = asa.gameObject.AddComponent<Image>();
        asaImg.color = Tinta;

        var s = barra.gameObject.AddComponent<Slider>();
        s.fillRect = relleno;
        s.handleRect = asa;
        s.targetGraphic = asaImg;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.value = valor;
        porcentaje.text = Mathf.RoundToInt(valor * 100f) + " %";
        s.onValueChanged.AddListener(v => porcentaje.text = Mathf.RoundToInt(v * 100f) + " %");
        s.onValueChanged.AddListener(alCambiar);
        return s;
    }
}
