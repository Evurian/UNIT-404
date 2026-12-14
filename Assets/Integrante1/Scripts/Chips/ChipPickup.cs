using UnityEngine;

// Va en un objeto con tag Chip y collider Is Trigger (chips de apoyo escondidos o soltados por criaturas).
public class ChipPickup : MonoBehaviour
{
    public ChipId chip = ChipId.PulsoTriple;
    public float spinSpeed = 90f;

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    // Para criaturas invocadas (Integrante 2): soltar un chip de apoyo en su posicion.
    public static ChipPickup Spawn(ChipId id, Vector3 position)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Chip_" + id;
        go.tag = Tags.Chip;
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.6f, 0.6f, 0.15f);
        go.GetComponent<Collider>().isTrigger = true;
        go.GetComponent<Renderer>().material.color = new Color(0.2f, 0.9f, 1f);
        var pickup = go.AddComponent<ChipPickup>();
        pickup.chip = id;
        Disenos.Chip(go);
        return pickup;
    }
}
