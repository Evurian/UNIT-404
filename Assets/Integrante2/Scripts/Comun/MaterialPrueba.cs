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
}
