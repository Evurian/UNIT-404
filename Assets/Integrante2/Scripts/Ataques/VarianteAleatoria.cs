using UnityEngine;

// Deja activo solo uno de sus hijos, elegido al azar al aparecer (columnas de Cronos: cada una de una
// rafaga sale con una de las 3 variantes de tambor roto).
public class VarianteAleatoria : MonoBehaviour
{
    public int Elegida { get; private set; } = -1;

    void Awake()
    {
        int n = transform.childCount;
        if (n == 0) return;
        Elegida = Random.Range(0, n);
        for (int i = 0; i < n; i++) transform.GetChild(i).gameObject.SetActive(i == Elegida);
    }
}
