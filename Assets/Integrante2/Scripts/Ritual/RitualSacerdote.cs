using UnityEngine;

// Sacerdote del ritual (GDD 4, "Enemigo especial": Observador marcado con un simbolo brillante sobre la cabeza).
// Va en la capsula de un EnemigoHumano. Ritual lo elige cuando la barra de anomalia se llena y entonces:
//   - Se queda quieto y canta unos 5 s (duracion): el simbolo late, se enciende una luz, un aro crece a sus
//     pies y se oye el canto (campo canto; si esta vacio, ritual_canto de SonidosI2; si falta, un zumbido generado).
//   - Si recibe un golpe, muere o le alcanza la Onda de eco (IRitual.Interrupt), el ritual se cancela:
//     GameEvents.RaiseRitualInterrupted (logro Interruptor).
//   - Si termina, aparece una criatura invocada a su lado (CriaturaInvocada) y GameEvents.RaiseRitualCompleted
//     (cuenta para el sello "sin ritual" y el logro Fantasma).
//   En los dos casos la barra de anomalia vuelve a 0 y el sacerdote sigue con su patrulla.
// El tiempo de la ceremonia respeta el Ralenti cronal (LocalTime). Avanzar(dt) es publico para las pruebas.
[RequireComponent(typeof(EnemigoHumano))]
[DisallowMultipleComponent]
public class RitualSacerdote : MonoBehaviour, IRitual
{
    public const string NombreVisual = "Ritual";

    [Tooltip("Segundos que dura la ceremonia (GDD 5.4: unos 5).")]
    public float duracion = 5f;
    public Color colorSimbolo = new Color(1f, 0.78f, 0.25f);
    [Tooltip("Canto del ritual. Vacio = se genera un zumbido grave.")]
    public AudioClip canto;

    public bool Cantando { get; private set; }
    public bool IsChanting => Cantando;                       // contrato IRitual (Onda de eco)
    public float Progreso => duracion > 0f ? Mathf.Clamp01(tiempo / duracion) : 1f;
    public bool PuedeOficiar => isActiveAndEnabled && enemigo != null && !enemigo.Muerto && !Cantando;
    public EnemigoHumano Enemigo => enemigo;
    public EnemigoHumano UltimaCriatura { get; private set; }
    public Transform Visual => visual;

    EnemigoHumano enemigo;
    Transform visual, simbolo, aro;
    Light luz;
    AudioSource voz;
    float tiempo, giro;
    Vector3 escalaSimbolo;

    void Awake()
    {
        enemigo = GetComponent<EnemigoHumano>();
        CrearVisual();
    }

    void OnEnable()
    {
        Ritual.Registrar(this);
        if (enemigo == null) return;
        enemigo.AlRecibirDano += AlRecibirDano;
        enemigo.AlMorir += AlMorir;
    }

    void OnDisable()
    {
        Ritual.Quitar(this);
        if (enemigo != null)
        {
            enemigo.AlRecibirDano -= AlRecibirDano;
            enemigo.AlMorir -= AlMorir;
        }
        // Desactivado a mitad (cambio de escena, se destruye...): sin evento, pero la barra no queda congelada.
        if (Cantando) { Detener(); Anomalia.Reiniciar(); }
    }

    void Update()
    {
        if (simbolo != null)
        {
            giro += 90f * Time.deltaTime;
            simbolo.localRotation = Quaternion.Euler(0f, giro, 45f);
        }
        if (Cantando) Avanzar(LocalTime.Delta(transform.position));
    }

    // ------------------------------------------------------------------ ceremonia
    public bool Empezar()
    {
        if (!PuedeOficiar) return false;
        Cantando = true;
        tiempo = 0f;
        enemigo.enabled = false;                               // deja de patrullar y de atacar mientras canta
        if (enemigo.visual != null) enemigo.visual.Patrullar(false);
        if (aro != null) aro.gameObject.SetActive(true);
        if (voz != null) voz.Play();
        Debug.Log("[Ritual] " + name + " empieza la ceremonia (" + duracion + " s).");
        return true;
    }

    public void Avanzar(float dt)
    {
        if (!Cantando) return;
        tiempo += Mathf.Max(0f, dt);
        float p = Progreso;
        if (enemigo.visual != null) enemigo.visual.MantenerAlerta();    // pose de alerta: brazos y ojos encendidos
        if (simbolo != null) simbolo.localScale = escalaSimbolo * (1.2f + 0.5f * p + 0.15f * Mathf.Sin(tiempo * 10f));
        if (luz != null) luz.intensity = Mathf.Lerp(2f, 6f, p);
        if (aro != null)
        {
            float r = Mathf.Lerp(0.8f, 3f, p);
            aro.localScale = new Vector3(r * 2f, 0.01f, r * 2f);
        }
        if (tiempo >= duracion) Completar();
    }

    // Onda de eco (contrato IRitual).
    public void Interrupt()
    {
        if (Cantando) Cancelar("la Onda de eco");
    }

    void AlRecibirDano(float cantidad)
    {
        if (Cantando) Cancelar("un golpe");
    }

