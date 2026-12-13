using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ada animada en el recuadro "RetratoAda" del HUD (Integrante 4). RetratoAda la agrega a la imagen.
// Los cuadros salen de Resources/Ada/ada_atlas.png (renderizado en Blender con Ada/scripts/animacion.py):
// 3 inclinaciones x 7 giros de cabeza x 5 estados (ojos abiertos, medio parpadeo, cerrados, boca A, boca B).
//
// - Por defecto mira al jugador (de frente) y respira: la imagen sube y baja despacio, se ladea un poco y
//   se balancea (movimiento continuo, sin cambiar de cuadro). Parpadea al azar y cada 6-12 s echa un vistazo
//   a UNIT-404 en la pantalla (o a otro lado) y vuelve a mirarte.
// - Cuando habla (cambia el texto "Mensaje" del panel, que pone LevelNarrator con SetAdaMessage): te mira,
//   asiente al ritmo de la frase, mueve la boca, da un pequeno salto y se enciende un aura ambar detras de
//   ella. Si la frase tiene voz (VozAda), la boca y el aura siguen el volumen del audio y dura lo que dura el
//   audio; si no, la boca sigue las vocales del texto.
// No toca el codigo ni el prefab del HUD: solo lee el texto del panel.
[RequireComponent(typeof(RawImage))]
public class AnimacionAda : MonoBehaviour
{
    public const string RecursoAtlas = "Ada/ada_atlas";
    public const int Columnas = 15, Filas = 7, Estados = 5;
    public static readonly float[] Yaw = { -18f, -12f, -6f, 0f, 6f, 12f, 18f };   // + = hacia la derecha de la pantalla
    public static readonly float[] Pitch = { -8f, 0f, 6f };                       // - = mira arriba
    public static int Cuadros => Yaw.Length * Pitch.Length * Estados;

    public enum Estado { Abierta = 0, Medio = 1, Cerrada = 2, BocaA = 3, BocaB = 4 }

    public const string NombreMensaje = "Mensaje";
    public const string NombreBrillo = "BrilloAda";
    public const float YawDeFrente = 18f;          // con este giro mira al jugador (a la camara)
    public const float LetrasPorSegundo = 15f;
    public const float HablaMin = 1.6f, HablaMax = 7f;
    public const float Suavizado = 0.18f;          // segundos que tarda la cabeza en seguir la mirada
    public const float PeriodoRespiracion = 4.2f;  // segundos
    public const float AlturaRespiracion = 1.3f;   // pixeles que sube y baja
    public const float LadeoMax = 1.2f;            // grados que ladea la cabeza en reposo
    public static readonly Color ColorBrillo = new Color(1f, 0.70f, 0.30f, 1f);

    static Texture2D atlas, texturaBrillo;

    public static Texture2D Atlas
    {
        get
        {
            if (atlas == null) atlas = Resources.Load<Texture2D>(RecursoAtlas);
            return atlas;
        }
    }

    // ------------------------------------------------------------------ calculos (probados en RetratoAdaTests)

    public static int Indice(int pitch, int yaw, Estado e) => (pitch * Yaw.Length + yaw) * Estados + (int)e;

    // Rectangulo del cuadro i en el atlas (fila 0 arriba en la imagen; Unity cuenta la V desde abajo).
    public static Rect Uv(int i)
    {
        int c = i % Columnas, f = i / Columnas;
        return new Rect(c / (float)Columnas, 1f - (f + 1) / (float)Filas, 1f / Columnas, 1f / Filas);
    }

    public static int Cercano(float[] valores, float v)
    {
        int mejor = 0;
        for (int i = 1; i < valores.Length; i++)
            if (Mathf.Abs(valores[i] - v) < Mathf.Abs(valores[mejor] - v)) mejor = i;
        return mejor;
    }

