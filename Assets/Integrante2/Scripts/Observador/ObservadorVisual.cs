using UnityEngine;

// Aspecto de un Observador (guardia, sacerdote, arquero; modelos de Blender en Modelos/Observadores).
// Lee al Observador (su campo de vision) y anima al personaje:
//   - Quieto mientras no ve a nadie;
//   - Alerta en cuanto ve a UNIT-404 (se inclina hacia el, lo senala o le apunta) y los ojos brillan;
//     sigue alerta unos segundos despues de perderlo de vista.
// Golpe() (recibe un golpe), Caer() y Atacar() los usa EnemigoHumano (guardias y arqueros) y el ritual.
// Solo es aspecto: la anomalia la sube el Observador.
public class ObservadorVisual : MonoBehaviour
{
    public const string ParamAlerta = "Alerta";
    public const string ParamPatrulla = "Patrulla";
    public const string ParamGolpe = "Golpe";
    public const string ParamCaida = "Caida";
    public const string ParamAtaque = "Ataque";

    public Animator animator;
    [Tooltip("Campo de vision que vigila (hijo 'Vision'). Si esta vacio, se busca en el padre.")]
    public Observador observador;
    [Tooltip("Malla del personaje y ranura del material de los ojos.")]
    public Renderer cuerpo;
    public int ranuraOjos = 1;
    [ColorUsage(false, true)] public Color colorOjosAlerta = new Color(1f, 0.25f, 0.08f) * 4f;
    [Tooltip("Segundos que sigue alerta despues de dejar de ver al jugador.")]
    public float segundosAlerta = 2f;
    [Tooltip("Velocidad con que se encienden y apagan los ojos.")]
    public float velocidadOjos = 6f;

    public bool EnAlerta { get; private set; }

    float ultimaVezVisto = -100f;
    float brilloOjos;
    MaterialPropertyBlock bloque;
    static readonly int Emision = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (observador == null && transform.parent != null) observador = transform.parent.GetComponentInChildren<Observador>();
        bloque = new MaterialPropertyBlock();
        PintarOjos(0f);
    }

    void Update()
    {
        if (observador != null && observador.ViendoAlJugador) ultimaVezVisto = Time.time;
        EnAlerta = Time.time - ultimaVezVisto < segundosAlerta;
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool(ParamAlerta, EnAlerta);

        float objetivo = EnAlerta ? 1f : 0f;
        if (!Mathf.Approximately(brilloOjos, objetivo))
            PintarOjos(Mathf.MoveTowards(brilloOjos, objetivo, velocidadOjos * Time.deltaTime));
    }

    void PintarOjos(float valor)
    {
        brilloOjos = valor;
        if (cuerpo == null || ranuraOjos < 0 || ranuraOjos >= cuerpo.sharedMaterials.Length) return;
        if (bloque == null) bloque = new MaterialPropertyBlock();
        cuerpo.GetPropertyBlock(bloque, ranuraOjos);
        bloque.SetColor(Emision, colorOjosAlerta * valor);
        cuerpo.SetPropertyBlock(bloque, ranuraOjos);
    }

    public void Patrullar(bool si)
    {
        if (animator != null) animator.SetBool(ParamPatrulla, si);
    }

    public void Golpe()
    {
        if (animator != null) animator.SetTrigger(ParamGolpe);
    }

    public void Caer()
    {
        if (animator != null) animator.SetTrigger(ParamCaida);
    }

    // Estocada de lanza / disparo de arco (clip Ataque, 25 cuadros).
    public void Atacar()
    {
        if (animator != null) animator.SetTrigger(ParamAtaque);
    }

    // Alerta forzada (el enemigo persigue o recuerda al jugador aunque ya no lo vea).
    public void MantenerAlerta()
    {
        ultimaVezVisto = Time.time;
    }
}
