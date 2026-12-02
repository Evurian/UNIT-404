using UnityEngine;

// Pie del brasero de las antorchas de Apofis (modelo de Blender: Prefabs/Antorcha_Apofis).
// Las antorchas estan a distinta altura (4 y 6,5 m): el fuste de papiro se estira hasta el suelo
// y la peana queda apoyada en el. Solo es aspecto: el blanco de los disparos es el collider de
// la Antorcha, que no cambia.
public class PieAntorcha : MonoBehaviour
{
    [Tooltip("Columna de 1 m con el pivote arriba (crece hacia abajo).")]
    public Transform fuste;
    [Tooltip("Peana con el pivote en el suelo.")]
    public Transform peana;
    [Tooltip("Altura local donde empieza el fuste (bajo el capitel).")]
    public float arribaDelFuste = -0.55f;
    [Tooltip("Alto de la peana (el fuste termina encima).")]
    public float altoPeana = 0.3f;

    // alturaSobreElSuelo: metros entre el centro de la antorcha y el suelo.
    public void Ajustar(float alturaSobreElSuelo)
    {
        alturaSobreElSuelo = Mathf.Max(alturaSobreElSuelo, -arribaDelFuste + altoPeana + 0.05f);
        if (peana != null) peana.localPosition = new Vector3(peana.localPosition.x, -alturaSobreElSuelo, peana.localPosition.z);
        if (fuste != null)
        {
            float largo = alturaSobreElSuelo + arribaDelFuste - altoPeana + 0.02f;   // se mete un poco en la peana
            fuste.localPosition = new Vector3(fuste.localPosition.x, arribaDelFuste, fuste.localPosition.z);
            fuste.localScale = new Vector3(1f, largo, 1f);
        }
    }
}
