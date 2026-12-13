using UnityEngine;

// Antorcha de la arena de Apofis (GDD 8.2). Apofis las apaga en la fase 2 y UNIT-404 las
// vuelve a encender con disparos: cualquier dano (Pulso, Embestida, proyectil reflejado...)
// la enciende, porque implementa IDamageable. Apofis cuenta las encendidas y se aturde con la luz.
//
// Necesita un collider (puede ser Trigger: el Pulso tambien choca con triggers).
public class Antorcha : MonoBehaviour, IDamageable
{
    [Tooltip("Luz de la llama. Si esta vacio se busca en los hijos.")]
    public Light luz;
    [Tooltip("Llama visible (se oculta al apagarla). Si esta vacio se busca un hijo llamado 'Llama'.")]
    public GameObject llama;
    public bool empiezaEncendida = true;
    public AudioClip sonidoEncender;

    public bool Encendida { get; private set; }

    void Awake()
    {
        if (luz == null) luz = GetComponentInChildren<Light>(true);
        if (sonidoEncender == null) sonidoEncender = SonidosI2.Clip("antorcha_encender");
        if (llama == null)
        {
            Transform t = transform.Find("Llama");
            if (t != null) llama = t.gameObject;
        }
        Poner(empiezaEncendida);
    }

    public void TakeDamage(float cantidad)
    {
        if (cantidad <= 0f || Encendida) return;
        Encender();
    }

    public void Encender()
    {
        if (Encendida) return;
        Poner(true);
        SonidosI2.Reproducir(sonidoEncender, transform.position);   // varias a la vez suenan una sola vez
    }

    public void Apagar()
    {
        Poner(false);
    }

    void Poner(bool encendida)
    {
        Encendida = encendida;
        if (luz != null) luz.enabled = encendida;
        if (llama != null) llama.SetActive(encendida);
    }
}
