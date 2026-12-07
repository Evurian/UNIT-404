using UnityEngine;

// Materiales sencillos para los sustitutos (bloques grises, conos, zonas de aviso)
// mientras no exista el arte final.
public static class MaterialPrueba
{
    // Material sin luz y semitransparente (sirve para conos de vision y zonas de aviso).
    public static Material Transparente(Color color)
    {
        Shader s = Shader.Find("Sprites/Default");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(s);
        m.color = color;
        return m;
    }

    static readonly System.Collections.Generic.Dictionary<Color, Material> opacos = new System.Collections.Generic.Dictionary<Color, Material>();

    // Material opaco con luz (URP Lit), uno por color y compartido (flechas y piezas pequenas).
    public static Material Opaco(Color color)
    {
        if (opacos.TryGetValue(color, out Material m) && m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        m = new Material(s) { name = "Opaco_" + ColorUtility.ToHtmlStringRGB(color) };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        m.color = color;
        opacos[color] = m;
        return m;
    }
}
