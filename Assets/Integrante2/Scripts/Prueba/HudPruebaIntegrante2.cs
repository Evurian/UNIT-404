using UnityEngine;

// HUD temporal del Integrante 2 para probar jefes y anomalia
// (el HUD real lo hace el Integrante 4).
//   P = hacer dano al jefe (simula los chips, que aun no existen)
//   T = aturdir al jefe (simula la Onda de eco)
//   R = vaciar la barra de anomalia
public class HudPruebaIntegrante2 : MonoBehaviour
{
    public float danoPorTecla = 10f;
    public float segundosAturdimiento = 2f;   // lo mismo que la Onda de eco

    JefeBase jefe;

    void OnEnable()  { JefeBase.OnJefeActivado += AlActivarseJefe; }
    void OnDisable() { JefeBase.OnJefeActivado -= AlActivarseJefe; }

    void AlActivarseJefe(JefeBase j) { jefe = j; }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            if (jefe == null) jefe = FindFirstObjectByType<JefeBase>();
            if (jefe != null) jefe.TakeDamage(danoPorTecla);
        }
        if (Input.GetKeyDown(KeyCode.T))
        {
            if (jefe == null) jefe = FindFirstObjectByType<JefeBase>();
            if (jefe != null) jefe.Stun(segundosAturdimiento);
        }
        if (Input.GetKeyDown(KeyCode.R)) Anomalia.Reiniciar();
        if (Input.GetKeyDown(KeyCode.B))
        {
            JefeBase j = FindFirstObjectByType<JefeBase>();
            if (j != null) j.Activar();
        }
    }

    void OnGUI()
    {
        float x = Screen.width - 320f;
        GUI.Box(new Rect(x - 10f, 5f, 320f, 120f), "Integrante 2 (prueba)");

        GUI.Label(new Rect(x, 30f, 300f, 22f), "Anomalia: " + Anomalia.Valor.ToString("0") + " / 100" + (Anomalia.EnRitual ? "  (RITUAL)" : ""));
        Barra(new Rect(x, 50f, 290f, 10f), Anomalia.Valor / Anomalia.Maximo, new Color(0.9f, 0.6f, 0.1f));

        if (jefe != null && jefe.Estado != EstadoJefe.Inactivo)
        {
            GUI.Label(new Rect(x, 65f, 300f, 22f), jefe.nombreJefe + "  |  " + jefe.NombreFase + "  |  " + jefe.Estado);
            Barra(new Rect(x, 87f, 290f, 10f), jefe.VidaNormalizada, new Color(0.85f, 0.15f, 0.15f));
        }
        else
        {
            GUI.Label(new Rect(x, 65f, 300f, 40f), "Jefe inactivo: cruza la franja amarilla\no pulsa B para activarlo");
        }
        GUI.Label(new Rect(x, 100f, 300f, 22f), "B: activar  P: danar  T: aturdir  R: anomalia");
    }

    static void Barra(Rect r, float fraccion, Color color)
    {
        Color antes = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fraccion), r.height), Texture2D.whiteTexture);
        GUI.color = antes;
    }
}