    // Como Cercano, pero no cambia de cuadro mientras el valor ronde la mitad entre dos (evita el temblor).
    public static int ConHisteresis(float[] valores, float v, int actual, float margen = 1.5f)
    {
        int c = Cercano(valores, v);
        if (c == actual || actual < 0 || actual >= valores.Length || Mathf.Abs(c - actual) > 1) return c;
        float mitad = (valores[c] + valores[actual]) * 0.5f;
        return Mathf.Abs(v - mitad) < margen ? actual : c;
    }

    // Giro e inclinacion (grados) para mirar algo que esta "delta" pixeles del retrato en una pantalla de ese tamano.
    // El retrato esta abajo a la derecha: casi siempre el robot le queda a la izquierda y arriba.
    public static Vector2 MiradaHacia(Vector2 delta, Vector2 pantalla)
    {
        float hx = delta.x / Mathf.Max(1f, pantalla.x);
        float vy = delta.y / Mathf.Max(1f, pantalla.y);
        return new Vector2(Mathf.Clamp(YawDeFrente + hx * 70f, Yaw[0], Yaw[Yaw.Length - 1]),
                           Mathf.Clamp(-vy * 18f, Pitch[0], Pitch[Pitch.Length - 1]));
    }

    // Boca para una letra: vocales abiertas (a, o) -> B, cerradas (e, i, u) -> A, lo demas cerrada.
    public static Estado BocaPara(char c)
    {
        switch (char.ToLowerInvariant(c))
        {
            case 'a': case 'á': case 'o': case 'ó': return Estado.BocaB;
            case 'e': case 'é': case 'i': case 'í': case 'u': case 'ú': case 'ü': return Estado.BocaA;
            default: return Estado.Abierta;
        }
    }

    // Lo que Ada pronuncia: sin el "Ada: " del principio ni etiquetas de texto enriquecido.
    public static string Pronunciado(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var sb = new System.Text.StringBuilder(texto.Length);
        bool etiqueta = false;
        foreach (char c in texto)
        {
            if (c == '<') etiqueta = true;
            else if (c == '>') etiqueta = false;
            else if (!etiqueta) sb.Append(c);
        }
        string s = sb.ToString().Trim();
        if (s.StartsWith("Ada:")) s = s.Substring(4).TrimStart();
        return s;
    }

    public static float DuracionHabla(string texto) =>
        Mathf.Clamp(Pronunciado(texto).Length / LetrasPorSegundo, HablaMin, HablaMax);

    // ------------------------------------------------------------------ estado

    RawImage imagen;
    RawImage brillo;
    TMP_Text mensaje;
    string ultimo;
    Transform jugador;
    RectTransform rt;
    int iYaw = 6, iPitch = 1;

    float tiempo, yaw, pitch, velYaw, velPitch;
    string frase = "";
    VozAda.Frase voz;
    float hablaTotal, hablaResta, salto;
    float proximoParpadeo = 2f, parpadeo = -1f;
    float proximoVistazo = 6f, vistazo;
    Vector2 objetivoVistazo;

    public bool Hablando => hablaResta > 0f;
    public int CuadroActual { get; private set; }
    public Estado EstadoActual { get; private set; }
    public Vector2 Mirada => new Vector2(yaw, pitch);
    public bool DeVistazo => vistazo > 0f;
    public Vector2 Desplazamiento => rt != null ? rt.anchoredPosition : Vector2.zero;
    public float AlfaBrillo => brillo != null ? brillo.color.a : 0f;
    public TMP_Text Mensaje => mensaje;
    public bool ConVoz => voz != null;

    void Awake()
    {
        imagen = GetComponent<RawImage>();
        rt = (RectTransform)transform;
        // Al respirar la imagen se mueve unos pixeles: que no se salga del recuadro.
        if (transform.parent != null && transform.parent.GetComponent<RectMask2D>() == null)
            transform.parent.gameObject.AddComponent<RectMask2D>();
        if (Atlas != null) imagen.texture = Atlas;
        mensaje = BuscarMensaje(transform);
        ultimo = null;          // la linea que ya esta al empezar el nivel (LevelNarrator) tambien la dice
        brillo = CrearBrillo();
        yaw = YawDeFrente;
        iYaw = Yaw.Length - 1;
        proximoParpadeo = Random.Range(1.5f, 4f);
        proximoVistazo = Random.Range(4f, 8f);
        Avanzar(0f);
    }