    void AlMorir()
    {
        if (Cantando) Cancelar("su derrota");
        if (visual != null) visual.gameObject.SetActive(false);   // ya no es sacerdote
    }

    void Cancelar(string causa)
    {
        Detener();
        Anomalia.Reiniciar();
        SonidosI2.Reproducir(SonidosI2.Clip("ritual_interrumpido"), transform.position);
        Debug.Log("[Ritual] " + name + ": ritual interrumpido por " + causa + ".");
        GameEvents.RaiseRitualInterrupted();
    }

    void Completar()
    {
        Detener();
        UltimaCriatura = CriaturaInvocada.Invocar(this);
        SonidosI2.Reproducir(SonidosI2.Clip("criatura_aparece"), transform.position);
        Anomalia.Reiniciar();
        Debug.Log("[Ritual] " + name + ": ritual completado, aparece " + (UltimaCriatura != null ? UltimaCriatura.name : "(ninguna criatura)") + ".");
        GameEvents.RaiseRitualCompleted();
    }

    void Detener()
    {
        Cantando = false;
        tiempo = 0f;
        if (enemigo != null) enemigo.enabled = true;
        if (voz != null) voz.Stop();
        if (aro != null) aro.gameObject.SetActive(false);
        if (luz != null) luz.intensity = 2f;
        if (simbolo != null) simbolo.localScale = escalaSimbolo;
    }

    // ------------------------------------------------------------------ aspecto
    // Hijo "Ritual" en unidades del mundo (anula la escala de la capsula): simbolo sobre la cabeza con su luz,
    // aro en el suelo (solo mientras canta) y la voz.
    void CrearVisual()
    {
        Transform viejo = transform.Find(NombreVisual);
        if (viejo != null) Destroy(viejo.gameObject);

        var col = GetComponent<Collider>();
        float tope = col != null ? col.bounds.max.y : transform.position.y + 1.5f;
        float pies = col != null ? col.bounds.min.y : transform.position.y - 1.5f;
        Vector3 ls = transform.lossyScale;

        visual = new GameObject(NombreVisual).transform;
        visual.SetParent(transform, false);
        visual.localScale = new Vector3(1f / Mathf.Max(1e-4f, ls.x), 1f / Mathf.Max(1e-4f, ls.y), 1f / Mathf.Max(1e-4f, ls.z));
        visual.gameObject.layer = gameObject.layer;

        Color brillo = colorSimbolo;
        simbolo = Pieza(PrimitiveType.Cube, "Simbolo", new Vector3(0f, tope - transform.position.y + 0.55f, 0f), new Vector3(0.32f, 0.32f, 0.08f), brillo);
        escalaSimbolo = simbolo.localScale;
        Pieza(PrimitiveType.Sphere, "Halo", simbolo.localPosition, Vector3.one * 0.7f, new Color(brillo.r, brillo.g, brillo.b, 0.25f));

        luz = simbolo.gameObject.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = brillo;
        luz.range = 3.5f;
        luz.intensity = 2f;
        luz.shadows = LightShadows.None;

        aro = Pieza(PrimitiveType.Cylinder, "Aro", new Vector3(0f, pies - transform.position.y + 0.03f, 0f), new Vector3(1.6f, 0.01f, 1.6f), new Color(brillo.r, brillo.g * 0.6f, 0.1f, 0.35f));
        aro.gameObject.SetActive(false);

        voz = visual.gameObject.AddComponent<AudioSource>();
        if (canto == null) canto = SonidosI2.Clip("ritual_canto");
        voz.clip = canto != null ? canto : CantoGenerado();
        voz.loop = true;
        voz.playOnAwake = false;
        voz.spatialBlend = 0.6f;                             // se oye claro aunque este algo lejos (GDD 5.4)
        voz.minDistance = 6f;
        voz.maxDistance = 45f;
        voz.volume = 0.7f;
    }

    Transform Pieza(PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Color color)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        DestroyImmediate(g.GetComponent<Collider>());      // ni tapa la vision ni recibe golpes
        g.layer = gameObject.layer;
        g.transform.SetParent(visual, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = MaterialPrueba.Transparente(color);   // sin luz: se ve brillante en la oscuridad
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    // Zumbido grave de 2 s que se repite sin cortes (110, 165 y 220 Hz con un vaiven de volumen).
    static AudioClip cantoGenerado;
    static AudioClip CantoGenerado()
    {
        if (cantoGenerado != null) return cantoGenerado;
        const int frecuencia = 22050;
        const float segundos = 2f;
        int n = (int)(frecuencia * segundos);
        var datos = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)frecuencia;
            float vaiven = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
            float onda = 0.5f * Mathf.Sin(2f * Mathf.PI * 110f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 165f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * 220f * t);
            datos[i] = 0.45f * vaiven * onda;
        }
        cantoGenerado = AudioClip.Create("CantoRitual", n, 1, frecuencia, false);
        cantoGenerado.SetData(datos, 0);
        return cantoGenerado;
    }
}
