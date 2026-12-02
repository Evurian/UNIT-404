using System.Collections;
using UnityEngine;

// Combinacion: encadena varios ataques (golpes), cada uno con su propio anuncio (el brillo de su
// arma). La ventana de castigo llega al terminar toda la combinacion.
// Los golpes son componentes AtaqueBase del jefe que NO estan en las fases: solo los usa la combinacion.
// Ejemplo: Chiyou (embestida, hachazo y tajo con su hacha).
public class AtaqueCombinacion : AtaqueBase
{
    [Header("Combinacion")]
    public AtaqueBase[] golpes;
    [Tooltip("Multiplica el anuncio de cada golpe (menos de 1 = combinacion mas rapida).")]
    public float escalaAnuncioGolpes = 1f;
    [Tooltip("Pausa entre un golpe y el siguiente.")]
    public float pausaEntreGolpes = 0.25f;

    AtaqueBase golpeEnCurso;

    // Golpe que se esta ejecutando (null en las pausas): AnimacionJefe anima cada golpe con su clip.
    public AtaqueBase GolpeEnCurso => golpeEnCurso;

    // El anuncio de la combinacion es el de cada golpe: aqui solo una pausa corta (tiempoAnuncio).
    protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
    {
        if (golpes == null) yield break;
        for (int i = 0; i < golpes.Length; i++)
        {
            AtaqueBase g = golpes[i];
            if (g == null || objetivo == null) continue;
            golpeEnCurso = g;
            yield return g.Ejecutar(jefe, objetivo, escalaAnuncioGolpes);
            golpeEnCurso = null;
            if (i < golpes.Length - 1) yield return jefe.Esperar(pausaEntreGolpes);
        }
    }

    public override void Detener()
    {
        base.Detener();
        if (golpeEnCurso != null) golpeEnCurso.Detener();
        golpeEnCurso = null;
    }
}