    // Sigue viva con el juego en pausa, como el HUD. El paso se limita: tras cargar una escena el primer
    // cuadro trae segundos de golpe y se comeria la primera frase del nivel.
    void Update() => Avanzar(Mathf.Min(Time.unscaledDeltaTime, 0.1f));

    // Texto del panel de Ada: hermano "Mensaje" de alguno de los padres del retrato (PanelAda/Mensaje).
    static TMP_Text BuscarMensaje(Transform desde)
    {
        for (Transform p = desde.parent; p != null; p = p.parent)
        {
            Transform m = p.Find(NombreMensaje);
            if (m != null && m.TryGetComponent(out TMP_Text t)) return t;
        }
        return null;
    }

    RawImage CrearBrillo()
    {
        Transform recuadro = transform.parent;
        if (recuadro == null) return null;
        Transform ya = recuadro.Find(NombreBrillo);
        if (ya != null) return ya.GetComponent<RawImage>();

        var go = new GameObject(NombreBrillo, typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(recuadro, false);
        rt.SetSiblingIndex(transform.GetSiblingIndex());        // justo detras de Ada
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(RetratoAda.Margen, RetratoAda.Margen);
        rt.offsetMax = new Vector2(-RetratoAda.Margen, -RetratoAda.Margen);
        go.layer = gameObject.layer;
        var raw = go.GetComponent<RawImage>();
        raw.texture = TexturaBrillo();
        raw.raycastTarget = false;
        raw.color = new Color(ColorBrillo.r, ColorBrillo.g, ColorBrillo.b, 0f);
        return raw;
    }

    static Texture2D TexturaBrillo()
    {
        if (texturaBrillo != null) return texturaBrillo;
        const int n = 64;
        texturaBrillo = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BrilloAda" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.55f;      // un poco alto: detras de la cabeza
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;
                float a = Mathf.Clamp01(1f - d);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        texturaBrillo.SetPixels32(px);
        texturaBrillo.Apply();
        return texturaBrillo;
    }

    public void Hablar(string texto)
    {
        frase = Pronunciado(texto);
        voz = VozAda.Buscar(texto);
        hablaTotal = hablaResta = voz != null ? voz.Duracion + 0.15f : DuracionHabla(texto);
        salto = 1f;
        vistazo = 0f;
    }

    // Un paso de animacion (publico para las pruebas).
    public void Avanzar(float dt)
    {
        tiempo += dt;

        if (mensaje != null && mensaje.text != ultimo)
        {
            ultimo = mensaje.text;
            if (!string.IsNullOrEmpty(ultimo)) Hablar(ultimo);
        }

        // --- hacia donde mira: por defecto a ti; vistazos al robot
        Vector2 objetivo = new Vector2(YawDeFrente, 0f);
        float hablado = hablaTotal - hablaResta;
        if (Hablando)
        {
            hablaResta = Mathf.Max(0f, hablaResta - dt);
        }
        else
        {
            proximoVistazo -= dt;
            if (proximoVistazo <= 0f)
            {
                proximoVistazo = Random.Range(6f, 12f);
                vistazo = Random.Range(1.5f, 3f);
                objetivoVistazo = Random.value < 0.75f
                    ? MirarAlRobot()
                    : new Vector2(Random.Range(Yaw[2], Yaw[Yaw.Length - 2]), Random.Range(Pitch[0], Pitch[Pitch.Length - 1]));
            }
            if (vistazo > 0f) { vistazo -= dt; objetivo = objetivoVistazo; }
        }

        if (dt > 0f)
        {
            yaw = Mathf.SmoothDamp(yaw, objetivo.x, ref velYaw, Suavizado, Mathf.Infinity, dt);
            pitch = Mathf.SmoothDamp(pitch, objetivo.y, ref velPitch, Suavizado, Mathf.Infinity, dt);
        }

        // --- parpadeo: medio, cerrado, medio (a veces doble)
        Estado e = Estado.Abierta;
        proximoParpadeo -= dt;
        if (parpadeo < 0f && proximoParpadeo <= 0f) parpadeo = 0f;
        if (parpadeo >= 0f)
        {
            parpadeo += dt;
            if (parpadeo < 0.05f) e = Estado.Medio;
            else if (parpadeo < 0.12f) e = Estado.Cerrada;
            else if (parpadeo < 0.17f) e = Estado.Medio;
            else
            {
                parpadeo = -1f;
                proximoParpadeo = Random.value < 0.2f ? 0.25f : Random.Range(2.2f, 5.5f);
            }
        }
        else if (Hablando)
        {
            if (voz != null)
            {
                float n = voz.Nivel(hablado);
                e = n > 0.62f ? Estado.BocaB : n > 0.25f ? Estado.BocaA : Estado.Abierta;
            }
            else
            {
                int letra = (int)(hablado * LetrasPorSegundo);
                e = letra < frase.Length ? BocaPara(frase[letra]) : Estado.Abierta;
            }
        }

        EstadoActual = e;
        iYaw = ConHisteresis(Yaw, yaw, iYaw);
        iPitch = ConHisteresis(Pitch, pitch, iPitch);
        CuadroActual = Indice(iPitch, iYaw, e);
        if (imagen != null) imagen.uvRect = Uv(CuadroActual);

        // --- respiracion y gestos: movimiento continuo de la imagen (sube y baja, se ladea, se balancea)
        float resp = Mathf.Sin(tiempo * 2f * Mathf.PI / PeriodoRespiracion);
        float y = resp * AlturaRespiracion;
        float x = (Mathf.PerlinNoise(tiempo * 0.15f, 1.7f) - 0.5f) * 1.6f;
        float ladeo = (Mathf.PerlinNoise(tiempo * 0.12f, 4.3f) - 0.5f) * 2f * LadeoMax;
        if (Hablando)
        {
            y += 1.1f * Mathf.Abs(Mathf.Sin(hablado * 5.5f));         // asiente al ritmo de la frase
            ladeo += 0.8f * Mathf.Sin(hablado * 1.7f);
        }
        if (rt != null) rt.anchoredPosition = new Vector2(x, y);
        transform.localRotation = Quaternion.Euler(0f, 0f, ladeo);

        // --- reaccion: salto y aura
        salto = Mathf.Max(0f, salto - dt * 3f);
        float escala = 1f + 0.008f * resp + 0.05f * Mathf.Sin(salto * Mathf.PI);
        transform.localScale = new Vector3(escala, escala, 1f);
        if (brillo != null)
        {
            float a = !Hablando ? 0.10f + 0.05f * Mathf.Sin(tiempo * 1.6f)
                    : voz != null ? 0.28f + 0.3f * voz.Nivel(hablaTotal - hablaResta)
                    : 0.38f + 0.14f * Mathf.Sin(tiempo * 7f);
            a = Mathf.Clamp01(a + 0.5f * salto);
            brillo.color = new Color(ColorBrillo.r, ColorBrillo.g, ColorBrillo.b, a);
        }
    }

    Vector2 MirarAlRobot()
    {
        if (jugador == null)
        {
            GameObject j = GameObject.FindWithTag("Player");
            if (j != null) jugador = j.transform;
        }
        Camera cam = Camera.main;
        if (jugador == null || cam == null) return new Vector2(0f, 0f);

        Vector3 pj = cam.WorldToScreenPoint(jugador.position);
        if (pj.z < 0f) return new Vector2(YawDeFrente, 0f);
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera camUi = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        Vector2 pr = RectTransformUtility.WorldToScreenPoint(camUi, transform.position);
        return MiradaHacia((Vector2)pj - pr, new Vector2(Screen.width, Screen.height));
    }
}
