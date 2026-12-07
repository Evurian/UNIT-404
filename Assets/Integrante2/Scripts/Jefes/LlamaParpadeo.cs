using UnityEngine;

// Hace vivir la llama del brasero: las lenguas se estiran y giran despacio y la luz parpadea.
// Va en el objeto "Llama" de la antorcha: al apagarla (Antorcha.Apagar) se desactiva con el y
// la luz la apaga la propia Antorcha.
public class LlamaParpadeo : MonoBehaviour
{
    [Tooltip("Lenguas de fuego que se estiran (si esta vacio, los hijos con malla).")]
    public Transform[] lenguas;
    [Tooltip("Luz que parpadea. Si esta vacia, la de la Antorcha del padre.")]
    public Light luz;
    public float velocidad = 7f;
    [Tooltip("Cuanto se estiran las lenguas (0.15 = 15 %).")]
    public float estiramiento = 0.15f;
    [Tooltip("Cuanto varia la intensidad de la luz (0.25 = 25 %).")]
    public float parpadeo = 0.25f;
    public float giro = 25f;

    Vector3[] escalas;
    float intensidadBase = -1f;
    float semilla;

    void Awake()
    {
        if (lenguas == null || lenguas.Length == 0)
        {
            var mallas = GetComponentsInChildren<MeshRenderer>(true);
            lenguas = new Transform[mallas.Length];
            for (int i = 0; i < mallas.Length; i++) lenguas[i] = mallas[i].transform;
        }
        escalas = new Vector3[lenguas.Length];
        for (int i = 0; i < lenguas.Length; i++) escalas[i] = lenguas[i] != null ? lenguas[i].localScale : Vector3.one;
        semilla = Random.value * 100f;
    }

    void Start()
    {
        if (luz == null)
        {
            Antorcha a = GetComponentInParent<Antorcha>();
            if (a != null) luz = a.luz;
        }
        if (luz != null) intensidadBase = luz.intensity;
    }

    void Update()
    {
        float t = Time.time * velocidad + semilla;
        for (int i = 0; i < lenguas.Length; i++)
        {
            if (lenguas[i] == null) continue;
            float n = Mathf.PerlinNoise(t, i * 3.7f) - 0.5f;
            Vector3 e = escalas[i];
            lenguas[i].localScale = new Vector3(e.x * (1f - n * estiramiento * 0.5f), e.y * (1f + n * estiramiento * 2f), e.z * (1f - n * estiramiento * 0.5f));
            lenguas[i].Rotate(0f, giro * (i % 2 == 0 ? 1f : -1f) * Time.deltaTime, 0f, Space.Self);
        }
        if (luz != null && intensidadBase > 0f && luz.enabled)
            luz.intensity = intensidadBase * (1f + (Mathf.PerlinNoise(t * 1.7f, 9.1f) - 0.5f) * 2f * parpadeo);
    }
}
