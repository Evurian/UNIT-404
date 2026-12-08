using UnityEngine;

// Aspecto de la ola de AtaqueBarrido (agua de Tiamat, arena de Apofis): va en el "Pivote" del
// prefab, apoyado en la base de la caja del golpe. Sube al salir, ondula mientras avanza y se
// deshace al terminar. Solo se ve: el golpe lo sigue calculando AtaqueBarrido.Dentro con la caja.
public class OlaVisual : MonoBehaviour
{
    public float tiempoSubida = 0.25f;
    public float tiempoDeshacer = 0.35f;
    [Tooltip("Cuanto ondula el alto mientras avanza (0.04 = 4 %).")]
    public float ondulacion = 0.04f;
    public float velocidadOndulacion = 9f;

    float edad;
    float deshaciendo = -1f;      // < 0: no se esta deshaciendo
    float altoAlDeshacer = 1f;

    public bool Deshaciendose => deshaciendo >= 0f;

    void OnEnable()
    {
        edad = 0f;
        Aplicar(0.15f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (deshaciendo >= 0f)
        {
            deshaciendo += dt;
            float t = Mathf.Clamp01(deshaciendo / Mathf.Max(0.01f, tiempoDeshacer));
            Aplicar(altoAlDeshacer * (1f - t * t));
            return;
        }
        edad += dt;
        float subida = Mathf.Clamp01(edad / Mathf.Max(0.01f, tiempoSubida));
        subida = 1f - (1f - subida) * (1f - subida);                       // sale rapido y frena
        Aplicar(Mathf.Lerp(0.15f, 1f, subida) * (1f + Mathf.Sin(edad * velocidadOndulacion) * ondulacion * subida));
    }

    void Aplicar(float alto)
    {
        transform.localScale = new Vector3(1f, Mathf.Max(0.001f, alto), 1f);
    }

    // Se suelta del ataque, deja de echar particulas, se hunde y se borra sola.
    // raiz = el objeto de la ola entero (lo que AtaqueBarrido habria destruido).
    public void Deshacer(GameObject raiz)
    {
        if (deshaciendo >= 0f) return;
        deshaciendo = 0f;
        altoAlDeshacer = transform.localScale.y;
        float vidaParticulas = 0f;
        foreach (ParticleSystem ps in raiz.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            vidaParticulas = Mathf.Max(vidaParticulas, ps.main.startLifetime.constantMax);
        }
        if (Application.isPlaying) Destroy(raiz, Mathf.Max(tiempoDeshacer, vidaParticulas) + 0.05f);
        else DestroyImmediate(raiz);
    }
}
