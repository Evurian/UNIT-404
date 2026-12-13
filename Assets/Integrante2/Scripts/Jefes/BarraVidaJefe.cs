using UnityEngine;
using UnityEngine.UI;

// Barra de vida del jefe (Integrante 2).
// Barra unica de los 8 jefes (docs/PENDIENTES.md): si la escena tiene la barra del Integrante 4 (BossBarView,
// la de los niveles 5-8; InsertarJefes la pone tambien en los niveles 1-4), esta la llena con los datos de su
// JefeBase: nombre, "Fase N", vida, y para los jefes con postura (Chiyou) una linea fina dorada debajo.
// BossBarView solo lee a los jefes del Integrante 3, asi que en estos niveles deja su barra oculta y quieta.
// Sin BossBarView (escenas de prueba) se crea la barra propia de antes, descrita a continuacion.
//
// Barra propia, arriba al centro de la pantalla: el hueco que deja libre el
// HUD del Integrante 4 (glifos arriba a la izquierda, panel de vidas arriba a la derecha, chips,
// minimapa y Ada abajo). Usa sus mismos marcos de pergamino (Assets/Integrante4/Art/UI) y su fuente.
//   - Aparece cuando el jefe se activa y se oculta si se reinicia (el jugador reaparece) o al vencerlo.
//   - Nombre a la izquierda y fase a la derecha; marca en la barra donde empieza cada fase.
//   - El dano se ve al momento y una franja clara baja detras, para notar cada golpe.
//   - Al cambiar de fase, aviso grande en el centro ("FASE 2" y el nombre de la fase).
//   - "VULNERABLE" mientras esta expuesto (castigo o aturdido); "QUEBRADO" con la postura rota.
//   - Jefes con postura (JefeBase.usaPostura, Chiyou): barra fina dorada bajo la vida. Se llena con
//     el dano; llena, el jefe queda quebrado y la barra se vacia mientras dura.
// Va en el prefab de cada jefe (CrearPrefabsJefes) y crea su propio Canvas al empezar.
[RequireComponent(typeof(JefeBase))]
public class BarraVidaJefe : MonoBehaviour
{
    [Header("Aspecto (sprites del HUD del Integrante 4; sin ellos se usan colores lisos)")]
    public Sprite marco;
    public Sprite fondoBarra;
    public Sprite relleno;
    public Color colorVida = new Color(0.85f, 0.18f, 0.12f);
    public Color colorRastro = new Color(1f, 0.92f, 0.7f);
    public Color colorTexto = new Color32(0xDB, 0xC5, 0x94, 0xFF);   // pergamino (UiSkin.Parchment)
    public Color colorVulnerable = new Color(0.45f, 0.95f, 1f);
    public Color colorPostura = new Color(1f, 0.78f, 0.25f);
    public Color colorQuebrado = new Color(1f, 0.95f, 0.75f);
    [Tooltip("Postura casi llena (a punto de quebrarse): se tine de este color. Distinto del marco crema para que se note.")]
    public Color colorAvisoPostura = new Color(1f, 0.32f, 0.08f);

    [Header("Tiempos")]
    [Tooltip("Segundos que la franja clara espera antes de bajar hasta la vida real.")]
    public float esperaRastro = 0.4f;
    [Tooltip("Fraccion de vida por segundo que baja la franja clara.")]
    public float velocidadRastro = 0.6f;
    [Tooltip("Segundos que se ve el aviso de cambio de fase.")]
    public float duracionAviso = 2.5f;

    public JefeBase Jefe { get; private set; }
    public bool Visible => Integrada ? vista.root != null && vista.root.activeSelf : panel != null && panel.activeSelf;
    public float FraccionMostrada => Integrada ? (vista.fill != null ? vista.fill.fillAmount : 0f)
                                             : rellenoVida != null ? rellenoVida.anchorMax.x : 0f;
    public float FraccionRastro => rellenoRastro != null ? rellenoRastro.anchorMax.x : 0f;
    public string TextoNombre => Integrada ? (vista.title != null ? vista.title.text : "") : textoNombre != null ? textoNombre.text : "";
    public string TextoFase => Integrada ? (vista.phase != null ? vista.phase.text : "") : textoFase != null ? textoFase.text : "";
    public bool AvisoVisible => aviso != null && aviso.activeSelf;
    public string TextoAviso => textoAviso != null ? textoAviso.text : "";
    public bool MarcaVulnerable => textoVulnerable != null && textoVulnerable.gameObject.activeSelf;
    public string TextoVulnerable => textoVulnerable != null ? textoVulnerable.text : "";
    public bool PosturaVisible => Integrada ? lineaPostura != null && lineaPostura.gameObject.activeInHierarchy : rellenoPostura != null;
    public float FraccionPostura => Integrada ? (lineaPostura != null ? lineaPostura.fillAmount : 0f)
                                            : rellenoPostura != null ? rellenoPostura.anchorMax.x : 0f;
    // Usa la barra comun del Integrante 4 (BossBarView) en vez de la propia.
    public bool Integrada => vista != null;
    public BossBarView Vista => vista;
    public Image LineaPostura => lineaPostura;

