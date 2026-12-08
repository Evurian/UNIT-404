using UnityEngine;

// Hace girar y "respirar" el modelo de un proyectil (bola de agua, de veneno) para que no se vea
// como una pieza rigida. Va en el hijo con la malla: el padre lo mueve ProyectilJefe.
public class GiroProyectil : MonoBehaviour
{
    [Tooltip("Grados por segundo alrededor de cada eje.")]
    public Vector3 giro = new Vector3(90f, 140f, 60f);
    [Tooltip("Cuanto se estira y encoge (0 = nada). 0.06 = 6 %.")]
    public float pulso = 0.06f;
    public float velocidadPulso = 6f;

    Vector3 escalaBase;
    float fase;

    void Awake()
    {
        escalaBase = transform.localScale;
        fase = Random.value * 10f;                       // que las bolas de una rafaga no vayan iguales
        transform.localRotation = Random.rotation;
    }

    void Update()
    {
        transform.Rotate(giro * Time.deltaTime, Space.Self);
        if (pulso > 0f)
        {
            float s = Mathf.Sin((Time.time + fase) * velocidadPulso) * pulso;
            transform.localScale = new Vector3(escalaBase.x * (1f + s), escalaBase.y * (1f - s), escalaBase.z * (1f + s));
        }
    }
}
