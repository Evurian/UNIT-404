using UnityEngine;

// Mantiene la animacion del modelo al ritmo del tiempo local del jefe: dentro del Ralenti
// Cronal (LocalTime) se mueve mas lento, y se queda quieta mientras el jefe esta aturdido.
// Va en el mismo objeto que el Animator (el modelo, hijo del jefe).
[RequireComponent(typeof(Animator))]
public class AnimacionJefe : MonoBehaviour
{
    public JefeBase jefe;
    [Tooltip("Velocidad de la animacion mientras el jefe esta aturdido (0 = congelada).")]
    public float velocidadAturdido = 0f;

    Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (jefe == null) jefe = GetComponentInParent<JefeBase>();
    }

    void Update()
    {
        if (jefe == null) return;
        animator.speed = Velocidad(jefe);
    }

    public float Velocidad(JefeBase j)
    {
        float escala = j.EscalaTiempo;
        return j.Estado == EstadoJefe.Aturdido ? escala * velocidadAturdido : escala;
    }
}