    public const string NombreLineaPostura = "PosturaJefe";

    GameObject lienzo, panel, aviso;
    RectTransform rellenoVida, rellenoRastro, rellenoPostura;
    Image imagenPostura;
    Text textoNombre, textoFase, textoAviso, textoAvisoNombre, textoVulnerable;
    CanvasGroup grupoAviso;
    float rastro = 1f, rastroQuietoHasta, avisoHasta;
    int faseMostrada = -1;
    BossBarView vista;
    Image lineaPostura;

    void Awake()
    {
        Jefe = GetComponent<JefeBase>();
        vista = FindFirstObjectByType<BossBarView>(FindObjectsInactive.Include);
        if (vista != null) { ConectarVista(); return; }
        Construir();
        panel.SetActive(false);
        aviso.SetActive(false);
    }

    void OnDestroy()
    {
        if (lienzo != null) Destroy(lienzo);
        if (lineaPostura != null) Destroy(lineaPostura.transform.parent.gameObject);
    }

    void Update()
    {
        bool enPelea = Jefe.Estado != EstadoJefe.Inactivo && Jefe.Estado != EstadoJefe.Derrotado;
        if (Integrada) { ActualizarVista(enPelea); return; }
        if (panel.activeSelf != enPelea)
        {
            panel.SetActive(enPelea);
            if (enPelea)
            {
                rastro = Jefe.VidaNormalizada;
                faseMostrada = Jefe.FaseActual;     // la fase 1 no se anuncia
            }
            else aviso.SetActive(false);
        }
        if (!enPelea) return;

        float vida = Jefe.VidaNormalizada;
        if (vida > rastro) rastro = vida;                       // se curo o se reinicio
        else if (vida < rastro && Time.unscaledTime >= rastroQuietoHasta)
            rastro = Mathf.MoveTowards(rastro, vida, velocidadRastro * Time.unscaledDeltaTime);
        PonerFraccion(rellenoVida, vida);
        PonerFraccion(rellenoRastro, rastro);

        textoNombre.text = Jefe.nombreJefe.ToUpperInvariant();
        textoFase.text = "FASE " + (Jefe.FaseActual + 1) + " / " + Mathf.Max(1, Jefe.fases != null ? Jefe.fases.Length : 1);
        textoVulnerable.gameObject.SetActive(Jefe.Expuesto);
        bool quebrado = Jefe.Estado == EstadoJefe.Quebrado;
        textoVulnerable.text = quebrado ? "QUEBRADO" : "VULNERABLE";
        if (rellenoPostura != null)
        {
            PonerFraccion(rellenoPostura, Jefe.PosturaNormalizada);
            imagenPostura.color = ColorPostura(quebrado);
        }

        if (Jefe.FaseActual != faseMostrada)
        {
            faseMostrada = Jefe.FaseActual;
            if (faseMostrada > 0) Avisar();
        }
        if (aviso.activeSelf)
        {
            float queda = avisoHasta - Time.unscaledTime;
            if (queda <= 0f) aviso.SetActive(false);
            else grupoAviso.alpha = Mathf.Clamp01(queda / 0.5f) * Mathf.Clamp01((duracionAviso - queda) / 0.25f);
        }
    }

    // El JefeBase avisa de cada golpe; la franja clara espera un momento antes de bajar.
    void OnEnable()  { JefeBase.OnVidaJefeCambiada += VidaCambiada; }
    void OnDisable() { JefeBase.OnVidaJefeCambiada -= VidaCambiada; }

