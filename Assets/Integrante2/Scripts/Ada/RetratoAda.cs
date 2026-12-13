using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Retrato de Ada en el HUD. El recuadro "RetratoAda" lo crea el Integrante 4 (HudPrefabBuilder) solo con el
// marco; al cargar cada escena se le agrega dentro la imagen de Ada (Resources/Ada/ada_retrato), detras del
// nombre "ADA". Si esta el atlas animado (Resources/Ada/ada_atlas) usa ese y le agrega AnimacionAda (mira al
// robot, parpadea y reacciona cuando habla); si no, el retrato fijo. No modifica el prefab del HUD: si el Integrante 4 lo regenera, el retrato sigue apareciendo
// mientras el recuadro se llame igual. Para cambiar el retrato basta reemplazar el PNG.
public static class RetratoAda
{
    public const string Recurso = "Ada/ada_retrato";
    public const string NombreRecuadro = "RetratoAda";
    public const string NombreImagen = "ImagenAda";
    public const float Margen = 4f;   // deja ver el marco de pergamino del recuadro

    static Texture2D textura;

    public static Texture2D Textura
    {
        get
        {
            if (textura == null) textura = Resources.Load<Texture2D>(Recurso);
            return textura;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
        PonerEnTodos();
    }

    static void AlCargar(Scene escena, LoadSceneMode modo) => PonerEnTodos();

    // Pone el retrato en cada recuadro de la escena (tambien en los inactivos). Devuelve cuantos tienen retrato.
    public static int PonerEnTodos()
    {
        int n = 0;
        foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rt.name == NombreRecuadro && Poner(rt)) n++;
        return n;
    }

    public static bool Poner(RectTransform recuadro)
    {
        bool animada = AnimacionAda.Atlas != null;
        if (recuadro == null || (!animada && Textura == null)) return false;
        if (recuadro.Find(NombreImagen) != null) return true;   // ya lo tiene

        var go = new GameObject(NombreImagen, typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(recuadro, false);
        rt.SetAsFirstSibling();                                // detras del texto "ADA"
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(Margen, Margen);
        rt.offsetMax = new Vector2(-Margen, -Margen);
        go.layer = recuadro.gameObject.layer;

        var imagen = go.GetComponent<RawImage>();
        imagen.texture = animada ? AnimacionAda.Atlas : Textura;
        imagen.raycastTarget = false;
        if (animada)
        {
            imagen.uvRect = AnimacionAda.Uv(AnimacionAda.Indice(1, 3, AnimacionAda.Estado.Abierta));
            go.AddComponent<AnimacionAda>();
        }
        return true;
    }
}