    void VidaCambiada(JefeBase j, float vida)
    {
        if (j == Jefe) rastroQuietoHasta = Time.unscaledTime + esperaRastro;
    }

    void Avisar()
    {
        textoAviso.text = "FASE " + (Jefe.FaseActual + 1);
        string nombre = Jefe.NombreFase;
        int dosPuntos = nombre.IndexOf(':');
        textoAvisoNombre.text = dosPuntos >= 0 ? nombre.Substring(dosPuntos + 1).Trim() : nombre;
        avisoHasta = Time.unscaledTime + duracionAviso;
        grupoAviso.alpha = 0f;
        aviso.SetActive(true);
    }

    static void PonerFraccion(RectTransform r, float f)
    {
        r.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
    }

    // ---------------------------------------------------------------- barra comun (BossBarView)

    // Linea fina de postura bajo la vida (solo Chiyou), con el mismo relleno que la vida.
    void ConectarVista()
    {
        if (vista.root == null) return;
        Transform vieja = vista.root.transform.Find(NombreLineaPostura);
        if (vieja != null) Destroy(vieja.gameObject);
        if (!Jefe.usaPostura) return;

        var ancho = vista.fill != null ? ((RectTransform)vista.fill.transform.parent).sizeDelta.x : 860f;
        RectTransform pista = Rect(NombreLineaPostura, vista.root.transform);
        Anclar(pista, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        pista.anchoredPosition = new Vector2(0f, -25.5f);     // bajo la vida (y -10, 18 de alto), separada del borde del marco (70)
        pista.sizeDelta = new Vector2(ancho, 6f);
        Imagen(pista.gameObject, null, new Color(0.05f, 0.04f, 0.03f, 0.9f));

        RectTransform r = Rect("Relleno", pista);
        Anclar(r, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f));
        r.offsetMin = r.offsetMax = Vector2.zero;
        lineaPostura = Imagen(r.gameObject, vista.fill != null ? vista.fill.sprite : null, colorPostura);
        lineaPostura.type = Image.Type.Filled;
        lineaPostura.fillMethod = Image.FillMethod.Horizontal;
        lineaPostura.fillAmount = 0f;
    }

    // Dorada; casi llena pasa a naranja rojizo (aviso: esta por quebrarse). Quebrado parpadea entre ese color y
    // el dorado. Antes se aclaraba hacia el crema y, pegada al marco del mismo color, casi no se veia.
    public Color ColorPostura(bool quebrado)
    {
        if (quebrado) return Color.Lerp(colorAvisoPostura, colorPostura, Mathf.PingPong(Time.unscaledTime * 4f, 1f));
        return Color.Lerp(colorPostura, colorAvisoPostura, Mathf.InverseLerp(0.7f, 1f, Jefe.PosturaNormalizada));
    }

    void ActualizarVista(bool enPelea)
    {
        if (vista.root == null) return;
        if (vista.root.activeSelf != enPelea) vista.root.SetActive(enPelea);
        if (!enPelea) return;
        if (vista.fill != null) vista.fill.fillAmount = Jefe.VidaNormalizada;
        if (vista.title != null) vista.title.text = Jefe.nombreJefe;
        if (vista.phase != null) vista.phase.text = "Fase " + (Jefe.FaseActual + 1);
        if (lineaPostura != null)
        {
            bool quebrado = Jefe.Estado == EstadoJefe.Quebrado;
            lineaPostura.fillAmount = Jefe.PosturaNormalizada;
            lineaPostura.color = ColorPostura(quebrado);
        }
    }

    // ---------------------------------------------------------------- interfaz propia

    void Construir()
    {
        Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        lienzo = new GameObject("BarraVidaJefe_" + Jefe.name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 11;                       // sobre el HUD del Integrante 4 (10)
        var escala = lienzo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        // Panel arriba al centro, entre los glifos (330 px) y el panel de vidas (470 px).
        RectTransform p = Rect("Panel", lienzo.transform);
        Anclar(p, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        p.anchoredPosition = new Vector2(0f, -32f);
        p.sizeDelta = new Vector2(760f, 100f);
        Imagen(p.gameObject, marco, marco != null ? Color.white : new Color(0.16f, 0.11f, 0.07f, 0.9f));
        panel = p.gameObject;

        textoNombre = Texto("Nombre", p, fuente, 30, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(26f, -12f), new Vector2(420f, 38f));
        textoFase = Texto("Fase", p, fuente, 24, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-26f, -14f), new Vector2(240f, 34f));
        textoVulnerable = Texto("Vulnerable", p, fuente, 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(240f, 34f));
        textoVulnerable.text = "VULNERABLE";
        textoVulnerable.color = colorVulnerable;
        textoVulnerable.gameObject.SetActive(false);

        RectTransform barra = Rect("Barra", p);
        Anclar(barra, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        bool conPostura = Jefe.usaPostura;
        barra.offsetMin = new Vector2(24f, conPostura ? 24f : 18f);
        barra.offsetMax = new Vector2(-24f, conPostura ? 48f : 44f);
        Imagen(barra.gameObject, fondoBarra, fondoBarra != null ? Color.white : new Color(0.07f, 0.05f, 0.03f, 0.95f));
        rellenoRastro = Relleno("Rastro", barra, colorRastro);
        rellenoVida = Relleno("Vida", barra, colorVida);

        // Postura: barra fina bajo la de vida.
        if (conPostura)
        {
            RectTransform bp = Rect("BarraPostura", p);
            Anclar(bp, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
            bp.offsetMin = new Vector2(24f, 10f);
            bp.offsetMax = new Vector2(-24f, 20f);
            Imagen(bp.gameObject, fondoBarra, fondoBarra != null ? Color.white : new Color(0.07f, 0.05f, 0.03f, 0.95f));
            rellenoPostura = Relleno("Postura", bp, colorPostura);
            rellenoPostura.offsetMin = new Vector2(2f, 2f);
            rellenoPostura.offsetMax = new Vector2(-2f, -2f);
            imagenPostura = rellenoPostura.GetComponent<Image>();
            PonerFraccion(rellenoPostura, 0f);
        }

        // Donde empieza cada fase (sin contar la primera): una raya en la barra.
        if (Jefe.fases != null)
            for (int i = 1; i < Jefe.fases.Length; i++)
            {
                float f = Mathf.Clamp01(Jefe.fases[i].empiezaConVida);
                RectTransform raya = Rect("MarcaFase" + (i + 1), barra);
                Anclar(raya, new Vector2(f, 0f), new Vector2(f, 1f), new Vector2(0.5f, 0.5f));
                raya.sizeDelta = new Vector2(4f, 6f);
                Imagen(raya.gameObject, null, colorTexto);
            }

        // Aviso de cambio de fase, en el centro.
        RectTransform a = Rect("AvisoFase", lienzo.transform);
        Anclar(a, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        a.anchoredPosition = new Vector2(0f, 160f);
        a.sizeDelta = new Vector2(900f, 150f);
        grupoAviso = a.gameObject.AddComponent<CanvasGroup>();
        grupoAviso.blocksRaycasts = false;
        grupoAviso.interactable = false;
        textoAviso = Texto("Titulo", a, fuente, 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(900f, 90f));
        textoAvisoNombre = Texto("NombreFase", a, fuente, 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(900f, 50f));
        foreach (Text t in new[] { textoAviso, textoAvisoNombre })
        {
            var sombra = t.gameObject.AddComponent<Outline>();
            sombra.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.9f);
            sombra.effectDistance = new Vector2(2f, -2f);
        }
        aviso = a.gameObject;
    }

    RectTransform Relleno(string nombre, RectTransform barra, Color color)
    {
        RectTransform r = Rect(nombre, barra);
        Anclar(r, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f));
        r.offsetMin = new Vector2(3f, 3f);
        r.offsetMax = new Vector2(-3f, -3f);
        Imagen(r.gameObject, relleno, color);
        return r;
    }

    Text Texto(string nombre, Transform padre, Font fuente, int tam, TextAnchor alin, Vector2 ancla, Vector2 pos, Vector2 tamano)
    {
        RectTransform r = Rect(nombre, padre);
        Anclar(r, ancla, ancla, ancla);
        r.anchoredPosition = pos;
        r.sizeDelta = tamano;
        var t = r.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.fontSize = tam;
        t.alignment = alin;
        t.color = colorTexto;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform Rect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    static void Anclar(RectTransform r, Vector2 min, Vector2 max, Vector2 pivote)
    {
        r.anchorMin = min;
        r.anchorMax = max;
        r.pivot = pivote;
    }

    static Image Imagen(GameObject go, Sprite sprite, Color color)
    {
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        if (sprite != null) img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
